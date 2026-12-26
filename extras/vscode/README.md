# BazzBasic for VS Code

Open a BazzBasic source file (.bas) to highlight statements, functions, labels, numbers, strings, comments, variables and constants. Colors follow your editor theme. Use Ctrl+Space to select a snippet (if, for, while, function or subroutine).

If another BASIC dialect is active, click the language name in the status bar and choose BazzBasic. To restrict this association to one workspace, add the following to its settings.

```json
{ "files.associations": { "*.bas": "bazzbasic" } }
```

Compiled .bb libraries are binary files. The extension adds editing support only. To run programs, use the [BazzBasic interpreter](https://github.com/EkBass/BazzBasic/releases/latest).
