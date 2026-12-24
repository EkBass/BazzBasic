# Installation

Download the Windows x64 ZIP from [GitHub Releases](https://github.com/EkBass/BazzBasic/releases/latest) and extract it to a folder of your choice. Keep the folder structure intact. The release includes the .NET runtime, so you can start without installing the .NET SDK.

## Run your first program

1. Open `BazzBasic-IDE.exe` in the extracted folder.
2. Open `Examples/console/begin.bas` or create a new file containing `PRINT "Hello, world!"` and save it as `hello.bas`.
3. Press **F5** to run the saved program.

The IDE uses `BazzBasic.exe` from the same folder by default. See [IDE Usage](ide-usage.md) to select a different interpreter.

## What's in the package

| File | What it is |
|------|------------|
| _BazzBasic.exe_ | The interpreter. Runs and compiles your `.bas` files. Used from the command line, from other editors and by the IDE. |
| _BazzBasic-IDE.exe_ | The BazzBasic code editor (IDE). |
| _SDL2.dll_, _SDL2_mixer.dll_, _SDL2_ttf.dll_ | Graphics, sound and fonts. Needed by the interpreter. |
| _runtimes\win-x64\native\_ | _Scintilla.dll_ and _Lexilla.dll_. Needed by the IDE. |
| _Examples_, _extras_ | Example programs and syntax highlighting files for other editors. |

Keep the files together in the same folder.

> **Since version 1.6** the IDE and the interpreter are two separate programs. Earlier, _BazzBasic.exe_ was both. Nothing changes in how you use them: double-clicking _BazzBasic.exe_ still opens the IDE, and all commands work as before.

If you only use another editor or the command line, you can leave out _BazzBasic-IDE.exe_ and the _runtimes_ folder.

## Use another editor

The 2.0 development package includes syntax highlighting for five external editors. Start in the `extras` folder.

| Editor | How to enable highlighting |
|--------|----------------------------|
| Visual Studio Code or VSCodium | Open Extensions with **Ctrl+Shift+X**, choose **Install from VSIX...** from the menu and select the BazzBasic `.vsix` file. |
| Visual Studio Community 2026 | Copy `VisualStudio\BazzBasic` into `%USERPROFILE%\.vs\Extensions`. Create the destination folder if necessary, then reopen your `.bas` file. |
| Notepad++ | Import `BazzBasic.udl.xml` under **Language → User Defined Language → Define your language**. Restart the editor. |
| Geany | Copy `filetypes.BazzBasic.conf` to Geany's `data\filedefs` folder and restart Geany. |

VS Code and VSCodium also include five snippets. Press **Ctrl+Space** to select one. If another BASIC dialect opens by default, select **BazzBasic** in the status bar.

See `extras/readme.md` in your download for details. To run a program from another editor, configure its run command to call `BazzBasic.exe` with the path to your saved `.bas` file.

## Use PowerShell

Open PowerShell in the extracted BazzBasic folder and try the example below.

~~~powershell
.\BazzBasic.exe ".\Examples\console\begin.bas"
~~~

Run `.\BazzBasic.exe` without arguments to open the IDE or display command-line help if the IDE is absent. Use `-exe` to [package a program](packaging.md) or `-lib` to [create a library](libraries.md). See [More CLI features](cli_features.md) for other options.

## Build from source

To build the interpreter and IDE yourself, install the .NET 10 SDK and follow the [Windows x64 build instructions](https://github.com/EkBass/BazzBasic#build-from-source-on-windows-x64). The source is available under the MIT license.
