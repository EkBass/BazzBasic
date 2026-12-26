# BazzBasic editor files

## Visual Studio Code and VSCodium

1. Open Extensions (Ctrl+Shift+X). From the … menu choose **Install from VSIX...**.
2. Select the BazzBasic VSIX file in this folder.
3. Open a .bas source file. If another BASIC dialect is active, click the language name in the status bar and choose **BazzBasic**.

Use Ctrl+Space for snippets. The extension adds syntax highlighting, comment toggling, bracket pairs and indentation. It does not install the interpreter. The same VSIX has been installed and verified in both editors, including syntax highlighting.

## Visual Studio Community 2026

Visual Studio uses a separate TextMate grammar for syntax highlighting. The VSIX above is for VS Code and VSCodium.

1. Open %USERPROFILE% in File Explorer. Create the folder `.vs\Extensions` there if needed.
2. Copy the entire `VisualStudio\BazzBasic` folder from extras into `%USERPROFILE%\.vs\Extensions`.
3. Check that `%USERPROFILE%\.vs\Extensions\BazzBasic\Syntaxes\BazzBasic.json` exists.
4. Close and reopen a .bas file, for example `Examples\console\begin.bas`. Restart Visual Studio if needed.

This applies to .bas files across projects. If you use another BASIC dialect, check for conflicting file associations. To uninstall, remove only the BazzBasic folder you copied and restart Visual Studio. This grammar provides highlighting only. It does not install snippets, a compiler or a debugger.

## Maintaining both editor formats

The generator below writes both grammars. After regenerating, copy the updated Visual Studio folder again.

### Updating the extension

Edit reserved-words.xml first. From extras/vscode run the following commands with Python 3 and the VS Code packaging tool (@vscode/vsce) installed. Keep the package.json version and VSIX filename in sync. Include only the current package in the release.

~~~text
python generate.py
vsce package --no-dependencies --out ../BazzBasic-2.0.0.vsix
~~~

## reserved-words.xml

This XML file groups reserved words by topic. The metadata records the target BazzBasic version and the last update date.

## BazzBasic.udl.xml
**Desc:** Gives BazzBasic style to [Notepad++](https://notepad-plus-plus.org/)  
**Url:** https://github.com/EkBass/BazzBasic/blob/main/extras/BazzBasic.udl.xml

**How-to:**  
1. Download file to your computer
2. Open Notepad++
3. On top menu, navigate
   - *"Languages"*
   - *"User Defined Language"*
   - *"Define your language"*
   - "*Import"*
   - Give path to downloaded file
4. Restart Notepad++
5. BazzBasic appears on *"Languages"* menu, under *"User Defined Language"*

## filetypes.BazzBasic.conf
**Desc:** BazzBasic style to [Geany](https://www.geany.org/)  
**Url:** https://github.com/EkBass/BazzBasic/blob/main/extras/filetypes.BazzBasic.conf

**How-to (windows)**  
1. Download file to your computer
2. Copy it to *C:\Program Files\Geany/data/filedefs*
3. Restart Geany if open
