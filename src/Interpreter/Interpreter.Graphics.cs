/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Interpreter.Graphics.cs
 Graphics Commands

 Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/
using BazzBasic.Lexer;
using BazzBasic.Parser;

namespace BazzBasic.Interpreter;

public partial class Interpreter
{
    // ========================================================================
    // Graphics Commands
    // ========================================================================
    
    private void ExecuteScreen()
    {
        _pos++;
        
        int mode = 0;
        int width = 640;
        int height = 480;
        string title = "BazzBasic";
        bool customDimensions = false;
        
        if (!IsEndOfStatement())
        {
            int first = (int)EvaluateExpression().AsNumber();

            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
            {
                _pos++;

                // Peek: if next token is a string, syntax is SCREEN width, "title"
                // If next token is a number, could be SCREEN width, height or SCREEN mode, width
                if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_STRING)
                {
                    // SCREEN width, "title"
                    width = first;
                    height = 480;
                    title = EvaluateExpression().AsString();
                    customDimensions = true;
                }
                else
                {
                    int second = (int)EvaluateExpression().AsNumber();

                    // If first > 13 it can't be a classic mode number → treat as width
                    if (first > 13)
                    {
                        width = first;
                        height = second;
                        customDimensions = true;
                    }
                    else
                    {
                        // Classic: SCREEN mode, width, height
                        mode = first;
                        width = second;
                        customDimensions = true;
                    }

                    if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
                    {
                        _pos++;
                        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_STRING)
                        {
                            // SCREEN width, height, "title"
                            title = EvaluateExpression().AsString();
                        }
                        else
                        {
                            // SCREEN mode, width, height  (old style with mode)
                            height = (int)EvaluateExpression().AsNumber();
                            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
                            {
                                _pos++;
                                title = EvaluateExpression().AsString();
                            }
                        }
                    }
                }
            }
            else
            {
                // SCREEN mode  (single param = classic mode)
                mode = first;
            }
        }

        // Classic 80s modes - only apply if no custom dimensions were provided
        // When custom dimensions are given (e.g., SCREEN 0, 800, 600), use those instead
        if (!customDimensions)
        {
            switch (mode)
            {
                case 0:
                    width = 640;
                    height = 400;
                    break;
                case 1:
                    width = 320;
                    height = 200;
                    break;
                case 2:
                    width = 640;
                    height = 350;
                    break;
                case 7:
                    width = 320;
                    height = 200;
                    break;
                case 9:
                    width = 640;
                    height = 350;
                    break;
                case 12:
                    width = 640;
                    height = 480;
                    break;
                case 13:
                    width = 320;
                    height = 200;
                    break;
            }
        }
        
        try
        {
            Graphics.Graphics.Initialize(width, height, title);
        }
        catch (Exception ex)
        {
            Error($"Failed to initialize graphics: {ex.Message}");
        }
    }

    private void ExecuteScreenlock()
    {
        _pos++;
        
        // Check for ON or OFF
        bool locked = true; // Default to ON
        
        if (_pos < _tokens.Count)
        {
            if (_tokens[_pos].Type == TokenType.TOK_ON)
            {
                locked = true;
                _pos++;
            }
            else if (_tokens[_pos].Type == TokenType.TOK_OFF)
            {
                locked = false;
                _pos++;
            }
        }
        
        Graphics.Graphics.SetScreenLock(locked);
    }

    // Read a color argument as a 32-bit int. ARGB constants (RED# = 0xFFFF0000) exceed
    // int.MaxValue, so cast via long: a direct (int)double overflows to int.MinValue.
    private int ReadColorInt() => (int)(long)EvaluateExpression().AsNumber();

    private void ExecutePset()
    {
        _pos++;
        
        Require(TokenType.TOK_LPAREN);
        int x = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int y = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            int color = ReadColorInt();
            
            Graphics.Graphics.ApplyColor(color);
        }
        
        Graphics.Graphics.SetPixel(x, y);
        Graphics.Graphics.Present();
    }

    private void ExecuteLine()
    {
        _pos++;
        
        Require(TokenType.TOK_LPAREN);
        int x1 = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int y1 = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        Require(TokenType.TOK_MINUS);
        
        Require(TokenType.TOK_LPAREN);
        int x2 = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int y2 = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            int color = ReadColorInt();
            
            Graphics.Graphics.ApplyColor(color);
            
            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
            {
                _pos++;
                if (_pos < _tokens.Count)
                {
                    bool isBF = _tokens[_pos].Type == TokenType.TOK_BF;
                    bool isB  = _tokens[_pos].Type == TokenType.TOK_B;
                    if (isBF || isB)
                    {
                        _pos++;
                        // Both corners are inclusive (QBasic semantics, same as plain LINE).
                        // Corners may be given in any order.
                        int left = Math.Min(x1, x2);
                        int top  = Math.Min(y1, y2);
                        int w    = Math.Abs(x2 - x1) + 1;
                        int h    = Math.Abs(y2 - y1) + 1;
                        Graphics.Graphics.DrawRect(left, top, w, h, isBF);
                        Graphics.Graphics.Present();
                        return;
                    }
                }
            }
        }
        
        Graphics.Graphics.DrawLine(x1, y1, x2, y2);
        Graphics.Graphics.Present();
    }

    private void ExecuteCircle()
    {
        _pos++;
        
        Require(TokenType.TOK_LPAREN);
        int centerX = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int centerY = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        Require(TokenType.TOK_COMMA);
        int radius = (int)EvaluateExpression().AsNumber();
        
        bool filled = false;
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            int color = ReadColorInt();
            
            Graphics.Graphics.ApplyColor(color);
            
            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
            {
                _pos++;
                while (_pos < _tokens.Count && !_hasError && !IsEndOfStatement())
                {
                    if (_tokens[_pos].Type == TokenType.TOK_NUMBER)
                    {
                        double fillFlag = EvaluateExpression().AsNumber();
                        filled = fillFlag != 0;
                        break;
                    }
                    _pos++;
                }
            }
        }
        
        Graphics.Graphics.DrawCircle(centerX, centerY, radius, filled);
        Graphics.Graphics.Present();
    }

    private void ExecutePaint()
    {
        _pos++;
        
        Require(TokenType.TOK_LPAREN);
        int x = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int y = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        Require(TokenType.TOK_COMMA);
        int color = ReadColorInt();
        
        // Optional border color, QB/FreeBASIC style: PAINT (x, y), fill[, border].
        // Without it the fill color acts as the border (QB default).
        int border = color;
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            border = ReadColorInt();
        }
        
        Graphics.Graphics.Paint(x, y, color, border);
        Graphics.Graphics.Present();
    }

    private void ExecuteLocate()
    {
        _pos++;
        
        int row = (int)EvaluateExpression().AsNumber();
        int col = 1;
        
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            col = (int)EvaluateExpression().AsNumber();
        }
        
        if (Graphics.Graphics.IsInitialized)
        {
            Graphics.Graphics.SetCursorPosition(row - 1, col - 1);
        }
        else
        {
            try
            {
                Console.SetCursorPosition(col - 1, row - 1);
            }
            catch
            {
                // Ignore out of screen
            }
        }
    }

    private void ExecuteColor()
    {
        _pos++;
        
        int fg = ReadColorInt();
        int bg = 0;
        
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            bg = ReadColorInt();
        }
        
        if (Graphics.Graphics.IsInitialized)
        {
            Graphics.Graphics.SetColorFromIndex(fg);
            Graphics.Graphics.SetBackgroundColor(
                (MapColorToRGB(bg) >> 16) & 0xFF,
                (MapColorToRGB(bg) >> 8) & 0xFF,
                MapColorToRGB(bg) & 0xFF
            );
        }
        else
        {
            try
            {
                Console.ForegroundColor = MapColor(fg);
                Console.BackgroundColor = MapColor(bg);
            }
            catch
            {
                // Ignore invalid colors
            }
        }
    }

    private static ConsoleColor MapColor(int basicColor)
    {
        return (basicColor & 15) switch
        {
            0 => ConsoleColor.Black,
            1 => ConsoleColor.DarkBlue,
            2 => ConsoleColor.DarkGreen,
            3 => ConsoleColor.DarkCyan,
            4 => ConsoleColor.DarkRed,
            5 => ConsoleColor.DarkMagenta,
            6 => ConsoleColor.DarkYellow,
            7 => ConsoleColor.Gray,
            8 => ConsoleColor.DarkGray,
            9 => ConsoleColor.Blue,
            10 => ConsoleColor.Green,
            11 => ConsoleColor.Cyan,
            12 => ConsoleColor.Red,
            13 => ConsoleColor.Magenta,
            14 => ConsoleColor.Yellow,
            15 => ConsoleColor.White,
            _ => ConsoleColor.Gray
        };
    }

    private static int MapColorToRGB(int basicColor)
    {
        var (r, g, b) = (basicColor & 15) switch
        {
            0 => (0, 0, 0),
            1 => (0, 0, 170),
            2 => (0, 170, 0),
            3 => (0, 170, 170),
            4 => (170, 0, 0),
            5 => (170, 0, 170),
            6 => (170, 85, 0),
            7 => (170, 170, 170),
            8 => (85, 85, 85),
            9 => (85, 85, 255),
            10 => (85, 255, 85),
            11 => (85, 255, 255),
            12 => (255, 85, 85),
            13 => (255, 85, 255),
            14 => (255, 255, 85),
            15 => (255, 255, 255),
            _ => (255, 255, 255)
        };
        
        return (r << 16) | (g << 8) | b;
    }
    
    // ========================================================================
    // Shape/Sprite stuff
    // ========================================================================
    
    private Value EvaluateLoadshapeFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        
        string shapeType = EvaluateExpression().AsString().ToUpperInvariant();
        Require(TokenType.TOK_COMMA);
        double width = EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        double height = EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int color = ReadColorInt();
        Require(TokenType.TOK_RPAREN);
        
        if (!Graphics.Graphics.IsInitialized)
        {
            Error("Graphics mode not initialized. Use SCREEN first.");
            return Value.FromString("");
        }
        
        Graphics.ShapeType type = shapeType switch
        {
            "RECTANGLE" => Graphics.ShapeType.Rectangle,
            "CIRCLE" => Graphics.ShapeType.Circle,
            "TRIANGLE" => Graphics.ShapeType.Triangle,
            _ => Graphics.ShapeType.Rectangle
        };
        
        string id = Graphics.ShapeManager.CreateShape(type, width, height, Graphics.Graphics.ResolveColorPacked(color));
        return Value.FromString(id);
    }
    
    private Value EvaluateLoadimageFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        
        string filepath = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        
        if (!Graphics.Graphics.IsInitialized)
        {
            Error("Graphics mode not initialized. Use SCREEN first.");
            return Value.FromString("");
        }

        // HTTP(S) URL → download to program root directory, then load as normal
        if (filepath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            filepath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                using var client = new System.Net.Http.HttpClient();
                byte[] data = client.GetByteArrayAsync(filepath).GetAwaiter().GetResult();
                string filename = Path.GetFileName(new Uri(filepath).LocalPath);
                if (string.IsNullOrEmpty(filename)) filename = "downloaded.png";
                string localPath = Path.Combine(_fileManager.RootPath, filename);
                System.IO.File.WriteAllBytes(localPath, data);
                filepath = localPath;
            }
            catch (Exception ex)
            {
                Error($"Failed to download image: {ex.Message}");
                return Value.FromString("");
            }
        }

        // Relative paths resolve against the program's folder (PRG_ROOT#)
        if (!Path.IsPathRooted(filepath))
            filepath = Path.Combine(_fileManager.RootPath, filepath);

        try
        {
            string id = Graphics.ShapeManager.LoadImageShape(filepath, Graphics.Graphics.Renderer);
            return Value.FromString(id);
        }
        catch (Exception ex)
        {
            Error($"Failed to load image: {ex.Message}");
            return Value.FromString("");
        }
    }
    
    private void ExecuteMoveshape()
    {
        _pos++;
        
        string id = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        double x = EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        double y = EvaluateExpression().AsNumber();
        
        Graphics.ShapeManager.MoveShape(id, x, y);
    }
    
    private void ExecuteRotateshape()
    {
        _pos++;
        
        string id = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        double angle = EvaluateExpression().AsNumber();
        
        Graphics.ShapeManager.RotateShape(id, angle);
    }
    
    private void ExecuteScaleshape()
    {
        _pos++;
        
        string id = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        double scale = EvaluateExpression().AsNumber();
        
        Graphics.ShapeManager.ScaleShape(id, scale);
    }
    
    private void ExecuteDrawshape()
    {
        _pos++;
        
        string id = EvaluateExpression().AsString();
        
        if (!Graphics.Graphics.IsInitialized)
        {
            Error("Graphics mode not initialized. Use SCREEN first.");
            return;
        }
        
        Graphics.ShapeManager.DrawShape(id, Graphics.Graphics.Renderer);
        Graphics.Graphics.Present();
    }
    
    private void ExecuteShowshape()
    {
        _pos++;
        string id = EvaluateExpression().AsString();
        Graphics.ShapeManager.ShowShape(id);
    }
    
    private void ExecuteHideshape()
    {
        _pos++;
        string id = EvaluateExpression().AsString();
        Graphics.ShapeManager.HideShape(id);
    }
    
    private void ExecuteRemoveshape()
    {
        _pos++;
        string id = EvaluateExpression().AsString();
        Graphics.ShapeManager.RemoveShape(id);
    }
    
    // ========================================================================
    // POINT function - Read pixel color at x, y
    // ========================================================================
    
    private Value EvaluatePoint()
    {
        _pos++; // Skip POINT token
        
        Require(TokenType.TOK_LPAREN);
        int x = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int y = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        
        if (!Graphics.Graphics.IsInitialized)
        {
            Error("Graphics mode not initialized. Use SCREEN first.");
            return Value.FromNumber(0);
        }
        
        if (_hasError) return Value.Zero;

        try
        {
            int color = Graphics.Graphics.GetPixelColor(x, y);
            return Value.FromNumber(color);
        }
        catch (Exception ex)
        {
            Error($"POINT failed: {ex.Message}");
            return Value.Zero;
        }
    }

    // ========================================================================
    // VSYNC command - Recreate renderer with/without VSync flag
    // ========================================================================
    // Interpreter.Graphics.cs - lisää ExecuteScreen metodin lähelle

    private void ExecuteVSync()
    {
        _pos++;
        var enable = EvaluateExpression().AsNumber() != 0;

        try
        {
            Graphics.Graphics.SetVSync(enable);
        }
        catch (Exception ex)
        {
            Error($"Failed to set VSync: {ex.Message}");
        }
    }

    private void ExecuteFullscreen()
    {
        _pos++;
        var enable = EvaluateExpression().AsNumber() != 0;

        try
        {
            Graphics.Graphics.SetFullscreen(enable);
        }
        catch (Exception ex)
        {
            Error($"Failed to set fullscreen: {ex.Message}");
        }
    }

    private void ExecuteLoadsheet()
    {
        _pos++; // Skip LOADSHEET token

        // First param: array variable name (must already be DIM'd)
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
            Error("LOADSHEET: expected array variable name as first parameter.");

        int arraySlot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;

        Require(TokenType.TOK_COMMA);
        int spriteW = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int spriteH = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        string filepath = EvaluateExpression().AsString();
        if (!Path.IsPathRooted(filepath))
            filepath = Path.Combine(_fileManager.RootPath, filepath);

        if (!_variables.ArrayExists(arraySlot))
            Error($"LOADSHEET: array '{_variables.ArrayName(arraySlot)}' not declared. Use DIM first.");

        if (!Graphics.Graphics.IsInitialized)
            Error("LOADSHEET: graphics mode not initialized. Use SCREEN first.");

        try
        {
            List<string> ids = Graphics.ShapeManager.LoadSheet(
                spriteW, spriteH, filepath, Graphics.Graphics.Renderer);

            for (int i = 0; i < ids.Count; i++)
                _variables.SetArrayElement(arraySlot, i.ToString(), Value.FromString(ids[i]));
        }
        catch (Exception ex)
        {
            Error(ex.Message);
        }
    }

    // ========================================================================
    // LOADFONT — load TTF font and set as current
    // LOADFONT "file.ttf", size   → load custom font
    // LOADFONT                    → reset to default Arial
    // ========================================================================

    private void ExecuteLoadFont()
    {
        _pos++;

        if (IsEndOfStatement())
        {
            try { Graphics.FontManager.ResetToDefault(); }
            catch (Exception ex) { Error($"LOADFONT: {ex.Message}"); }
            return;
        }

        string path = EvaluateExpression().AsString();
        int size = 16;
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            size = (int)EvaluateExpression().AsNumber();
        }

        if (!Path.IsPathRooted(path))
            path = Path.Combine(_fileManager.RootPath, path);

        try { Graphics.FontManager.LoadFont(path, size); }
        catch (Exception ex) { Error($"LOADFONT: {ex.Message}"); }
    }

    // ========================================================================
    // DRAWSTRING — draw text using current font
    // DRAWSTRING text, x, y, color
    // ========================================================================

    private void ExecuteDrawString()
    {
        _pos++;

        if (!Graphics.Graphics.IsInitialized)
            Error("DRAWSTRING: graphics mode not initialized. Use SCREEN first.");

        string text = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        int x = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int y = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_COMMA);
        int color = ReadColorInt();

        try
        {
            Graphics.Graphics.DrawString(text, x, y, Graphics.Graphics.ResolveColorPacked(color));
            Graphics.Graphics.Present();
        }
        catch (Exception ex) { Error($"DRAWSTRING: {ex.Message}"); }
    }

    // ========================================================================
    // SAVESCREEN — save the graphics screen as a PNG file (30.10.2026)
    // SAVESCREEN "file.png"   (relative paths resolve against the program folder)
    // ========================================================================

    private void ExecuteSaveScreen()
    {
        _pos++; // consume SAVESCREEN

        string path = EvaluateExpression().AsString();
        if (_hasError) return;

        if (!Graphics.Graphics.IsInitialized)
        {
            Error("SAVESCREEN: graphics mode not initialized. Use SCREEN first.");
            return;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            Error("SAVESCREEN: file name is empty.");
            return;
        }

        if (!Path.IsPathRooted(path))
            path = Path.Combine(_fileManager.RootPath, path);

        try { Graphics.Graphics.SaveScreen(path); }
        catch (Exception ex) { Error($"SAVESCREEN: {ex.Message}"); }
    }
}
