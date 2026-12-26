"""Run with python tests/shell_exe.py path/to/published/BazzBasic.exe on Windows."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time

exe = Path(sys.argv[1]).resolve(strict=True)
os.environ["PATH"] = str(exe.parent) + os.pathsep + os.environ["PATH"]


def run(*args, expected=0):
    result = subprocess.run(args, cwd=root, capture_output=True, timeout=15)
    assert result.returncode == expected, (args, result.stdout[:200], result.stderr[:200])
    return result.stdout.replace(b"\r\n", b"\n"), result.stderr


def shell(command, timeout=None):
    arg = "" if timeout is None else f", {timeout}"
    source.write_text(f'PRINT SHELL("{command}"{arg})\nPRINT "DONE"\n', encoding="utf-8")
    out, err = run(exe, source)
    assert out.endswith(b"\nDONE\n"), out[:100]
    return out[:-6], err


with tempfile.TemporaryDirectory(dir=exe.parent) as folder:
    root = Path(folder).resolve()
    source = root / "probe.bas"
    standalone = source.with_suffix(".exe")
    assert shell("echo ok") == (b"ok\n", b"")
    assert shell("echo ok", 0) == (b"ok\n", b"")
    assert shell("echo ok", -1) == (b"ok\n", b"")
    assert shell("echo ok&exit /b 3")[0] == b"ok\n"
    assert shell("(echo err 1>&2) 2>&1") == (b"err \n", b"")
    (root / "lots.py").write_text(
        "import sys\nsys.stdout.write('a'*500000)\nsys.stderr.write('b'*500000)\n"
    )
    assert shell("python lots.py", 5000) == (b"a"*500000, b"b"*500000)
    print("SHELL output, defaults, exit code, redirection and large streams OK")

    # The second case leaves stdout open after the direct child exits.
    (root / "child.py").write_text(
        "from pathlib import Path\nimport time\n"
        "Path('started').touch()\nprint('partial', flush=True)\n"
        "time.sleep(2)\nPath('survived').touch()\n"
    )
    (root / "parent.py").write_text(
        "import subprocess, sys\n"
        "p = subprocess.Popen([sys.executable, 'child.py'])\n"
        "if len(sys.argv)>1: p.wait()\n"
    )
    for mode in ("wait", ""):
        start = time.monotonic()
        assert shell("python parent.py " + mode, 600) == (b"", b"")
        elapsed = time.monotonic() - start
        assert (root / "started").exists() and 0.55 < elapsed < 1.8, elapsed
        (root / "started").unlink()
        print(f"SHELL timeout ({mode or 'parent exited'}) {elapsed:.3f}s")
    time.sleep(2.1)
    assert not (root / "survived").exists(), "Descendant survived timeout"

    (root / "part.bas").write_text('PRINT "ääΩ"\n', encoding="utf-8")
    for code, expected in [
        ('PRINT 123\n\'---BAZZBASIC---\nPRINT 456', "123\n456\n"),
        ('PRINT "---BAZZBASIC---"\nPRINT "---BAZZBASIC-V2---"',
         "---BAZZBASIC---\n---BAZZBASIC-V2---\n"),
        ('INCLUDE "part.bas"\nPRINT 789\n\'' + 'x'*1100000, "ääΩ\n789\n"),
        ("", ""),
    ]:
        source.write_text(code, encoding="utf-8")
        run(exe, "-exe", source)
        assert run(standalone, "-v")[0] == expected.encode(), expected
    print("EXE comments, strings, INCLUDE, UTF-8, >1 MiB and empty source OK")

    standalone.write_bytes(exe.read_bytes() + b'---BAZZBASIC---PRINT 42\n')
    assert run(standalone, "-v")[0] == b"42\n"
    standalone.write_bytes(exe.read_bytes() + b"\xff"*8 + b"---BAZZBASIC-V2---")
    assert b"Invalid embedded program length" in run(standalone, "-v", expected=1)[0]
    print("EXE legacy layout and invalid length OK")

