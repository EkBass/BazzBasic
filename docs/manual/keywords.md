# BazzBasic Reserved Words

Complete list of all reserved keywords. All are case-insensitive.  
Variables must end with `$`, constants with `#` — they cannot share names with keywords.

---

## Control Flow
| Keyword | Description |
|---------|-------------|
| `BEGIN` | `BEGIN [label]`: like `GOTO`, but allowed only once per program — see control-flow.md |
| `DEF` | Begin function definition (`DEF FN name$(...)`) |
| `DIM` | Declare array (re-DIM of an existing global array keeps its contents) |
| `ELSE` | Alternative branch in IF block |
| `ELSEIF` | Chained condition in IF block |
| `END` | Terminate program; also `END IF`, `END DEF` |
| `ENDIF` | Close IF block (alias for `END IF`) |
| `EXIT` | Leave a loop early: `EXIT WHILE`, `EXIT FOR` |
| `FN` | Call user-defined function (`FN name$(...)`) |
| `FOR` | Begin counted loop |
| `GOSUB` | Call subroutine at label |
| `GOTO` | Jump to label |
| `IF` | Conditional branch |
| `INCLUDE` | Insert source file or library |
| `LET` | Declare variable or constant |
| `NEXT` | End FOR loop |
| `PRINT` | Print console text. Prefer `DRAWSTRING` in graphics mode |
| `REM` | Comment (also `'`) |
| `RETURN` | Return from GOSUB or DEF FN |
| `STEP` | Loop increment in FOR |
| `THEN` | Required after IF condition |
| `TO` | Range separator in FOR |
| `WEND` | End WHILE loop |
| `WHILE` | Begin conditional loop |

---

## I/O
| Keyword | Description |
|---------|-------------|
| `ARGCOUNT` | Returns amount or args. passed to program |
| `ARGS` | Returns specific arg. passed to program |
| `CLS` | Clear screen |
| `COLOR` | Set text foreground/background color |
| `CURPOS` | Read cursor row or col: `CURPOS("row")` / `CURPOS("col")` |
| `GETCONSOLE` | Read character or color from console position |
| `INPUT` | Read user input |
| `ISSET` | TRUE if a variable or constant exists (`ISSET(name$)`); array elements are always FALSE |
| `LINE INPUT` | Read full line including spaces |
| `LOCATE` | Move text cursor |
| `SLEEP` | Pause execution (milliseconds) |

---

## Graphics
| Keyword | Description |
|---------|-------------|
| `B` | Draw box outline instead of line (`LINE (x1,y1)-(x2,y2), color, B`) |
| `BF` | Draw filled box instead of line (`LINE (x1,y1)-(x2,y2), color, BF`) |
| `CIRCLE` | Draw circle or filled circle |
| `DRAWSHAPE` | Render a shape/image to screen |
| `DRAWSTRING` | Render a text to screen |
| `FULLSCREEN` | Toggle borderless fullscreen |
| `HIDESHAPE` | Hide shape without removing |
| `LINE` | Draw line, box outline, or filled box |
| `LOADFONT` | Load font from file or reset to Arial |
| `LOADIMAGE` | Load PNG/BMP (or URL) as shape |
| `LOADSHEET` | Load sprite sheet into array |
| `LOADSHAPE` | Create geometric shape |
| `MOVESHAPE` | Set shape position |
| `PAINT` | Flood fill |
| `POINT` | Read pixel color |
| `PSET` | Draw single pixel |
| `REMOVESHAPE` | Delete shape and free memory |
| `RGB` | `RGB(r, g, b[, opacity])` with optional opacity from 0 to 100% in 2.0 |
| `ROTATESHAPE` | Rotate shape (absolute degrees) |
| `SAVESCREEN` | Save the graphics screen as a PNG file |
| `SCALESHAPE` | Scale shape |
| `SCREEN` | Initialize graphics window |
| `SCREENLOCK` | Buffer drawing (`ON`) / present frame (`OFF`) |
| `SHOWSHAPE` | Make hidden shape visible |
| `VSYNC` | Enable/disable vertical sync |

---

## Sound
| Keyword | Description |
|---------|-------------|
| `LOADSOUND` | Load sound file, returns ID |
| `SOUNDONCE` | Play sound once (non-blocking) |
| `SOUNDONCEWAIT` | Play sound once (blocking) |
| `SOUNDREPEAT` | Loop sound continuously |
| `SOUNDSTOP` | Stop specific sound |
| `SOUNDSTOPALL` | Stop all sounds |

---

## File
| Keyword | Description |
|---------|-------------|
| `FILEAPPEND` | Append string to file |
| `FILEDELETE` | Delete a file |
| `FILEEXISTS` | Returns 1 if file exists |
| `FILELIST` | Fill array with file names in a folder, return count: `FILELIST(arr$, path$ [, pattern$])`; `*`/`?` wildcards |
| `FILEREAD` | Read file as string or key=value array |
| `FILEWRITE` | Write string or array to file |
| `SHELL` | Return standard output or `""` on timeout (default 5000 ms) |

---

## Network & Data
| Keyword | Description |
|---------|-------------|
| `ASARRAY` | Parse JSON or XML string into array (format detected from the first character) |
| `ASJSON` | Convert array to JSON string |
| `ASXML` | Convert array to XML string |
| `BASE64DECODE` | Decode Base64 string |
| `BASE64ENCODE` | Encode string to Base64 |
| `CLOSEPIPE` | Close the pipe from `OPENPIPE`; drops unread lines (silent no-op if no pipe is open) |
| `GETREQUEST` | Wait for an HTTP request (blocks); returns POST/PUT/PATCH body or GET query string without `?`; `""` on timeout |
| `HTTPERROR` | Error message of the latest HTTPGET/HTTPPOST; `""` if it succeeded |
| `HTTPGET` | HTTP GET request; returns `""` and sets `HTTPERROR` on failure |
| `HTTPPOST` | HTTP POST request; returns `""` and sets `HTTPERROR` on failure |
| `LOADJSON` | Load JSON file into array |
| `LOADXML` | Load XML file into array |
| `OPENPIPE` | Open a named pipe mailbox: `OPENPIPE name$` creates `\\.\pipe\<name$>` for other programs to write lines to |
| `READPIPE` | Next message from the pipe, or `""` when nothing is queued (never blocks) |
| `SAVEJSON` | Save array as JSON file |
| `SAVEXML` | Save array as XML file |
| `SENDRESPONSE` | Send text response to the pending request (200 OK, CORS enabled) |
| `SHA256` | SHA256 hash (64-char hex) |
| `STARTLISTEN` | Start HTTP server: `STARTLISTEN port [, timeout_ms [, host$]]` (default host 127.0.0.1, `"*"` = all interfaces) |
| `STOPLISTEN` | Stop the HTTP server (silent no-op if none active) |

---

## Math Functions

See [Math constants](variables-and-constants.md?id=math-constants) and [Physics constants](variables-and-constants.md?id=physics-constants) in **Variables & Constants**.

| Keyword | Description |
|---------|-------------|
| `ABS` | Absolute value |
| `ATAN` | Arc tangent |
| `ATAN2` | Arc tangent of y/x: `ATAN2(y, x)` |
| `BETWEEN` | TRUE if value is within range |
| `CEIL` | Round up |
| `CINT` | Round to nearest integer |
| `CLAMP` | Constrain value to range |
| `COS` | Cosine (radians) |
| `DEG` | Radians to degrees |
| `DISTANCE` | 2D or 3D Euclidean distance |
| `EXP` | e raised to power |
| `FASTCOS` | Fast cosine (degrees, lookup table) |
| `FASTRAD` | Fast degrees-to-radians |
| `FASTSIN` | Fast sine (degrees, lookup table) |
| `FASTTRIG` | Enable/disable fast trig lookup tables |
| `FLOOR` | Round down |
| `INBETWEEN` | TRUE only if strictly between bounds; unlike `BETWEEN`, equal to a bound is FALSE |
| `INT` | Truncate toward zero |
| `LERP` | Linear interpolation |
| `LOG` | Natural logarithm |
| `MAX` | Higher of two values |
| `MIN` | Lower of two values |
| `MOD` | Remainder |
| `POW` | Power |
| `RAD` | Degrees to radians |
| `RND` | Random integer 0 to n-1 |
| `ROUND` | Standard rounding |
| `SGN` | Sign (-1, 0, 1) |
| `SIN` | Sine (radians) |
| `SQR` | Square root |
| `TAN` | Tangent (radians) |

The plain names without `#` (`PI`, `HPI`, `QPI`, `TAU`, `EULER`, `PHI`, `GRAV`, `GRAV_E`) still work and give the same values, but are deprecated since 1.9 — use the `#` forms (see the Built-in Constants table below).

---

## String Functions
| Keyword | Description |
|---------|-------------|
| `ASC` | Character to ASCII code |
| `CHR` | ASCII code to character |
| `FSTRING` | Format a template; `{{-name-}}` placeholders are replaced with variable/constant values |
| `INSTR` | Find substring position |
| `INVERT` | Reverse string |
| `LCASE` | Convert to lowercase |
| `LEFT` | First n characters |
| `LEN` | String length (also array element count) |
| `LTRIM` | Strip leading whitespace |
| `MID` | Substring |
| `REPEAT` | Repeat string n times |
| `REPLACE` | Replace all occurrences |
| `RIGHT` | Last n characters |
| `RTRIM` | Strip trailing whitespace |
| `SAME` | Exact text compare, case-sensitive (1 or 0) |
| `SPLIT` | Split string into array |
| `SRAND` | Random alphanumeric string |
| `STR` | Number to string |
| `TRIM` | Strip leading and trailing whitespace |
| `UCASE` | Convert to uppercase |
| `VAL` | String to number |

---

## Input & Mouse
| Keyword | Description |
|---------|-------------|
| `INKEY` | Non-blocking key check |
| `KEYDOWN` | TRUE if key is held (graphics mode only) |
| `MOUSEMIDDLE` | 1 if middle button pressed (graphics mode) |
| `MOUSEHIDE` | Hide mouse cursor (graphics mode) |
| `MOUSELEFT` | 1 if left button pressed (graphics mode) |
| `MOUSERIGHT` | 1 if right button pressed (graphics mode) |
| `MOUSESHOW` | Show mouse cursor (graphics mode) |
| `MOUSEWHEEL` | Wheel notches since the last call, + = up (graphics mode) |
| `MOUSEX` | Mouse cursor X position (graphics mode) |
| `MOUSEY` | Mouse cursor Y position (graphics mode) |
| `WAITKEY` | Block until key pressed |

---

## Gamepad

Works in console and graphics mode. A pad that is not connected reads as
"nothing pressed" (FALSE / 0 / `""`) — no error is raised, so games need no guard code.

| Keyword | Description |
|---------|-------------|
| `GAMEPADS` | Number of connected pads (`GAMEPADS()`) |
| `PADAXIS` | Axis value: sticks -1..1, triggers 0..1 (`PADAXIS(pad, PAD_LX#)`) |
| `PADBUTTON` | 1 if button is pressed (`PADBUTTON(pad, PAD_A#)`) |
| `PADNAME` | Controller name or `""` (`PADNAME(pad)`) |
| `PADRUMBLE` | Rumble the pad: `PADRUMBLE pad, strength, ms` (parentheses optional) |

---

## Arrays
| Keyword | Description |
|---------|-------------|
| `ARRKEY` | Key at 0-based index in insertion order: `ARRKEY(arr$(), i)`; pairs with `LEN(arr$())` for loops |
| `DELARRAY` | Remove entire array |
| `DELKEY` | Remove one array element |
| `HASKEY` | 1 if array element exists |
| `JOIN` | Merge two arrays; src2$ overwrites src1$ on conflict |
| `ROWCOUNT` | Return the size of array in first dimension |

---

## Time
| Keyword | Description |
|---------|-------------|
| `TICKS` | Milliseconds since program start |
| `TIME` | Current date/time as formatted string |

---

## Logic
| Keyword | Description |
|---------|-------------|
| `AND` | Logical AND |
| `FALSE` | 0 |
| `NOT` | Logical NOT |
| `OFF` | Alias for FALSE (used with SCREENLOCK, VSYNC) |
| `ON` | Alias for TRUE (used with SCREENLOCK, VSYNC) |
| `OR` | Logical OR |
| `TRUE` | 1 |

---

## Built-in Constants

See [Built-in Constants](variables-and-constants.md?id=built-in-constants) for the complete list and examples.

[Math constants](variables-and-constants.md?id=math-constants) · [Physics constants](variables-and-constants.md?id=physics-constants) · [System constants](variables-and-constants.md?id=system-constants) · [Color constants](variables-and-constants.md?id=color-constants) · [Keyboard constants](variables-and-constants.md?id=keyboard-constants) · [Gamepad constants](variables-and-constants.md?id=gamepad-constants)

---

## Command Line

Switches for `BazzBasic.exe` itself — not language keywords.

| Switch | Description |
|--------|-------------|
| `-exe` | Compile a program to a standalone .exe: `BazzBasic.exe -exe program.bas` |
| `-lib` | Compile a library to .bb: `BazzBasic.exe -lib library.bas` |
| `-v` | Show version |
| `-version` | Show version (alias of `-v`) |
