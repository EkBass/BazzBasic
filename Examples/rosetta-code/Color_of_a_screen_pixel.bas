' https://ekbass.github.io/BazzBasic/
' https://rosettacode.org/wiki/Color_of_a_screen_pixel

[inits]
    LET SCREEN_W#   = 640
    LET SCREEN_H#   = 480
    LET SCREEN_W2#  = SCREEN_W# / 2
    LET SCREEN_H2#  = SCREEN_H# / 2

    LET pointColor$
    
    SCREEN 0, SCREEN_W#, SCREEN_H#, "Point example"

[main]
    ' place a red pixel on screen
    PSET(SCREEN_W2#, SCREEN_H2#), RED#   ' Red pixel at center

    ' read pixel color from screen
    pointColor$ = POINT(SCREEN_W2#, SCREEN_H2#)

    DRAWSTRING FSTRING("Color value at {{-SCREEN_W2#-}}, {{-SCREEN_H2#-}} is: {{-pointColor$-}}") , 1, 1, RGB(255, 255, 255)

    LET kw$ = WAITKEY()
END

' Output:
' Color value at 320, 240 is: 16711680