"""Windows SDL integration tests. Run python tests/window_wait.py path/to/BazzBasic.exe."""
import ctypes as c
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import http.client
from pathlib import Path
import socket
import subprocess
import sys
import tempfile
import threading
import time
import uuid
import wave

exe = Path(sys.argv[1]).resolve(strict=True)
user = c.windll.user32
user.FindWindowW.restype = c.c_void_p
title = "BB-" + uuid.uuid4().hex
screen = f'SCREEN 0,320,200,"{title}"\n'
entered = threading.Event()


class Handler(BaseHTTPRequestHandler):
    def handle(self):
        try:
            super().handle()
        except ConnectionResetError:
            pass  # Expected if a timed-out client closes before sending headers.

    def do_GET(self):
        entered.set()
        time.sleep(4 if self.path.startswith("/slow") else .15)
        try:
            self.send_response(200)
            self.end_headers()
            self.wfile.write(b"ok")
        except OSError:
            pass

    do_POST = do_GET

    def log_message(self, *args):
        pass


def wait_until(proc, predicate):
    deadline = time.monotonic() + 6
    while not predicate():
        if proc.poll() is not None or time.monotonic() >= deadline:
            raise AssertionError(("wait failed", proc.poll(), source.read_text()))
        time.sleep(.01)


def close_test(label, command, setup="", remote=False, partial=False):
    entered.clear()
    ready = root / ("ready" + label)
    source.write_text(screen + setup + f'FILEWRITE "{ready.name}", "ready"\n' +
                      command + '\nFILEWRITE "after", "bad"\n')
    conn = None
    with subprocess.Popen([exe, source], cwd=root) as proc:
        try:
            wait_until(proc, ready.exists)
            if remote:
                wait_until(proc, entered.is_set)
            if partial:
                conn = socket.create_connection(("127.0.0.1", port), timeout=2)
                conn.sendall(f"POST / HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\nContent-Length: 500\r\n\r\nx".encode())
            if label == "shell":
                wait_until(proc, (root / "started").exists)
            time.sleep(.20)
            hwnd = c.c_void_p(user.FindWindowW(None, title))
            pid = c.c_ulong()
            user.GetWindowThreadProcessId(hwnd, c.byref(pid))
            assert hwnd.value and pid.value == proc.pid, label
            start = time.monotonic()
            assert user.SendMessageTimeoutW(hwnd, 0, 0, 0, 2, 500, None), label
            assert user.PostMessageW(hwnd, 0x10, 0, 0)
            assert proc.wait(timeout=2) == 0, label
            assert not (root / "after").exists() and not (root / "during").exists(), label
            print(label, round((time.monotonic()-start)*1000), "ms", flush=True)
        finally:
            if conn:
                conn.close()
            if proc.poll() is None:
                proc.kill()


with tempfile.TemporaryDirectory(dir=exe.parent) as tmp, ThreadingHTTPServer(("127.0.0.1", 0), Handler) as server:
    root = Path(tmp)
    source = root / "probe.bas"
    threading.Thread(target=server.serve_forever, daemon=True).start()
    url = f"http://127.0.0.1:{server.server_port}"
    (root / "child.py").write_text(
        "from pathlib import Path\nimport time\nPath('started').touch()\ntime.sleep(3)\nPath('survived').touch()\n")
    with wave.open(str(root / "silent.wav"), "wb") as wav:
        wav.setparams((1, 2, 44100, 0, "NONE", ""))
        wav.writeframes(bytes(44100*2*5))

    close_test("shell", 'FILEWRITE "during", SHELL("python child.py", 9000)')
    close_test("sleep", "SLEEP 5000")
    close_test("key", "SLEEP 0")
    close_test("get", f'FILEWRITE "during", HTTPGET("{url}/slow")', remote=True)
    close_test("post", f'FILEWRITE "during", HTTPPOST("{url}/slow", "abc")', remote=True)
    close_test("image", f'LET img$ = LOADIMAGE("{url}/slow.png")', remote=True)
    assert not (root / "slow.png").exists()
    close_test("audio", "SOUNDONCEWAIT(snd$)", 'LET snd$ = LOADSOUND("silent.wav")\n')
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    close_test("accept", 'FILEWRITE "during", GETREQUEST()', f"STARTLISTEN {port}\n")
    close_test("body", 'FILEWRITE "during", GETREQUEST()', f"STARTLISTEN {port}\n", partial=True)
    source.write_text(screen + f'STARTLISTEN {port}, 500\nLET first$ = GETREQUEST()\n'
                      'FILEWRITE "timeout", "ok"\nLET second$ = GETREQUEST()\n'
                      'SENDRESPONSE first$ + ":" + second$\nSTOPLISTEN\n')
    with subprocess.Popen([exe, source], cwd=root) as proc:
        try:
            wait_until(proc, (root / "timeout").exists)
            conn = http.client.HTTPConnection("127.0.0.1", port, timeout=3)
            conn.request("POST", "/", body="abc")
            assert conn.getresponse().read() == b":abc"
            conn.close()
            assert proc.wait(timeout=3) == 0
        finally:
            if proc.poll() is None:
                proc.kill()
    source.write_text(screen + f'LET a$ = HTTPGET("{url}/ok")\nLET b$ = HTTPPOST("{url}/ok","x")\n'
                      'FILEWRITE "normal", a$ + b$ + SHELL("echo yes")\n')
    subprocess.run([exe, source], cwd=root, check=True, timeout=8)
    assert (root / "normal").read_text(encoding="utf-8-sig").strip() == "okokyes"
    assert not (root / "survived").exists()
    for prefix in ("", screen):
        source.write_text(prefix + 'DIM headers$\n' +
                          f'LET value$ = HTTPGET("{url}/slow", headers$, 0.1)\n'
                          'FILEWRITE "error.txt", value$ + ":" + HTTPERROR()\n')
        subprocess.run([exe, source], cwd=root, check=True, timeout=4)
        error = (root / "error.txt").read_text(encoding="utf-8-sig").strip()
        assert error.replace(",", ".") == ":timed out after 0.1 s", error
    server.shutdown()
    print("HTTP timeouts, listener reuse, normal order and child shutdown OK")
