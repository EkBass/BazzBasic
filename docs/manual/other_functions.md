## Color Functions

### RGB(r, g, b[, opacity])

`RGB(r, g, b[, opacity])` takes red, green and blue components from 0 to 255. In 2.0 the optional fourth argument sets opacity as a percentage. Use 0 for fully transparent, 100 for fully opaque (the default), or a decimal such as 37.5. Values outside this range are clamped to 0 or 100.

For example, `RGB(255, 0, 0, 50)` draws red at half opacity. Use it with `PSET`, `LINE` (including `B` and `BF`), `CIRCLE`, `PAINT`, `DRAWSTRING` or `LOADSHAPE`. `POINT` reads the resulting RGB color after blending. `COLOR` accepts only palette indices 0–15.

In 2.0, `TRANSPARENT#` equals `RGB(0, 0, 0, 0)` (4294967296). The number `0` selects palette black. Use the named constant for transparency.

```vb
LET red$ = RGB(255, 0, 0)
LET green$ = RGB(0, 255, 0)
LET blue$ = RGB(0, 0, 255)
LET white$ = RGB(255, 255, 255)
LET black$ = RGB(0, 0, 0)
LET purple$ = RGB(128, 0, 128)

PSET 100, 100, RGB(255, 128, 0)          ' Orange pixel
LINE (0, 0)-(100, 100), RGB(0, 255, 0)   ' Green line
CIRCLE 200, 200, 50, RGB(255, 0, 0)      ' Red circle
```

**Tip:** Store frequently used colors in constants for better performance:
```vb
LET COLOR_PLAYER# = RGB(0, 128, 255)
LET COLOR_ENEMY# = RGB(255, 64, 64)
LET COLOR_BG# = RGB(32, 32, 48)
```

## Time Functions

### TIME(format$)
Returns current date/time as a formatted string. Uses .NET DateTime format strings.
```vb
PRINT TIME()                ' Default: "16:30:45"
PRINT TIME("HH:mm:ss")      ' "16:30:45"
PRINT TIME("dd.MM.yyyy")    ' "09.01.2026"
PRINT TIME("yyyy-MM-dd")    ' "2026-01-09"
PRINT TIME("dddd")          ' "Friday"
PRINT TIME("MMMM")          ' "January"
PRINT TIME("dd MMMM yyyy")  ' "09 January 2026"
PRINT TIME("HH:mm")         ' "16:30"
```

> **Note:** `:` in the format follows the Windows regional settings — on a Finnish system `TIME()` and `TIME("HH:mm:ss")` print `18.19.08` (dot as the time separator). For a fixed colon on every system, quote it: `TIME("HH':'mm':'ss")` prints `18:19:08`.

**Common format codes:**

| Code | Description | Example |
|------|-------------|---------|
| HH | Hour (00-23) | 16 |
| mm | Minutes | 30 |
| ss | Seconds | 45 |
| dd | Day | 09 |
| MM | Month (number) | 01 |
| MMM | Month (short) | Jan |
| MMMM | Month (full) | January |
| yy | Year (2 digits) | 26 |
| yyyy | Year (4 digits) | 2026 |
| ddd | Weekday (short) | Fri |
| dddd | Weekday (full) | Friday |

### TICKS
Returns milliseconds elapsed since program started. Useful for timing, animations, and game loops.
```vb
LET start$ = TICKS

FOR i$ = 1 TO 10000
    LET x$ = x$ + 1
NEXT

LET elapsed$ = TICKS - start$
PRINT "Time taken: "; elapsed$; " ms"
```

**Game loop timing example:**
```vb
SCREEN 12
LET lastFrame$ = TICKS
LET frameTime# = 16  ' ~60 FPS

[gameloop]
    LET now$ = TICKS
    IF now$ - lastFrame$ >= frameTime# THEN
        ' Update game logic here
        lastFrame$ = now$
    END IF

    IF INKEY = KEY_ESC# THEN END
    GOTO [gameloop]
```

## Console Functions

### GETCONSOLE(row, col, type)
Reads a character or color from a specific position on the console screen.
Console only — not available in graphics mode.

**Parameters:**
- `row` — row (1-based)
- `col` — column (1-based)
- `type` — 0 = character (as ASCII code), 1 = foreground color, 2 = background color

```vb
CLS
COLOR 11, 1
PRINT "abcdefghi"
PRINT "ABCDEFGHI"
COLOR 1, 9
PRINT "987654321"
COLOR 15, 0

PRINT "Row 2, col 5 char is: " + CHR(GETCONSOLE(2, 5, 0))  ' Output: E
PRINT "Row 1, col 2 foreground color: " + GETCONSOLE(1, 2, 1)  ' Output: 11
PRINT "Row 1, col 3 background color: " + GETCONSOLE(1, 3, 2)  ' Output: 1
```

## Command Line Arguments

### ARGCOUNT
Return the amount of arguments passed to program.

```vb
' BazzBasic.exe test.bas arg1 arg2   (a packaged exe works the same: test.exe arg1 arg2)
PRINT ARGCOUNT ' 2
```

### ARGS()
Returns certain argument, if passed.

```vb
' BazzBasic.exe test.bas arg1 arg2
PRINT ARGS(0)
PRINT ARGS(1)
' Output:
' arg1
' arg2
```

#### Important

- Always check with ARGCOUNT first, is there arguments passed
- ARGCOUNT gives the amount of arguments but ARGS() places first argument in ARGS(0), not in ARGS(1).
- Packaged exes (made with `-exe`) behave identically: `test.exe arg1 arg2` gives ARGCOUNT = 2 and ARGS(0) = "arg1"
- Inside a packaged exe, interpreter flags like `-v` are not special - they arrive as ordinary ARGS() strings (`prog.exe -v` -> ARGS(0) = "-v")

## Variable Functions

### ISSET(name)
Returns `1` if the named **variable** (`$`) or **constant** (`#`) is declared, `0` otherwise. Useful for checking whether `LET` has run on a code path, or for branching on configuration values.

`ISSET` only sees scalar variables and constants. Arrays and array elements are stored in a separate namespace and always return `0` — use the array-specific functions if you need to check those.

```vb
LET a$ = "hello"
LET b$                  ' declared with no value
LET MAX# = 100

PRINT ISSET(a$)         ' 1
PRINT ISSET(b$)         ' 1  (LET declares it even without a value)
PRINT ISSET(MAX#)       ' 1
PRINT ISSET(undef$)     ' 0
PRINT ISSET(UNDEF#)     ' 0
```

**Suffix matters.** `a$` and `A#` are two different names — `$` and `#` are part of the identifier:
```vb
LET a$ = "foo"
PRINT ISSET(a$)  ' 1
PRINT ISSET(A#)  ' 0   - the constant A# does not exist
```

**Arrays return 0.** The array name is not a scalar variable, and array elements are not scalars either:
```vb
DIM arr$
    arr$(0) = "zero"
PRINT ISSET(arr$)        ' 0
PRINT ISSET(arr$(0))     ' 0
PRINT ISSET(arr$(99))    ' 0
```

**Typical use — guarding optional setup:**
```vb
IF NOT ISSET(playerName$) THEN
    LET playerName$ = "Anonymous"
END IF
```

#### Important

- `ISSET` accepts only a single bare variable or constant name. `ISSET(a$ + b$)`, `ISSET("a$")`, `ISSET(42)`, and `ISSET()` are all errors.
- The argument is **not evaluated** — `ISSET(undef$)` is safe and returns `0`, it does not raise an "undefined variable" error.
