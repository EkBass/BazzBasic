' pipe_ping.bas - sends "ping" to the pipe "bb_pong" and waits for the reply
' on its own pipe "bb_ping". Run pipe_pong.bas first, then this program.
' Both programs exit after the exchange (pong answers "quit" with "bye").
' Note: a message must not end with a digit before ">" - cmd reads 1>, 2>...
' as a stream redirect and the line never reaches the pipe.

[inits]
    LET msg$    = ""
    LET i$      = 0
    LET waited$ = 0

[main]
    OPENPIPE "bb_ping"
    PRINT "ping: pipe bb_ping open, sending to bb_pong"

    WHILE i$ < 3
        i$ += 1
        SHELL("echo ping>\\\\.\pipe\bb_pong")
        PRINT "ping -> bb_pong (round "; i$; ")"

        ' wait up to 3 s for the reply
        waited$ = 0
        msg$ = ""
        WHILE msg$ = "" AND waited$ < 300
            msg$ = READPIPE()
            SLEEP 10
            waited$ += 1
        WEND

        IF msg$ <> "" THEN
            PRINT "bb_ping <- "; msg$
        ELSE
            PRINT "no reply (is pipe_pong.bas running?)"
        END IF
    WEND

    ' tell pong to stop, then wait for its "bye"
    SHELL("echo quit>\\\\.\pipe\bb_pong")
    waited$ = 0
    msg$ = ""
    WHILE msg$ <> "bye" AND waited$ < 300
        msg$ = READPIPE()
        SLEEP 10
        waited$ += 1
    WEND
    IF msg$ = "bye" THEN PRINT "bb_ping <- bye"

    CLOSEPIPE
    PRINT "ping done"
END
