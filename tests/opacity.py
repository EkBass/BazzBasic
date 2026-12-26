"""Run with python tests/opacity.py path/to/BazzBasic.exe on Windows with Pillow."""
from pathlib import Path
import subprocess
import sys
import tempfile

from PIL import Image

exe = Path(sys.argv[1]).resolve(strict=True)
blue = (0, 0, 255)
red = (255, 0, 0)
half = (128, 0, 127)
cases = [
    ("TRANSPARENT#", blue), ("RGB(255,0,0,-1)", blue),
    ("RGB(255,0,0,0)", blue), ("RGB(255,0,0,37.5)", (96, 0, 159)),
    ("half$", half), ("RGB(255,0,0,100)", red), ("RGB(255,0,0,101)", red),
    ("RGB(255,0,0)", red), ("RED#", red), ("0", (0, 0, 0)),
]
program = [
    "SCREEN 0, 320, 480",
    "LINE (0,0)-(319,479), BLUE#, BF",
    "LET half$ = RGB(255,0,0,25*2)",
]
for n, (color, _) in enumerate(cases):
    y = 20 + 40*n
    program.extend([
        f"LINE (5,{y})-(45,{y}), {color}",
        f"LINE (60,{y-10})-(90,{y+10}), {color}, B",
        f"LINE (110,{y-10})-(140,{y+10}), {color}, BF",
        f"CIRCLE (180,{y}), 14, {color}",
        f"CIRCLE (240,{y}), 14, {color}, 1",
    ])
program.extend([
    'LINE (20,410)-(40,430), WHITE#, B',
    'LET before$ = POINT(10,420)',
    'PSET (10,420), half$',
    'LET after$ = POINT(10,420)',
    'PAINT (30,420), half$, WHITE#',
    'FILEWRITE "pixels.txt", STR(before$) + "," + STR(after$) + "," + STR(POINT(30,420))',
    'DRAWSTRING "TEST", 50, 410, half$',
    'DRAWSTRING "TEST", 50, 440, TRANSPARENT#',
])
for n, kind in enumerate(["RECTANGLE", "CIRCLE", "TRIANGLE", "RECTANGLE"]):
    program.extend([
        f'LET obj{n}$ = LOADSHAPE("{kind}", 24, 24, half$)',
        f'MOVESHAPE obj{n}$, {130+50*n}, 430',
        f'ROTATESHAPE obj{n}$, {30 if n == 3 else 0}',
        f'DRAWSHAPE obj{n}$',
    ])
program.append('SAVESCREEN "test.png"')


def run(source, expected=0):
    path = root / "probe.bas"
    path.write_text(source, encoding="utf-8")
    result = subprocess.run([exe, path], cwd=root, capture_output=True, timeout=20)
    assert result.returncode == expected, (result.stdout, result.stderr)
    return result.stdout.decode().splitlines()


with tempfile.TemporaryDirectory(dir=exe.parent) as tmp:
    root = Path(tmp)
    assert run("PRINT RGB(0,0,255)\nPRINT RGB(0,0,255,100)\n"
               "PRINT TRANSPARENT# = RGB(0,0,0,0)\nPRINT TRANSPARENT# = 0") == [
                   "16777471", "16777471", "1", "0"]
    assert "line 1" in run("PRINT RGB(0,0,0,50,5)", 1)[0]
    run("\n".join(program))
    with Image.open(root / "test.png") as png:
        im = png.convert("RGB")
    # Compare every pixel to the footprint of the opaque reference.
    for n, (color, expected) in enumerate(cases):
        for y in range(40):
            for x in range(320):
                actual = im.getpixel((x, 40*n+y))
                want = blue if im.getpixel((x, 320+y)) == blue else expected
                assert actual == want, (color, x, y, actual, want)
    for x in (20, 60, 120, 194, 240):
        assert im.getpixel((x, 180)) == half
    assert (root / "pixels.txt").read_text(encoding="utf-8-sig").strip() == "255,8388735,8388735"
    assert im.getpixel((10, 420)) == im.getpixel((30, 420)) == half
    assert im.getpixel((20, 420)) == (255, 255, 255)
    assert 126 <= im.crop((50, 410, 110, 440)).getextrema()[0][1] <= 129
    assert im.crop((50, 440, 110, 470)).getextrema()[0][1] == 0
    for x in (130, 180, 230, 280):
        assert im.getpixel((x, 430)) == half
        assert {c for _, c in im.crop((x-20, 410, x+20, 451)).getcolors()} == {blue, half}
    print("Opacity, palette, RGB compatibility, primitives, POINT, PAINT, text and shapes OK")
