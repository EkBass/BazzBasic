# News and changes

Changes for older versions are in [changes-archive.md](changes-archive.md).

## Version 2.0 (in development)

### 26 December 2026

- Added the console-only command `BazzBasic.exe -extract Zhase.exe`. It recovers the packaged main program as `Zhase_extracted/Zhase.bas` and restores embedded `INCLUDE` files without running the executable. Formatting may differ from the originals. External libraries and assets remain separate.

### 24 December 2026

- Corrected the sitemap link text in website footers.
- The sitemap now lists only HTML pages and uses the same homepage URL as the canonical link.

### 21 December 2026

- Visual Studio users can copy the BazzBasic grammar from extras/VisualStudio for .bas syntax highlighting.
- Install the VSIX in extras for BazzBasic syntax highlighting, indentation and five snippets in Visual Studio Code and VSCodium.

- Drawing commands now accept `RGB(r, g, b, opacity)`. Opacity ranges from 0 to 100 percent. Three-argument `RGB` still produces an opaque color.
- **Compatibility:** `TRANSPARENT#` now has the value 4294967296. Use the constant for transparency and `0` for palette black.
- Graphics windows process events during HTTP requests, remote image loading, `SHELL`, `SOUNDONCEWAIT`, `SLEEP` and `GETREQUEST`. Closing the window stops the program.
- Graphics-mode `PRINT` draws bitmap text faster. For text beyond the built-in bitmap font, use `DRAWSTRING` with a suitable TrueType font.
- On timeout, `SHELL` returns `""` and attempts to terminate the process tree.
- Rebuilding with `-exe` fixes embedded programs larger than 1 MiB and source containing the old package marker.
- The interpreter and IDE now derive Windows version metadata from the same version setting.
- Fixed a missing closing tag in extras/reserved-words.xml.
- The editor files and reserved-word list in `extras` now include `OPENPIPE`, `READPIPE` and `CLOSEPIPE`.

## Version 1.9 (released 21 December 2026)

### Performance
- The interpreter now uses numeric indices for constants, variables, loop counters and array names. It also processes array keys and index expressions more efficiently. Arrays remain associative. In selected loop benchmarks using variables and arrays, run times typically fell by about 20%, depending on the workload.

### New
- The IDE has a new **View → Predictive Mode** toggle (checkable, right under Tree View; Ctrl+Space is shown on the item), on by default and saved to `%AppData%\BazzBasic\ide.json` as `PredictiveMode` (an old ide.json without the key gets the mode ON). While typing in code — not inside a comment (`'` / `REM`) or a string — a list of matching reserved words opens by itself after 3 typed letters. **Tab** inserts the chosen word in capitals, **Enter** closes the list and makes a new line without inserting the word, **Esc** closes the list. **Ctrl+Space** opens the list by hand even when Predictive Mode is off or nothing is typed — words shorter than 3 letters (`PI#`, `IF`, `TO`...) appear only this way. The list offers the built-in constants with `#` (`PI#`, `HPI#`, `QPI#`, `TAU#`, `EULER#`, `PHI#`, `GRAV#`, `GRAV_E#`, `AU#`, `BBVER#`, `BBBUILD#`, `PRG_ROOT#` and the colour constants `BLACK#`…`TRANSPARENT#`); it does not offer `KEY_*` / `PAD_*#` constants or your own functions, labels or variables. In Dark Mode the list uses the editor's colours. Documented in the manual (ide-usage.md).
- (T33, T34) The IDE has a new **lexer dropdown in the status bar** with four entries: **Text**, **BazzBasic**, **Markdown** and **json**. It shows the lexer of the active file and changes it when you pick an entry. The lexer is chosen automatically by the file extension when a file is opened or saved: `.bas` and `.bb` give BazzBasic, `.md` gives Markdown, `.json` gives json, and any other extension gives BazzBasic (Save As to another extension re-selects it; Text is chosen by hand). Each lexer gets real themed colours: BazzBasic files get the keyword colours; Markdown files get bold keyword-coloured headers, bold `**strong**`, italic `*em*`, string-coloured inline code, coloured links and list markers, and comment-coloured block quotes and strikethrough; json files get distinct colours for property names, strings, numbers and the keywords `true`/`false`/`null`; only Text stays plain. The Open and Save As dialogs list `All supported (*.bas;*.bb;*.md;*.json)` first plus a filter per file type, and Save As defaults the extension to the current file type (a json tab saves as `.json` when the typed name has no extension). Predictive Mode and the Tree View work only in BazzBasic mode; Run (F5) and Compile behave as before. No interpreter change. Documented in the manual (ide-usage.md).
- (T30) New named pipe mailbox for controlling a running program from outside: `OPENPIPE name$` creates `\\.\pipe\<name$>` and receives lines in the background, `READPIPE()` returns the next queued line without blocking (`""` when nothing is waiting — empty lines are dropped, so `""` always means "no message"), and `CLOSEPIPE` closes the pipe (drops unread lines; silent no-op when no pipe is open). Other programs send lines from cmd (`echo hello>\\.\pipe\mygame`) or PowerShell (`"hello" > \\.\pipe\mygame`, `"line A","line B" | Out-File \\.\pipe\mygame`); `Set-Content`/`Add-Content` do not work on named pipes (a PowerShell limitation — use `>` or `Out-File`). Tested with PowerShell 7 and cmd; Windows PowerShell 5.1 may not work reliably. New examples `Examples\\Pipe\\pipe_test.bas`, `Examples\\Pipe\\pipe_ping.bas`, `Examples\\Pipe\\pipe_pong.bas` (two programs exchanging messages over pipes). Documented in the manual (network.md, keywords.md).

- New keyword `BEGIN [label]`: like `GOTO`, but allowed only once per program — a second one stops with `Error at line N: Only one BEGIN allowed per program.`. Use it on the first line to point out from where the interpreter should start the execution — handy when the subroutines sit at the top of the file. An unknown target label fails before any code runs: `Error at line N: BEGIN label [X] not found`. A `BEGIN` inside `DEF FN` is rejected at scan time, before anything runs: `Error at line N: BEGIN cannot be inside DEF FN.`. Documented in the manual (control-flow.md).


### Bug fixes
- `ISSET()` now recognises built-in numeric constants. For example, `ISSET(PI#)` and `ISSET(KEY_ESC#)` both return `1`. All 139 built-in numeric constants retain their original values.
- IDE syntax colouring: math/string functions, I/O + file + array words and graphics + mouse + sound words each have their own colour now (before, the math/string functions had the graphics colour, and the I/O and the graphics/sound words were plain text). An unclosed string is now coloured as a string.
- (T35/D199/D200) Fixed: a one-line `IF ... THEN ... ELSE` inside a block IF part was mis-scoped when the block condition was false (its `ELSE` ran as if it were the block `ELSE`). This also fixes `Examples\\classics\\Rock_Scissors_Paper.bas`, which mis-played user choices.
- (T36/D201/D202) Fixed: a numeric array index of -0 (e.g. `m$(0, INT(-0.5))`) used a distinct `"-0"` key and errored; it now keys as `"0"`, matching `-0 = 0`. String keys like `"-0"` are unchanged.

### Deprecated
- The plain names of the math constants written without `#` — `PI`, `HPI`, `QPI`, `TAU`, `EULER`, `PHI`, `GRAV`, `GRAV_E` — are deprecated since 1.9; use the `#` forms (`PI#` … `GRAV_E#`). Not a breaking change: both forms still work and give the same values, with no runtime warning. The documented forms are the `#` constants (manual keywords.md, functions.md; see also the 1.8 notes below).
