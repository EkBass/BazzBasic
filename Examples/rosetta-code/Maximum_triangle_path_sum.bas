' https://ekbass.github.io/BazzBasic
' https://rosettacode.org/wiki/Maximum_triangle_path_sum

[inits]
    DIM big$
    DIM small$
    DIM m$
    DIM parts$
    LET useSmall$ = 0
    LET rowCount$ = 0
    LET row$
    LET n$
    big$(0) = "55"
    big$(1) = "94 48"
    big$(2) = "95 30 96"
    big$(3) = "77 71 26 67"
    big$(4) = "97 13 76 38 45"
    big$(5) = "07 36 79 16 37 68"
    big$(6) = "48 07 09 18 70 26 06"
    big$(7) = "18 72 79 46 59 79 29 90"
    big$(8) = "20 76 87 11 32 07 07 49 18"
    big$(9) = "27 83 58 35 71 11 25 57 29 85"
    big$(10) = "14 64 36 96 27 11 58 56 92 18 55"
    big$(11) = "02 90 03 60 48 49 41 46 33 36 47 23"
    big$(12) = "92 50 48 02 36 59 42 79 72 20 82 77 42"
    big$(13) = "56 78 38 80 39 75 02 71 66 66 01 03 55 72"
    big$(14) = "44 25 67 84 71 67 11 61 40 57 58 89 40 56 36"
    big$(15) = "85 32 25 85 57 48 84 35 47 62 17 01 01 99 89 52"
    big$(16) = "06 71 28 75 94 48 37 10 23 51 06 48 53 18 74 98 15"
    big$(17) = "27 02 92 23 08 71 76 84 15 52 92 63 81 10 44 10 69 93"
    small$(0) = "55"
    small$(1) = "94 48"
    small$(2) = "95 30 96"
    small$(3) = "77 71 26 67"

[main]
    IF ARGCOUNT > 0 THEN
        IF NOT (ARGS(0) = "small") THEN
            PRINT "error: unknown argument"
            END
        END IF
        IF ARGS(0) = "small" THEN useSmall$ = 1
    END IF
    rowCount$ = LEN(big$())
    IF useSmall$ THEN
        rowCount$ = LEN(small$())
    END IF
    FOR r$ = 0 TO rowCount$ - 1
        row$ = big$(r$)
        IF useSmall$ THEN
            row$ = small$(r$)
        END IF
        n$ = SPLIT(parts$, row$, " ")
        FOR c$ = 0 TO n$ - 1
            m$(r$, c$) = VAL(parts$(c$))
        NEXT
    NEXT
    FOR r$ = rowCount$ - 2 TO 0 STEP -1
        FOR c$ = 0 TO r$
            m$(r$, c$) = m$(r$, c$) + MAX(m$(r$ + 1, c$), m$(r$ + 1, c$ + 1))
        NEXT
    NEXT
    PRINT "maximum triangle path sum = " + m$(0, 0)
END
