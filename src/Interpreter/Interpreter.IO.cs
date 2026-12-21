/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Interpreter.IO.cs
 I/O stuff.

 Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/

using BazzBasic.Lexer;
using BazzBasic.Parser;
using System.Runtime.InteropServices;
using System.Text;
using SDL2;

namespace BazzBasic.Interpreter;

public partial class Interpreter
{
    // ========================================================================
    // I/O Commands
    // ========================================================================
    
    private void ExecutePrint()
    {
        _pos++;
        bool endsWithSemicolon = false;
        
        StringBuilder output = new();
        
        while (_pos < _tokens.Count && !_hasError)
        {
            Token token = _tokens[_pos];
            
            // ELSE ends the PRINT list in a one-line IF: IF x THEN PRINT "a" ELSE PRINT "b"
            if (token.Type == TokenType.TOK_NEWLINE || token.Type == TokenType.TOK_EOF ||
                token.Type == TokenType.TOK_COLON || token.Type == TokenType.TOK_ELSE)
                break;
            
            if (token.Type == TokenType.TOK_COMMA)
            {
                output.Append('\t');
                _pos++;
                endsWithSemicolon = false;
                continue;
            }
            
            if (token.Type == TokenType.TOK_SEMICOLON)
            {
                _pos++;
                endsWithSemicolon = true;
                continue;
            }
            
            Value value = EvaluateExpression();
            output.Append(value.AsString());
            endsWithSemicolon = false;
        }

        // An error inside the PRINT list: print nothing (no half-evaluated output)
        if (_hasError) return;
        
        if (Graphics.Graphics.IsInitialized)
        {
            Graphics.Graphics.Print(output.ToString(), !endsWithSemicolon);
        }
        else
        {
            Console.Write(output.ToString());
            if (!endsWithSemicolon)
                Console.WriteLine();
        }
    }

    private void ExecuteInput()
    {
        _pos++;
        
        string prompt = "? ";
        
        // Check for optional print string
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_STRING)
        {
            prompt = _tokens[_pos].StringValue ?? "";
            _pos++;
            Require(TokenType.TOK_COMMA);
        }
        
        // collect variable names. Can be 1 or many many more
        var targets = new List<Token>();
        
        while (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_VARIABLE)
        {
            targets.Add(_tokens[_pos]);
            _pos++;
            
            // Check comma if more variables follow
            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
            {
                _pos++;
            }
            else
            {
                break;
            }
        }
        
        if (targets.Count == 0)
        {
            Error("Expected variable after INPUT");
            return;
        }
        
        string input;
        if (Graphics.Graphics.IsInitialized)
        {
            input = Graphics.Graphics.ReadLine(prompt);
        }
        else
        {
            Console.Write(prompt);
            input = Console.ReadLine() ?? "";
        }
        
        // Split input by comma and whitespace
        // First comma, if no comma's found, use whitespace
        string[] values;
        if (input.Contains(','))
        {
            values = input.Split(',', StringSplitOptions.TrimEntries);
        }
        else
        {
            values = input.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        }
        
        // Set values to variables
        for (int i = 0; i < targets.Count; i++)
        {
            int slot = targets[i].Slot;
            string varName = targets[i].StringValue ?? "";
            string value = i < values.Length ? values[i] : "";
            
            // Check if variable is string type (ends with $)
            if (varName.EndsWith('$'))
            {
                _variables.SetVariable(slot, Value.FromString(value));
            }
            else
            {
                // Try to parse as number
                // This should not be needed anymore since non-typed variables
                // Ill check later
                if (double.TryParse(value, System.Globalization.NumberStyles.Any, 
                    System.Globalization.CultureInfo.InvariantCulture, out double numVal))
                {
                    _variables.SetVariable(slot, Value.FromNumber(numVal));
                }
                else
                {
                    _variables.SetVariable(slot, Value.FromString(value));
                }
            }
        }
    }

    private void ExecuteLineInput()
    {
        _pos++; // Skip LINE
        _pos++; // Skip INPUT
        
        string prompt = "";
        
        // Check for optional prompt string
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_STRING)
        {
            prompt = _tokens[_pos].StringValue ?? "";
            _pos++;
            
            // Comma after prompt is optional
            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
            {
                _pos++;
            }
        }
        
        // Get variable name
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("Expected variable after LINE INPUT");
            return;
        }
        
        int slot = _tokens[_pos].Slot;
        _pos++;
        
        // Print prompt and read entire line
        string input;
        if (Graphics.Graphics.IsInitialized)
        {
            input = Graphics.Graphics.ReadLine(prompt);
        }
        else
        {
            if (!string.IsNullOrEmpty(prompt))
            {
                Console.Write(prompt);
            }
            input = Console.ReadLine() ?? "";
        }
        
        // Store entire line to variable (no splitting)
        _variables.SetVariable(slot, Value.FromString(input));
    }

    private void ExecuteCls()
    {
        _pos++;
        
        if (Graphics.Graphics.IsInitialized)
        {
            Graphics.Graphics.Clear();
            Graphics.Graphics.SetCursorPosition(0, 0);
        }
        else
        {
            try { Console.Clear(); }
            catch (Exception ex) { Error($"CLS: console output not available ({ex.Message})"); }
        }
    }

    private void ExecuteSleep()
    {
        _pos++;
        
        int ms = 0;
        if (!IsEndOfStatement())
        {
            ms = (int)EvaluateExpression().AsNumber();
        }
        
        if (ms > 0 && Graphics.Graphics.IsInitialized)
        {
            // Graphics mode: show the pending frame, then sleep in short slices and
            // keep pumping events so the window stays responsive and can be closed.
            Graphics.Graphics.Flush();
            long end = Environment.TickCount64 + ms;
            while (true)
            {
                Graphics.Graphics.ProcessEvents();
                if (Graphics.Graphics.QuitRequested)
                {
                    _running = false;
                    return;
                }
                long left = end - Environment.TickCount64;
                if (left <= 0) break;
                Thread.Sleep((int)Math.Min(left, 10));
            }
        }
        else if (ms > 0)
        {
            Thread.Sleep(ms);
        }
        else
        {
            Graphics.Graphics.Flush();
            try { Console.ReadKey(true); }
            catch (Exception ex) { Error($"SLEEP: cannot read console input ({ex.Message})"); }
        }
    }


    private Value EvaluateInkeyFunc()
    {
        _pos++;
        
        if (Graphics.Graphics.IsInitialized)
            return Value.FromNumber(Graphics.Graphics.GetLastKey());

        try
        {
            if (Console.KeyAvailable)
                return Value.FromNumber(ReadConsoleKey());
        }
        catch (Exception ex)
        {
            Error($"INKEY: cannot read console input ({ex.Message})");
            return Value.Zero;
        }

        return Value.FromNumber(0);
    }

    // Shared console key reader used by INKEY and WAITKEY
    private static double ReadConsoleKey()
    {
        ConsoleKeyInfo key = Console.ReadKey(true);
        return key.Key switch
        {
            ConsoleKey.Escape    => 27,
            ConsoleKey.Enter     => 13,
            ConsoleKey.Tab       => 9,
            ConsoleKey.Backspace => 8,
            ConsoleKey.Spacebar  => 32,
            ConsoleKey.UpArrow   => 328,
            ConsoleKey.DownArrow => 336,
            ConsoleKey.LeftArrow => 331,
            ConsoleKey.RightArrow => 333,
            ConsoleKey.Insert    => 338,
            ConsoleKey.Delete    => 339,
            ConsoleKey.Home      => 327,
            ConsoleKey.End       => 335,
            ConsoleKey.PageUp    => 329,
            ConsoleKey.PageDown  => 337,
            ConsoleKey.F1        => 315,
            ConsoleKey.F2        => 316,
            ConsoleKey.F3        => 317,
            ConsoleKey.F4        => 318,
            ConsoleKey.F5        => 319,
            ConsoleKey.F6        => 320,
            ConsoleKey.F7        => 321,
            ConsoleKey.F8        => 322,
            ConsoleKey.F9        => 323,
            ConsoleKey.F10       => 324,
            ConsoleKey.F11       => 389,
            ConsoleKey.F12       => 390,
            // Letters normalized to uppercase so KEY_A# matches regardless of shift,
            // consistent with graphics mode. Other keys return the typed character.
            _                    => key.KeyChar is >= 'a' and <= 'z'
                                        ? (double)(key.KeyChar - 32)
                                        : (double)key.KeyChar
        };
    }

    // WAITKEY() or WAITKEY(key1$) or WAITKEY(key1$, key2$, ...)
    // Blocks until a matching key is pressed and returns its value.
    // Without parameters: waits for any key and returns it.
    private Value EvaluateWaitKeyFunc()
    {
        _pos++; // Skip TOK_WAITKEY

        var acceptedKeys = new List<double>();

        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_LPAREN)
        {
            _pos++; // Skip (

            // Empty parens WAITKEY() = accept any key
            if (_tokens[_pos].Type != TokenType.TOK_RPAREN)
            {
                while (true)
                {
                    acceptedKeys.Add(EvaluateExpression().AsNumber());
                    if (_tokens[_pos].Type == TokenType.TOK_COMMA)
                        _pos++; // Skip comma, read next key
                    else
                        break;
                }
            }
            Require(TokenType.TOK_RPAREN, "Expected ')'");
        }

        // Show whatever was drawn before waiting
        Graphics.Graphics.Flush();

        // Loop until a matching key (or any key if no params)
        while (true)
        {
            double key = 0;

            if (Graphics.Graphics.IsInitialized)
            {
                key = Graphics.Graphics.GetLastKey();
                if (Graphics.Graphics.QuitRequested)
                {
                    _running = false;   // window closed → end program cleanly
                    return Value.Zero;
                }
            }
            else
            {
                try
                {
                    if (Console.KeyAvailable)
                        key = ReadConsoleKey();
                }
                catch (Exception ex)
                {
                    Error($"WAITKEY: cannot read console input ({ex.Message})");
                    return Value.Zero;
                }
            }

            if (key != 0)
            {
                if (acceptedKeys.Count == 0 || acceptedKeys.Contains(key))
                    return Value.FromNumber(key);
            }

            System.Threading.Thread.Sleep(16);
        }
    }

    private Value EvaluateRgbFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        int r = (int)EvaluateExpression().AsNumber() & 255;
        Require(TokenType.TOK_COMMA);
        int g = (int)EvaluateExpression().AsNumber() & 255;
        Require(TokenType.TOK_COMMA);
        int b = (int)EvaluateExpression().AsNumber() & 255;
        Require(TokenType.TOK_RPAREN);
        
        // Bit 24 (0x01000000) is a flag distinguishing packed RGB values from
        // palette indices (0-15). Without this, RGB(0,0,255) = 255 would be
        // indistinguishable from palette index 255 and fall through to white.
        // Drawing primitives strip bit 24 implicitly via the r/g/b shifts.
        return Value.FromNumber(0x01000000 | (r << 16) | (g << 8) | b);
    }

    // ========================================================================
    // Mouse Functions
    // ========================================================================
    
    private Value EvaluateMousexFunc()
    {
        _pos++;
        
        if (!Graphics.Graphics.IsInitialized)
        {
            return Value.FromNumber(0);
        }
        
        Graphics.Graphics.UpdateMouse();
        return Value.FromNumber(Graphics.Graphics.MouseX);
    }

    private Value EvaluateMouseyFunc()
    {
        _pos++;
        
        if (!Graphics.Graphics.IsInitialized)
        {
            return Value.FromNumber(0);
        }
        
        Graphics.Graphics.UpdateMouse();
        return Value.FromNumber(Graphics.Graphics.MouseY);
    }

    private Value EvaluateMousebFunc()
    {
        _pos++;
        
        if (!Graphics.Graphics.IsInitialized)
        {
            return Value.FromNumber(0);
        }
        
        Graphics.Graphics.UpdateMouse();
        return Value.FromNumber(Graphics.Graphics.MouseButtons);
    }

    private Value EvaluateMouseleftFunc()
    {
        _pos++;
        if (!Graphics.Graphics.IsInitialized) return Value.FromNumber(0);
        Graphics.Graphics.UpdateMouse();
        return Value.FromNumber((Graphics.Graphics.MouseButtons & 1) != 0 ? 1 : 0);
    }

    private Value EvaluateMousemiddleFunc()
    {
        _pos++;
        if (!Graphics.Graphics.IsInitialized) return Value.FromNumber(0);
        Graphics.Graphics.UpdateMouse();
        return Value.FromNumber((Graphics.Graphics.MouseButtons & 2) != 0 ? 1 : 0);
    }

    private Value EvaluateMouserightFunc()
    {
        _pos++;
        if (!Graphics.Graphics.IsInitialized) return Value.FromNumber(0);
        Graphics.Graphics.UpdateMouse();
        return Value.FromNumber((Graphics.Graphics.MouseButtons & 4) != 0 ? 1 : 0);
    }

    // MOUSEWHEEL or MOUSEWHEEL() (T28): vertical wheel notches since the previous call, then 0.
    // + = rolled away from the user (up), - = toward. Console mode returns 0 like MOUSEX.
    private Value EvaluateMousewheelFunc()
    {
        _pos++;
        // Optional empty parentheses, like TICKS() / GAMEPADS()
        if (Expect(TokenType.TOK_LPAREN))
            Require(TokenType.TOK_RPAREN, "MOUSEWHEEL takes no arguments - use MOUSEWHEEL or MOUSEWHEEL()");
        if (_hasError) return Value.Zero;   // a failed call must not reset the notch count
        if (!Graphics.Graphics.IsInitialized) return Value.Zero;
        return Value.FromNumber(Graphics.Graphics.GetMouseWheel());
    }

    private void ExecuteMouseHide()
    {
        _pos++;
        if (!Graphics.Graphics.IsInitialized) return;
        _ = SDL.SDL_ShowCursor(SDL.SDL_DISABLE);
    }

    private void ExecuteMouseShow()
    {
        _pos++;
        if (!Graphics.Graphics.IsInitialized) return;
        SDL.SDL_ShowCursor(SDL.SDL_ENABLE);
    }

    // ========================================================================
    // Console Reading Functions
    // ========================================================================

    // Windows API imports for reading console
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);
    
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ReadConsoleOutputCharacter(
        IntPtr hConsoleOutput,
        [Out] char[] lpCharacter,
        int nLength,
        COORD dwReadCoord,
        out int lpNumberOfCharsRead);
    
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadConsoleOutputAttribute(
        IntPtr hConsoleOutput,
        [Out] ushort[] lpAttribute,
        int nLength,
        COORD dwReadCoord,
        out int lpNumberOfAttrsRead);
    
    [StructLayout(LayoutKind.Sequential)]
    private struct COORD
    {
        public short X;
        public short Y;
        public COORD(short x,
                     short y) { X = x; Y = y; }
    }
    
    private const int STD_OUTPUT_HANDLE = -11;
    
    // GETCONSOLE(row, column, mode)
    // Uses same (row, column) order as LOCATE for consistency
    // mode 0 = character at position
    // 1 = foreground color
    // 2 = background color

    private Value EvaluateGetConsoleFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        int row = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int column = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int mode = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        // Graphics mode - not supported yet
        if (Graphics.Graphics.IsInitialized)
        {
            return Value.FromNumber(0);
        }
        
        // Convert from 1-based (BASIC) to 0-based (Windows API)
        // COORD is (X, Y) = (column, row) in Windows API
        IntPtr handle = GetStdHandle(STD_OUTPUT_HANDLE);
        COORD coord = new((short)(column - 1), (short)(row - 1));
        
        switch (mode)
        {
            case 0: // Character
                char[] chars = new char[1];
                if (ReadConsoleOutputCharacter(handle, chars, 1, coord, out _))
                {
                    return Value.FromNumber(chars[0]);
                }
                return Value.FromNumber(0);
                
            case 1: // Foreground color
                ushort[] attrs1 = new ushort[1];
                if (ReadConsoleOutputAttribute(handle, attrs1, 1, coord, out _))
                {
                    return Value.FromNumber(attrs1[0] & 0x0F);
                }
                return Value.FromNumber(0);
                
            case 2: // Background color
                ushort[] attrs2 = new ushort[1];
                if (ReadConsoleOutputAttribute(handle, attrs2, 1, coord, out _))
                {
                    return Value.FromNumber((attrs2[0] >> 4) & 0x0F);
                }
                return Value.FromNumber(0);
                
            default:
                return Value.FromNumber(0);
        }
    }

    // CURPOS("row") → 1-based row of current console cursor
    // CURPOS("col") → 1-based column of current console cursor
    // CURPOS()      → "row,col" as string
    private Value EvaluateCurPosFunc()
    {
        _pos++; // skip CURPOS

        string mode = "";
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_LPAREN)
        {
            _pos++; // skip (
            if (_pos < _tokens.Count && _tokens[_pos].Type != TokenType.TOK_RPAREN)
                mode = EvaluateExpression().AsString().ToLowerInvariant();
            Require(TokenType.TOK_RPAREN);
        }

        int left = 0, top = 0;
        try { (left, top) = Console.GetCursorPosition(); }
        catch (Exception ex) { Error($"CURPOS: console output not available ({ex.Message})"); return Value.Zero; }
        int row = top + 1;   // 1-based, matches LOCATE
        int col = left + 1;

        return mode switch
        {
            "row" => Value.FromNumber(row),
            "col" => Value.FromNumber(col),
            _     => Value.FromString($"{row},{col}")
        };
    }
}
