/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Lexer\TokenType.cs
 Token Types

 Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/

namespace BazzBasic.Lexer;

public enum TokenType
{
    /*
     * After ver. 0.7 DO NOT change the numeric values of existing tokens!
     * Find next free from the proper category and use that.
     */
    // Before 1.0, adjust these alphabetically
    // I did change the numeric values, sorry, but I did it in a way that allows for future expansion and keeps related tokens together.
    // ========================================================================
    // Control Flow Keywords 1 - 50
    // ========================================================================
    TOK_DEF = 1,
    TOK_DIM                 = 2,
    TOK_END                 = 3,
    TOK_ENDIF               = 4,
    TOK_ELSE                = 5,
    TOK_ELSEIF              = 6,
    TOK_FN                  = 7,
    TOK_FOR                 = 8,
    TOK_GOSUB               = 9,
    TOK_GOTO                = 10,
    TOK_IF                  = 11,
    TOK_INCLUDE             = 12,
    TOK_LET                 = 13,
    TOK_NEXT                = 14,
    TOK_PRINT               = 15,
    TOK_REM                 = 16,
    TOK_RETURN              = 17,
    TOK_STEP                = 18,
    TOK_THEN                = 19,
    TOK_TO                  = 20,
    TOK_WEND                = 21,
    TOK_WHILE               = 22,
    TOK_EXIT                = 23,   // EXIT WHILE / EXIT FOR (1.6)
    TOK_BEGIN               = 24,   // BEGIN [label] - like GOTO, but only once per program (1.9)

    // ========================================================================
    // I/O Keywords 51 - 100
    // ========================================================================
    TOK_CLS                 = 51,
    TOK_COLOR               = 52,
    TOK_GETCONSOLE          = 53,
    TOK_INPUT               = 54,
    TOK_LOCATE              = 55,
    TOK_SLEEP               = 56,

    // ========================================================================
    // Graphics Keywords 101 - 130
    // ========================================================================
    TOK_B                   = 101,          // Box flag for LINE
    TOK_BF                  = 102,         // Box Filled flag for LINE
    TOK_CIRCLE              = 103,
    TOK_DRAWSHAPE           = 104,
    TOK_HIDESHAPE           = 105,
    TOK_LINE                = 106,
    TOK_LOADIMAGE           = 107,
    TOK_LOADSHAPE           = 108,
    TOK_MOVESHAPE           = 109,
    TOK_PAINT               = 110,
    TOK_POINT               = 111,      // Read pixel color at x,y
    TOK_PSET                = 112,
    TOK_REMOVESHAPE         = 113,
    TOK_ROTATESHAPE         = 114,
    TOK_SCALESHAPE          = 115,
    TOK_SCREEN              = 116,
    TOK_SCREENLOCK          = 117,
    TOK_SHOWSHAPE           = 118,
    TOK_VSYNC               = 119,
    TOK_FULLSCREEN          = 120,
    TOK_LOADSHEET           = 121,
    TOK_LOADFONT            = 122,
    TOK_DRAWSTRING          = 123,
    TOK_SAVESCREEN          = 124,      // Save canvas as PNG (30.10.2026)

    // ========================================================================
    // Network Keywords 130 - 149
    // ========================================================================
    TOK_HTTPGET             = 130,
    TOK_HTTPPOST            = 131,
    TOK_ASJSON              = 132,
    TOK_ASARRAY             = 133,
    TOK_LOADJSON            = 134,
    TOK_SAVEJSON            = 135,
    TOK_STARTLISTEN         = 136,
    TOK_GETREQUEST          = 137,
    TOK_SENDRESPONSE        = 138,
    TOK_STOPLISTEN          = 139,
    TOK_HTTPERROR           = 140,
    TOK_ASXML               = 141,      // XML light model (6.11.2026)
    TOK_LOADXML             = 142,
    TOK_SAVEXML             = 143,
    TOK_OPENPIPE            = 144,      // Named pipe mailbox (28.11.2026)
    TOK_READPIPE            = 145,
    TOK_CLOSEPIPE           = 146,

    // ========================================================================
    // Sound Keywords 151 - 200
    // ========================================================================
    TOK_LOADSOUND           = 151,
    TOK_SOUNDONCE           = 152,
    TOK_SOUNDONCEWAIT       = 153,
    TOK_SOUNDREPEAT         = 154,
    TOK_SOUNDSTOP           = 155,
    TOK_SOUNDSTOPALL        = 156,

    // ========================================================================
    // File Keywords 201 - 250
    // ========================================================================
    TOK_FILEREAD            = 201,
    TOK_FILEEXISTS          = 202,
    TOK_FILEWRITE           = 203,
    TOK_FILEAPPEND          = 204,
    TOK_FILEDELETE          = 205,
    TOK_SHELL               = 206,
    TOK_BASE64ENCODE        = 207,
    TOK_BASE64DECODE        = 208,
    TOK_SHA256              = 209,
    TOK_FILELIST            = 210,

    // ========================================================================
    // Built-in Functions 251 - 400
    // ========================================================================
    // Math
    TOK_ABS                 = 251,
    TOK_ATAN                = 252,
    TOK_CINT                = 253,
    TOK_COS                 = 254,
    TOK_CEIL                = 255,
    TOK_EXP                 = 256,
    TOK_FLOOR               = 257,
    TOK_INT                 = 258,
    TOK_LOG                 = 259,
    TOK_MAX                 = 260,
    TOK_MIN                 = 261,
    TOK_MOD                 = 262,
    TOK_POW                 = 263,
    TOK_RND                 = 264,
    TOK_ROUND               = 265,
    TOK_SGN                 = 266,
    TOK_SIN                 = 267,
    TOK_SQR                 = 268,
    TOK_TAN                 = 269,
    TOK_PI                  = 270,
    TOK_RAD                 = 271,
    TOK_DEG                 = 272,
    TOK_HPI                 = 273,
    TOK_FASTTRIG            = 274,
    TOK_FASTSIN             = 275,
    TOK_FASTCOS             = 276,
    TOK_FASTRAD             = 277,
    TOK_QPI                 = 278,
    TOK_TAU                 = 279,
    TOK_BETWEEN             = 280,
    TOK_EULER               = 281,
    TOK_DISTANCE            = 282,
    TOK_CLAMP               = 283,
    TOK_LERP                = 284,
    TOK_INBETWEEN           = 285,
    TOK_ATAN2               = 286,
    TOK_ISSET               = 287,
	TOK_GRAV				= 288,
	TOK_GRAV_E				= 289,
	TOK_PHI					= 290,

    // String
    TOK_ASC                 = 300,
    TOK_CHR                 = 301,
    TOK_INSTR               = 302,
    TOK_INVERT              = 303,
    TOK_LCASE               = 304,
    TOK_LEFT                = 305,
    TOK_LEN                 = 306,
    TOK_LTRIM               = 307,
    TOK_MID                 = 308,
    TOK_REPEAT              = 309,
    TOK_REPLACE             = 310,
    TOK_RIGHT               = 311,
    TOK_RTRIM               = 312,
    TOK_SRAND               = 313,
    TOK_SPLIT               = 314,
    TOK_STR                 = 315,
    TOK_TRIM                = 316,
    TOK_UCASE               = 317,
    TOK_VAL                 = 318,
    TOK_FSTRING             = 319,
    TOK_SAME                = 320,

    // Input/Mouse
    TOK_INKEY               = 350,
    TOK_MOUSEB              = 351,      // Deprecated - kept for binary compat
    TOK_MOUSEX              = 352,
    TOK_MOUSEY              = 353,
    TOK_RGB                 = 354,
    TOK_KEYDOWN             = 355,
    TOK_WAITKEY             = 356,
    TOK_MOUSELEFT           = 357,
    TOK_MOUSEMIDDLE         = 358,
    TOK_MOUSERIGHT          = 359,
    TOK_MOUSEHIDE           = 360,
    TOK_MOUSESHOW           = 361,
    TOK_MOUSEWHEEL          = 362,

    // Array functions
    TOK_DELARRAY            = 370,
    TOK_DELKEY              = 371,
    TOK_HASKEY              = 372,
    TOK_JOIN                = 373,
    TOK_CURPOS              = 374,
    TOK_ROWCOUNT            = 375,
    TOK_ARGS                = 376,
    TOK_ARGCOUNT            = 377,
    TOK_ARRKEY              = 378,

    // Time functions
    TOK_TICKS               = 380,
    TOK_TIME                = 381,

    // ========================================================================
    // Logic Keywords 400 - 450
    // ========================================================================
    TOK_AND                 = 400,
    TOK_FALSE               = 410,
    TOK_NOT                 = 402,
    TOK_OFF                 = 403,
    TOK_ON                  = 404,
    TOK_OR                  = 405,
    TOK_TRUE                = 406,


    // ========================================================================
    // Operators 450 - 500
    // ========================================================================
    TOK_COLON               = 450,              // :
    TOK_COMMA               = 451,              // ,
    TOK_DIVIDE              = 452,              // /
    TOK_EQUALS              = 453,              // =
    TOK_GREATER             = 454,              // >
    TOK_GREATER_EQ          = 455,              // >=
    TOK_LESS                = 456,              // <
    TOK_LESS_EQ             = 457,              // <=
    TOK_LPAREN              = 458,              // (
    TOK_MINUS               = 459,              // -
    TOK_MODULO              = 460,              // % (MOD)
    TOK_MULTIPLY            = 461,              // *
    TOK_NOT_EQUALS          = 462,              // <>
    TOK_PLUS                = 463,              // +
    TOK_RPAREN              = 464,              // )
    TOK_SEMICOLON           = 465,              // ;
    TOK_PLUS_ASSIGN         = 466,              // +=
    TOK_MINUS_ASSIGN        = 467,              // -=
    TOK_MULTIPLY_ASSIGN     = 468,              // *=
    TOK_DIVIDE_ASSIGN       = 469,              // /=

    // ========================================================================
    // Literals 501 - 550
    // ========================================================================
    TOK_CONSTANT            = 501,          // StringValue = constant name (ends with #)
    TOK_LABEL               = 502,          // StringValue = label name
    TOK_NUMBER              = 503,          // NumValue contains the number
    TOK_STRING              = 504,          // StringValue contains the string
    TOK_VARIABLE            = 505,          // StringValue = variable name (ends with $)

    // ========================================================================
    // Special 551+
    // ========================================================================
    // 551 free (was TOK_BEEB, removed 15.10.2026)
    TOK_EOF                 = 552,
    TOK_NEWLINE             = 553,

    // ========================================================================
    // Gamepad 600 - 649 (added v1.5)
    // ========================================================================
    TOK_GAMEPADS            = 600,
    TOK_PADBUTTON           = 601,
    TOK_PADAXIS             = 602,
    TOK_PADNAME             = 603,
    TOK_PADRUMBLE           = 604,
}
