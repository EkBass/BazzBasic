' OPENPIPE / READPIPE / CLOSEPIPE test
' Send from cmd while this runs:   echo hello>\\.\pipe\bbtest
' Send "quit" to stop. Stops by itself after 30 s.

[inits]
    LET msg$   = ""
    LET count$ = 0
    LET running$ = 1

[main]
    OPENPIPE "bbtest"
    PRINT "Pipe open: bbtest"

    WHILE running$
        msg$ = READPIPE()
        IF msg$ <> "" THEN
            count$ += 1
            PRINT count$; ": ["; msg$; "]"
            IF msg$ = "quit" THEN running$ = 0
        END IF
        IF TICKS > 30000 THEN
            PRINT "Timeout"
            running$ = 0
        END IF
        SLEEP 10
    WEND

    CLOSEPIPE
    CLOSEPIPE                 ' second call must be a silent no-op
    PRINT "Closed after "; count$; " message(s)."
END
