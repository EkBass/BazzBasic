## Creating Standalone Executables

BazzBasic can package your BASIC program into a standalone .exe file.

In 2.0, packaging records the exact source length. Programs larger than 1 MiB and source containing the old package marker are supported. Rebuild existing executables from their BASIC source to use the new format.

### Usage

```
bazzbasic.exe -exe yourprogram.bas
```

This creates *yourprogram.exe* in the same folder as the .bas file. In the IDE, use **Run → Compile as Exe**.

### Recovering source from an executable

In BazzBasic 2.0, use the console to recover the BASIC source stored in a packaged executable.

```
BazzBasic.exe -extract Zhase.exe
```

BazzBasic reads `Zhase.exe` without running it. It creates `Zhase_extracted` beside the executable and writes the main program to `Zhase_extracted/Zhase.bas`. Both names come from the current executable name. If the destination already exists, extraction stops without overwriting it. The exit code is 0 on success and 1 on error.

- BazzBasic restores embedded `INCLUDE` files and resolves each nested path relative to the file containing that directive. Absolute paths, paths outside the output folder and conflicting file names cause an error.
- Supply external `.bb` libraries and assets separately. The executable does not contain them.
- Keep your original files. Packaging can change line endings and trims trailing whitespace from included files, including the final newline. Extraction rebuilds `INCLUDE` lines, so their formatting can change. A repeated `INCLUDE` may come back as a comment and no longer trigger a warning.

Extraction supports V2 packages and older packages. For the older format, BazzBasic uses the last source marker in the final 1 MiB of the executable.

### Size

A packaged program contains `BazzBasic.exe` plus the merged UTF-8 source and a small footer. With the Windows x64 interpreter from the 2.0 development build, a short program produces an executable of about **17 MB**. Larger programs grow with the amount of source code included. External DLLs and assets are separate.

> Before version 1.6 the interpreter and the IDE were the same program, and packaged programs were about 111 MB. Since 1.6 the IDE is a separate program and is not included in your packaged exe.

### No .NET installation needed

The packaged exe contains the .NET runtime it needs. The target machine does not need .NET installed.

### Required Files for Distribution

| File | Required | Purpose |
|------|----------|---------|
| yourprogram.exe | Yes | Your packaged program |
| SDL2.dll | Yes | Graphics and input |
| SDL2_mixer.dll | If sound is used | Audio |
| SDL2_ttf.dll | If fonts are used | TrueType fonts |
| *.bb | If libraries are used | Compiled libraries (never embedded in the exe) |

`BazzBasic-IDE.exe` and the `runtimes` folder are **not** needed: they belong to the IDE only.

#### Your assets:

| File | Required | Purpose |
|------|----------|---------|
| *.png, *.bmp | If used | Image files |
| *.wav, *.mp3 | If used | Sound files |
| *.ttf | If used | Font files |

### Minimal Distribution

```
mygame/
├── yourprogram.exe
└── SDL2.dll
```

### Distribution with Assets recommendation

```
mygame/
├── yourprogram.exe
├── SDL2.dll
├── SDL2_mixer.dll
├── SDL2_ttf.dll
├── images/
│   ├── player.png
│   └── enemy.png
└── sounds/
    ├── shoot.wav
    └── music.mp3
```

### Where to Find SDL2.dll

**Binary download:**

The SDL2 dll files are in the same folder as __bazzbasic.exe__.

**If you build from the source:**

After running _build.bat_, they are in:

```
BazzBasic\bin\Release\net10.0-windows\win-x64\publish\
```

Copy them alongside your packaged exe.

### Console Window

The standalone exe runs with a console window visible. This is intentional for showing error messages.

### Notes

- The packaged exe contains the full BazzBasic interpreter, but not the IDE
- File paths in your BASIC code are relative to the exe location
- INCLUDE "file.bas" files are processed at packaging time and embedded in the exe; INCLUDE "lib.bb" libraries are NOT embedded - the .bb must be distributed next to the exe (see below)
- After an error, the packaged exe exits with code 1
- Command-line arguments work like with the interpreter: `prog.exe arg1 arg2` -> ARGCOUNT = 2, ARGS(0) = "arg1"
