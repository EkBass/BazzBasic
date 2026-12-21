' BazzBasic: https://github.com/EkBass/BazzBasic
' DESCRIPTION: Start at [main] and call a subroutine defined above it.
' CATEGORY: control flow
' TAGS: begin, label, gosub, return
' MINVERSION: 1.9

BEGIN [main]    ' Skip the subroutine until GOSUB calls it.

[sub:hello]
    PRINT "Hello from the subroutine!"
RETURN

[main]
    PRINT "Main starts"
    GOSUB [sub:hello]
    PRINT "Back in main"
END
