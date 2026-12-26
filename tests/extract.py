"""Run python tests/extract.py path/to/published/BazzBasic.exe [legacy-Zhase.exe]."""
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

exe = Path(sys.argv[1]).resolve(strict=True)
signature = b"---BAZZBASIC-V2---"
legacy = b"---BAZZBASIC---"


def run(*args, expected=0):
    p = subprocess.run([exe, *args], cwd=root, capture_output=True, timeout=30)
    assert p.returncode == expected, (args, p.returncode, p.stdout, p.stderr)
    return p.stdout


def payload(path):
    data = path.read_bytes()
    assert data.endswith(signature)
    end = len(data) - len(signature) - 8
    length = int.from_bytes(data[end:end + 8], "little")
    return data[end - length:end]


def block(name, text="PRINT 1"):
    return (f"'@@BAZZBASIC-INCLUDE-BEGIN@@ {name} @@\n{text}\n"
            f"'@@BAZZBASIC-INCLUDE-END@@ {name} @@")


with tempfile.TemporaryDirectory() as folder:
    root = Path(folder)
    (root / "sub").mkdir()
    (root / "common").mkdir()
    main = root / "game 1.bas"
    main.write_text('INCLUDE "sub/start.bas"\nINCLUDE "other.bb"\nPRINT "---BAZZBASIC---"\n',
                    encoding="utf-8", newline="\n")
    (root / "sub/start.bas").write_text('INCLUDE "../common/ää.bas"\nPRINT 2', encoding="utf-8", newline="\n")
    (root / "common/ää.bas").write_text("' Ω\nPRINT 1", encoding="utf-8", newline="\n")
    run("-exe", main)
    package = main.with_suffix(".exe").rename(root / "New name.EXE")
    run("-EXTRACT", package.name)
    out = root / "New name_extracted"
    recovered = out / "New name.bas"
    assert recovered.read_bytes() == main.read_bytes()
    assert (out / "common/ää.bas").read_bytes() == (root / "common/ää.bas").read_bytes()
    run("-exe", recovered)
    assert payload(recovered.with_suffix(".exe")) == payload(package)
    recovered.write_bytes(b"keep")
    run("-extract", package, expected=1)
    assert recovered.read_bytes() == b"keep"
    print("V2 nested UTF-8, relative paths, rename, .bb, round trip and no overwrite OK")

    for name, text in [("empty", ""), ("large", "'" + "x" * 1100000)]:
        src = root / (name + ".bas")
        src.write_bytes(text.encode())
        run("-exe", src)
        run("-extract", src.with_suffix(".exe"))
        assert (root / (name + "_extracted") / src.name).read_bytes() == src.read_bytes()

    target = root / "old.exe"
    target.write_bytes(exe.read_bytes() + legacy + b'PRINT "never run"')
    assert b"never run" not in run("-extract", target)
    assert (root / "old_extracted/old.bas").read_bytes() == b'PRINT "never run"'
    print("Empty, large and legacy OK")

    run("-extract", expected=1)
    run("-extract", "missing.exe", expected=1)
    run("-extract", main, expected=1)
    bad = root / "bad.exe"
    for data in [b"ordinary", b"\xff"*8 + signature, b"\xff"+(1).to_bytes(8,"little")+signature]:
        bad.write_bytes(data)
        run("-extract", bad, expected=1)
    for code in [block("../escape.bas"), block("C:/escape.bas"), block("x:ads"),
                 block("NUL.bas"), block("bad.bas"), block("x.bas")+"\n"+block("X.bas"),
                 block("file.bas")+"\n"+block("file.bas/child.bas"),
                 block("x.bas").splitlines()[0], block("x.bas").splitlines()[-1]]:
        bad.write_bytes(b"MZ" + legacy + code.encode())
        run("-extract", bad, expected=1)
        assert not (root / "bad_extracted").exists()
        assert not (root / "escape.bas").exists() and not list(root.glob(".bb-*"))
    print("Invalid packages, markers, path confinement, conflicts and cleanup OK")

    if len(sys.argv) > 2:
        game = root / "Zhase.exe"
        shutil.copyfile(sys.argv[2], game)
        run("-extract", game)
        src = root / "Zhase_extracted/Zhase.bas"
        assert len(list(src.parent.rglob("*.bas"))) == 4
        run("-exe", src)
        assert payload(src.with_suffix(".exe")) == game.read_bytes().split(legacy)[-1]
        print("Zhase: 4 files and byte-identical merged source OK")
