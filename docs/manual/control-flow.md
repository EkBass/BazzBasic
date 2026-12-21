# Control Flow

## IF Statements

### Block IF
Multi-line conditional with THEN on its own:

```vb
IF score$ >= 90 THEN
    PRINT "Grade: A"
    PRINT "Excellent!"
END IF
```

### IF/ELSE
```vb
IF age$ >= 18 THEN
    PRINT "Adult"
ELSE
    PRINT "Minor"
END IF
```

### IF/ELSEIF/ELSE
```vb
IF score$ >= 90 THEN
    PRINT "A"
ELSEIF score$ >= 80 THEN
    PRINT "B"
ELSEIF score$ >= 70 THEN
    PRINT "C"
ELSEIF score$ >= 60 THEN
    PRINT "D"
ELSE
    PRINT "F"
END IF
```

### One-line IF
Jump to label based on condition:

```vb
IF lives$ = 0 THEN GOTO [game_over]
IF key$ = KEY_ESC# THEN GOTO [menu] ELSE GOTO [continue]
IF ready$ = 1 THEN GOSUB [start_game]
```

A one-line IF may also appear as a statement inside a block IF part, and its `ELSE` always binds to the one-line IF itself, never to the enclosing block â for example, `IF a$ = 1 THEN IF b$ = 1 THEN x$ = 1 ELSE x$ = 2` inside a block IF runs as one statement of that block part.

## FOR Loops
**Note:** FOR auto-declares the loop variable — no LET needed.

### Basic FOR
```vb
FOR i$ = 1 TO 10
    PRINT i$
NEXT
```

### FOR with STEP
```vb
FOR i$ = 0 TO 100 STEP 10
    PRINT i$
NEXT
```

### Counting Down
```vb
FOR i$ = 10 TO 1 STEP -1
    PRINT i$
NEXT
PRINT "Liftoff!"
```

### Nested FOR
```vb
FOR row$ = 1 TO 3
    FOR col$ = 1 TO 3
        PRINT row$; ","; col$; " ";
    NEXT
    PRINT ""
NEXT
```

### Leaving a FOR Early: EXIT FOR
`EXIT FOR` stops the innermost FOR loop and continues after its `NEXT`. The loop variable keeps the value it had when the loop was left.
```vb
FOR i$ = 1 TO 100
    IF i$ * i$ > 50 THEN EXIT FOR
NEXT
PRINT "First square over 50: "; i$   ' 8
```

## WHILE Loops
Repeat while condition is true:
```vb
LET count$ = 0
WHILE count$ < 5
    PRINT count$
    count$ = count$ + 1
WEND
```

### Infinite Loop with Exit Condition: EXIT WHILE
`EXIT WHILE` stops the innermost WHILE loop and continues after its `WEND`.
```vb
WHILE 1
    LET key$ = INKEY
    IF key$ = KEY_ESC# THEN EXIT WHILE
    ' Game logic here
WEND

PRINT "Goodbye"
```

### Notes on EXIT WHILE and EXIT FOR
- They work anywhere inside the loop: in a one-line IF, inside an IF...END IF block, or inside an inner loop of the other kind. `EXIT WHILE` inside a FOR that sits in a WHILE leaves both loops.
- Only the innermost loop of the named kind is left. To leave several nested loops at once, use a flag variable.
- Inside `DEF FN`, EXIT can only leave loops that are inside the function.
- `EXIT` without a loop of that kind is an error: `EXIT WHILE without WHILE`.
- Prefer EXIT over `GOTO` out of a loop. A GOTO leaves the loop's bookkeeping behind; doing it repeatedly (for example once per frame) slowly fills up memory and can confuse later `NEXT` statements.

## Labels and GOTO
Labels are marked with square brackets:

```vb
[start]
    PRINT "Starting..."
    GOTO [main]

[main]
    PRINT "Main section"
    GOTO [end]

[end]
    PRINT "Done"
    END
```

### BEGIN — the entry point
`BEGIN [label]` is a `GOTO` that may appear only **once** per program — a second `BEGIN` stops with `Error at line N: Only one BEGIN allowed per program.` Use BEGIN to point out from where the interpreter should start the execution.

Practical pattern: keep the `[sub:...]` blocks at the top of the file, put `BEGIN [main]` on the first line, then the main code — the jump skips the subroutines:

```vb
BEGIN [main]

[sub:greet]
    PRINT "Hello from the subroutine!"
RETURN

[main]
    GOSUB [sub:greet]
    PRINT "Main program"
    END
```

An unknown target label fails before any code runs: `Error at line N: BEGIN label [X] not found`. `BEGIN` accepts the same target forms as `GOTO` (a `[label]`, or a variable/constant holding a label name — see "Variables as GOTO/GOSUB targets" below). `BEGIN` must be at top level, not inside `DEF FN`: a `BEGIN` inside a function stops the program before anything runs with `Error at line N: BEGIN cannot be inside DEF FN.` — even when the target label is inside the same function, because a program cannot start inside a function. (Inside a loop, `BEGIN` works like `GOTO` — jumping out of a loop leaves its bookkeeping behind, see the EXIT note above.)

Execution always starts at the first line of the file — `BEGIN` is a jump that fires when reached, like `GOTO`. So if `BEGIN` is not on line 1, the code above it still runs first.

## GOSUB and RETURN
Call a subroutine and return:

```vb
PRINT "Before subroutine"
GOSUB [greet]
PRINT "After subroutine"
END

[greet]
    PRINT "Hello!"
    RETURN
```

### Nested GOSUB
```vb
GOSUB [level1]
END

[level1]
    PRINT "Level 1"
    GOSUB [level2]
    PRINT "Back to Level 1"
    RETURN

[level2]
    PRINT "Level 2"
    RETURN
```

### Variables as GOTO/GOSUB targets
A variable or constant containing a label string can be used as a jump target:

```vb
LET foo$ = "[start]"
LET bar# = "[jump]"
GOTO foo$

[start]
PRINT "[start]"
GOSUB bar#
PRINT "Ending line"
END

[jump]
PRINT "[jump]"
RETURN
```

`BEGIN` takes the same target forms as `GOTO`: `BEGIN [label]` or `BEGIN var$`.

See `Examples/console/begin.bas` for a complete example.

### Function Scope and Labels
Inside user-defined functions, GOTO and GOSUB can only jump to labels within the same function (`BEGIN` cannot appear inside `DEF FN` at all — it fails before anything runs: `Error at line N: BEGIN cannot be inside DEF FN.`):

```vb
DEF FN test$(x$)
    [local_label]
    IF x$ < 10 THEN
        x$ = x$ + 1
        GOTO [local_label]    ' OK - within function
    END IF
    RETURN x$
END DEF

[outside]
' GOTO [outside] from inside the function above would cause an error
PRINT "Outside"
```

## END
Terminates program execution.

```vb
IF error$ THEN
    PRINT "Error occurred"
    END
END IF
PRINT "This runs if no error"
```

## SLEEP
Pause execution for specified milliseconds.

```vb
PRINT "Wait 2 seconds..."
SLEEP 2000
PRINT "Done!"
```

## Line Continuation

Long expressions and statements can be split across multiple lines. BazzBasic figures this out automatically — there is no special continuation character to remember (no `\`, no `_`, no `&`).

A newline is treated as a continuation (instead of ending the statement) when **either**:

1. The previous token cannot legally end an expression — a binary operator, comma, compound-assign, or open paren.
2. You are inside an open `( ... )` pair.

### Operator-driven continuation

Any line ending in an "incomplete" token continues on the next line. Empty lines and trailing comments between the parts are tolerated.

```vb
LET total$ = price$ * count$ -
             discount$

LET msg$ = "Hello, " +
           name$ +
           "!"

IF score$ >= 0 AND
   score$ <= 100 THEN
    PRINT "Valid score"
END IF

LET counter$ +=
    step$
```

The full list of operators that trigger continuation: `+`, `-`, `*`, `/`, `%`, `=`, `<>`, `<`, `<=`, `>`, `>=`, `AND`, `OR`, `+=`, `-=`, `*=`, `/=`, and `,`.

> **Note:** `MOD` is a function (`MOD(a, b)`), not an operator, so it does not trigger continuation. The symbol `%` does.

### Paren-driven continuation

Anything inside an unmatched `(` keeps reading until the matching `)`, regardless of newlines:

```vb
LET dist$ = DISTANCE(
    x1$, y1$,
    x2$, y2$
)

LET val$ = MAX(
    MIN(100, score$),
    0
)

DIM grid$
    grid$(0,
          0) = "X"
```

Both mechanisms can be combined freely:

```vb
LET total$ = (
    base$ +
    tax$ -
    discount$
)
```

### Watch out

Forgetting to close a `(` makes the lexer keep eating lines until it finds a matching `)` (or runs out of source). The eventual error message can be far from the actual mistake — count your parentheses if a long file suddenly stops parsing the way you expect.

## See Also
- [Operators](operators.md) — comparison and logical operators
- [Input Functions](input_functions.md) — INKEY, KEYDOWN, WAITKEY
- [Statements A-Z](statements.md) — PRINT, INPUT, CLS, etc.
