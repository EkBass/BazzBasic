' pipe_pong.bas - answers messages arriving on the named pipe "bb_pong".
' Run this FIRST, then run pipe_ping.bas (which opens the pipe "bb_ping").
' You can also send lines by hand from cmd:  echo hello>\\.\pipe\bb_pong
' Stop by sending "quit".

[inits]
    LET msg$     = ""
    LET running$ = 1

[main]
    OPENPIPE "bb_pong"
    PRINT "pong: listening on pipe bb_pong - send 'quit' to stop"

    WHILE running$
        msg$ = READPIPE()
        IF msg$ <> "" THEN
            PRINT "pong got: "; msg$
            IF msg$ = "quit" THEN
                SHELL("echo bye>\\\\.\pipe\bb_ping")
                running$ = 0
            ELSE
                SHELL("echo pong>\\\\.\pipe\bb_ping")
            END IF
        END IF
        IF TICKS > 60000 THEN
            PRINT "timeout"
            running$ = 0
        END IF
        SLEEP 10
    WEND

    CLOSEPIPE
    PRINT "pong done"
END
