/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Interpreter.String.cs
 String stuff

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
    // String Functions in most likely outdated list order
    // ========================================================================
    // 
    // Before 1.0, adjust these alphabetically
    // TOK_ASC,
    // TOK_CHR,
    // TOK_INSTR,
    // TOK_INVERT,
    // TOK_LCASE,
    // TOK_LEFT,
    // TOK_LEN,
    // TOK_LTRIM,
    // TOK_MID,
    // TOK_REPEAT,
    // TOK_RIGHT,
    // TOK_RTRIM,
    // TOK_SRAND
    // TOK_STR,
    // TOK_TRIM,
    // TOK_UCASE,
    // TOK_VAL,

    private Value EvaluateAscFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();

        // Optional 1-based position: ASC("xyz", 2) = ASC("y").
        // Saves the ASC(MID(s$, i$, 1)) substring allocation in string loops.
        // Out of range (pos < 1 or pos > LEN) returns 0, same as ASC("").
        int idx = 0;
        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            idx = (int)EvaluateExpression().AsNumber() - 1;
        }
        Require(TokenType.TOK_RPAREN);
        return Value.FromNumber(idx >= 0 && idx < s.Length ? s[idx] : 0);
    }

    private Value EvaluateChrFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        int code = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(((char)code).ToString());
    }

    private Value EvaluateInstrFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);

        // Collect all parameters into a list first
        var parms = new List<Value>();
        while (_pos < _tokens.Count && !_hasError && _tokens[_pos].Type != TokenType.TOK_RPAREN)
        {
            if (_tokens[_pos].Type == TokenType.TOK_COMMA) { _pos++; continue; }
            parms.Add(EvaluateExpression());
        }
        Require(TokenType.TOK_RPAREN);

        if (parms.Count < 2)
        {
            Error("INSTR: expected at least 2 arguments");
            return Value.Zero;
        }

        string haystack, needle;
        int startPos = 0;
        bool ignoreCase = false;

        if (parms.Count == 2)
        {
            // INSTR(haystack, needle) — case-sensitive
            haystack = parms[0].AsString();
            needle   = parms[1].AsString();
        }
        else if (parms.Count == 3)
        {
            // Distinguish by type of 3rd param:
            //   Number → INSTR(haystack, needle, flag)   0=case-insensitive, 1=case-sensitive
            //   String → INSTR(start, haystack, needle)  1-based start
            if (parms[2].Type == BazzValueType.Number)
            {
                haystack   = parms[0].AsString();
                needle     = parms[1].AsString();
                ignoreCase = parms[2].AsNumber() == 0;
            }
            else
            {
                startPos = (int)parms[0].AsNumber() - 1; // convert to 0-based
                haystack = parms[1].AsString();
                needle   = parms[2].AsString();
            }
        }
        else // 4+ params: INSTR(start, haystack, needle, flag)
        {
            startPos   = (int)parms[0].AsNumber() - 1;
            haystack   = parms[1].AsString();
            needle     = parms[2].AsString();
            ignoreCase = parms[3].AsNumber() == 0;
        }

        if (startPos < 0 || startPos >= haystack.Length)
            return Value.Zero;

        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        int idx = haystack.IndexOf(needle, startPos, comparison);
        return Value.FromNumber(idx == -1 ? 0 : idx + 1);
    }

    private Value EvaluateInvertFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string toInvert = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);

        if (toInvert.Length < 2)
        {
            return Value.FromString(toInvert);
        }

        return Value.FromString(new string([.. toInvert.Reverse()]));
    }

    private Value EvaluateLcaseFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(s.ToLowerInvariant());
    }

    private Value EvaluateLeftFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        int n = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);

        if (n <= 0) return Value.FromString("");
        if (n >= s.Length) return Value.FromString(s);
        return Value.FromString(s[..n]);
    }

    private Value EvaluateLenFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);

        // Special case: LEN(array$()) for array length
        if (_pos < _tokens.Count &&
            (_tokens[_pos].Type == TokenType.TOK_VARIABLE || _tokens[_pos].Type == TokenType.TOK_CONSTANT))
        {
            int lengthSlot = _tokens[_pos].Type == TokenType.TOK_VARIABLE ? _tokens[_pos].Slot : 0;
            int savedPos = _pos;
            _pos++;

            // Check for empty parentheses: arr$()
            if (_pos + 1 < _tokens.Count &&
                _tokens[_pos].Type == TokenType.TOK_LPAREN &&
                _tokens[_pos + 1].Type == TokenType.TOK_RPAREN)
            {
                _pos += 2; // Skip ()
                Require(TokenType.TOK_RPAREN); // Skip outer )
                return Value.FromNumber(_variables.GetArrayLength(lengthSlot));
            }

            // Not array length, restore and evaluate normally
            _pos = savedPos;
        }

        Value v = EvaluateExpression();
        Require(TokenType.TOK_RPAREN);
        return Value.FromNumber(v.AsString().Length);
    }

    private Value EvaluateLtrimFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string toTrim = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(toTrim.TrimStart());
    }

    private Value EvaluateMidFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        int start = (int)EvaluateExpression().AsNumber() - 1; // 1-based
        long len = s.Length - start;   // long: s.Length - start overflows int when start = int.MinValue

        if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
        {
            _pos++;
            len = (long)EvaluateExpression().AsNumber();   // truncated toward zero, saturating cast
        }
        Require(TokenType.TOK_RPAREN);
        if (_hasError) return Value.Empty;

        if (start < 0 || start >= s.Length) return Value.FromString("");
        // D88: negative len made Substring throw past the interpreter (no line number);
        // huge len made start + len overflow int, skipping the clamp -> same crash
        if (len < 0)
        {
            Error($"MID: length must be 0 or more, got {len}");
            return Value.Empty;
        }
        if (len > s.Length - start) len = s.Length - start;   // long arithmetic: huge len clamps to the tail
        return Value.FromString(s.Substring(start, (int)len));
    }

    private Value EvaluateRepeatFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string toRepeat = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        int timesTo = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        if (_hasError) return Value.Empty;

        if (timesTo <= 0 || toRepeat.Length == 0) return Value.FromString("");   // unchanged: negative/0 -> ""

        // D88: the += loop was O(timesTo^2) and OOM-escaped without a line number for huge counts
        long total = (long)toRepeat.Length * timesTo;
        if (total > int.MaxValue)
        {
            Error($"REPEAT: result too large ({total} characters)");
            return Value.Empty;
        }
        try
        {
            var sb = new System.Text.StringBuilder((int)total);
            for (int i = 0; i < timesTo; i++)
            {
                sb.Append(toRepeat);
            }
            return Value.FromString(sb.ToString());
        }
        catch (OutOfMemoryException)
        {
            Error($"REPEAT: result too large ({total} characters)");
            return Value.Empty;
        }
    }

    private Value EvaluateReplaceFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string source = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        string oldValue = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        string newValue = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        
        return Value.FromString(source.Replace(oldValue, newValue));
    }

    private Value EvaluateRightFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        int n = (int)EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);

        if (n <= 0) return Value.FromString("");
        if (n >= s.Length) return Value.FromString(s);
        return Value.FromString(s[^n..]);
    }

    private Value EvaluateRtrimFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string toTrim = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(toTrim.TrimEnd());
    }

    // SRAND returns a random string of length r
    private Value EvaluateSrandFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        int length = (int)EvaluateExpression().AsNumber();   // truncated toward zero
        Require(TokenType.TOK_RPAREN);
        if (_hasError) return Value.Empty;

        // new char[negative] threw an OverflowException past the interpreter
        // ("Error: Arithmetic operation resulted in an overflow." without a line number)
        if (length < 0)
        {
            Error($"SRAND: length must be 0 or more, got {length}");
            return Value.Empty;
        }

        // adjusted as raw string generation
        const string chars = """ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%&/{([)]=}?+-_""";
        var random = new Random();
        try
        {
            var result = new char[length];
            for (int i = 0; i < length; i++)
            {
                result[i] = chars[random.Next(chars.Length)];
            }
            return Value.FromString(new string(result));
        }
        catch (OutOfMemoryException)
        {
            Error($"SRAND: length {length} is too large");
            return Value.Empty;
        }
    }

    private Value EvaluateSplitFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        
        // Get the array variable name
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("SPLIT requires array variable as first parameter");
            return Value.Zero;
        }
        
        int arraySlot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;
        // Allow arr$() as well as arr$
        if (_pos + 1 < _tokens.Count
            && _tokens[_pos].Type == TokenType.TOK_LPAREN
            && _tokens[_pos + 1].Type == TokenType.TOK_RPAREN)
            _pos += 2;
        Require(TokenType.TOK_COMMA);
        
        // Get string to split
        string text = EvaluateExpression().AsString();
        Require(TokenType.TOK_COMMA);
        
        // Get delimiter
        string delimiter = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        
        // Ensure array exists, and empty it so a shorter split leaves no old elements behind
        _variables.DeclareArray(arraySlot);
        _variables.GetAllArrayElements(arraySlot)?.Clear();
        
        // Split and populate array
        string[] parts = text.Split(delimiter);
        for (int i = 0; i < parts.Length; i++)
        {
            _variables.SetArrayElement(arraySlot, i.ToString(), Value.FromString(parts[i]));
        }
        
        // Return number of parts
        return Value.FromNumber(parts.Length);
    }
    private Value EvaluateStrFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        double n = EvaluateExpression().AsNumber();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(n.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private Value EvaluateTrimFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string toTrim = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(toTrim.Trim());
    }

    private Value EvaluateUcaseFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);
        return Value.FromString(s.ToUpperInvariant());
    }

    private Value EvaluateValFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string s = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);

        if (double.TryParse(s, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out double result))
            return Value.FromNumber(result);
        return Value.Zero;
    }

    // SAME(a$, b$) - exact comparison (D78): 1 if both values are identical
    // character for character (ordinal, case-sensitive), else 0.
    // The = operator stays case-insensitive (D76). Numbers are compared in
    // their AsString() form: SAME(1, "1") = 1, SAME("1.0", 1) = 0.
    private Value EvaluateSameFunc()
    {
        _pos++;                                   // consume SAME
        Require(TokenType.TOK_LPAREN, "Expected '(' after SAME");

        var args = new List<Value>();
        if (!_hasError && _pos < _tokens.Count && _tokens[_pos].Type != TokenType.TOK_RPAREN)
        {
            args.Add(EvaluateExpression());
            while (!_hasError && Expect(TokenType.TOK_COMMA))
                args.Add(EvaluateExpression());
        }
        Require(TokenType.TOK_RPAREN);
        if (_hasError) return Value.Zero;

        if (args.Count != 2)
        {
            Error("SAME: expected 2 arguments");
            return Value.Zero;
        }

        bool same = string.Equals(args[0].AsString(), args[1].AsString(), StringComparison.Ordinal);
        return Value.FromNumber(same ? 1 : 0);
    }

    // ========================================================================
    // FSTRING - String interpolation with {{-name-}} placeholders
    // Substitutes $-variables, #-constants, and array elements like
    // {{-arr$(1)-}} or {{-arr$(i$, KEY#)-}}. Whitespace inside placeholder
    // is trimmed. Unknown name halts execution with an error.
    // No expressions, no escape syntax - keep it simple.
    // ========================================================================
    private Value EvaluateFstringFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        string template = EvaluateExpression().AsString();
        Require(TokenType.TOK_RPAREN);

        if (string.IsNullOrEmpty(template))
            return Value.FromString(string.Empty);

        const string OPEN = "{{-";
        const string CLOSE = "-}}";

        var sb = new System.Text.StringBuilder(template.Length);
        int i = 0;
        while (i < template.Length)
        {
            // Look for opening "{{-"
            if (i + 2 < template.Length
                && template[i]     == '{'
                && template[i + 1] == '{'
                && template[i + 2] == '-')
            {
                int nameStart = i + OPEN.Length;
                int end = template.IndexOf(CLOSE, nameStart, StringComparison.Ordinal);
                if (end < 0)
                {
                    Error("FSTRING: missing closing '-}}' in template.");
                    return Value.FromString(template);
                }

                string content = template.Substring(nameStart, end - nameStart).Trim();
                if (content.Length == 0)
                {
                    Error("FSTRING: empty placeholder '{{--}}'.");
                    return Value.FromString(template);
                }

                if (!ResolveFstringPlaceholder(content, sb))
                    return Value.FromString(template);

                i = end + CLOSE.Length;
            }
            else
            {
                sb.Append(template[i]);
                i++;
            }
        }
        return Value.FromString(sb.ToString());
    }

    private bool TryGetFstringValue(string name, out Value value)
    {
        // Placeholder names come from the string at runtime, not from the lexer,
        // so they are not upper-cased yet. Variable tables use Ordinal comparison.
        name = name.ToUpperInvariant();
        return name.EndsWith('#')
            ? _variables.TryGetConstant(name, out value)
            : _variables.TryGetVariable(name, out value);
    }

    // Resolve a single placeholder content (already trimmed, non-empty)
    // and append the resulting text to sb. Returns false if an error was
    // emitted (caller should bail out).
    private bool ResolveFstringPlaceholder(string content, System.Text.StringBuilder sb)
    {
        int paren = content.IndexOf('(');

        // ---- Plain variable / constant: no '(' present ----
        if (paren < 0)
        {
            if (TryGetFstringValue(content, out Value v))
            {
                sb.Append(v.AsString());
                return true;
            }
            Error($"FSTRING: undefined variable '{content}'.");
            return false;
        }

        // ---- Array access: name(idx [, idx]...) ----
        if (paren == 0 || content[content.Length - 1] != ')')
        {
            Error($"FSTRING: malformed array access '{content}'.");
            return false;
        }

        // Array name from the string at runtime: upper-case it like the lexer would.
        // The key itself is NOT upper-cased - array keys are case-sensitive.
        string arrayName = content.Substring(0, paren).Trim().ToUpperInvariant();
        if (arrayName.Length == 0)
        {
            Error($"FSTRING: missing array name in '{content}'.");
            return false;
        }

        string inner = content.Substring(paren + 1, content.Length - paren - 2);
        if (inner.Trim().Length == 0)
        {
            Error($"FSTRING: missing array index in '{content}'.");
            return false;
        }

        var resolved = new List<string>();
        foreach (var raw in inner.Split(','))
        {
            string idx = raw.Trim();
            if (idx.Length == 0)
            {
                Error($"FSTRING: empty array index in '{content}'.");
                return false;
            }

            char lastCh = idx[idx.Length - 1];

            // $-variable or #-constant: suffix tells us this is a lookup
            if (lastCh == '$' || lastCh == '#')
            {
                if (TryGetFstringValue(idx, out Value indexVal))
                {
                    resolved.Add(ArrayIndexKey(indexVal));
                }
                else
                {
                    Error($"FSTRING: undefined variable '{idx}' in array index of '{content}'.");
                    return false;
                }
            }
            // Numeric literal: normalize through double round-trip so
            // "01" and "1.0" both match the key "1" stored at LET-time.
            else if (double.TryParse(idx, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double num))
            {
                resolved.Add(num == 0 ? "0" : num.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            // Bare identifier without suffix -> treat as a string-literal key.
            // Lets the user write {{-player$(name)-}} for player$("name") = ...
            else
            {
                resolved.Add(idx);
            }
        }

        string key = string.Join(",", resolved);
        try
        {
            int slot = _variables.FindArraySlot(arrayName);
            if (slot == 0)
            {
                Error($"FSTRING: Array not declared, use DIM first: {arrayName}");
                return false;
            }
            Value v = _variables.GetArrayElement(slot, key);
            sb.Append(v.AsString());
            return true;
        }
        catch (InvalidOperationException ex)
        {
            Error($"FSTRING: {ex.Message}");
            return false;
        }
    }
}
