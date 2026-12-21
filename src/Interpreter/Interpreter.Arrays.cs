/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Interpreter.Arrays.cs
 Array Operations

 Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/



using BazzBasic.Lexer;
using BazzBasic.Parser;
using System.Linq;

namespace BazzBasic.Interpreter;

public partial class Interpreter
{
    // ========================================================================
    // Array Operations
    // ========================================================================

    // Create new array variables: DIM name$ [(size)] [= value] {, name$ ...}
    // The statement ends at end of line, ':' or ELSE (one-line IF), like PRINT.
    // The size in parentheses is accepted and ignored (arrays grow as needed);
    // nothing inside it is declared or evaluated: DIM b$(n$) declares only B$.
    private void ExecuteDim()
    {
        _pos++;

        while (!_hasError)
        {
            if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
            {
                string found = _pos < _tokens.Count ? DescribeToken(_tokens[_pos]) : "end of file";
                Error($"DIM: expected an array name ending in $, got {found}");
                return;
            }

            int slot = ArrayArgumentSlot(_tokens[_pos]);
            _variables.DimArray(slot);
            _pos++;

            if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_LPAREN)
            {
                // Optional size: DIM a$(10), DIM m$(10, 10), DIM b$(n$ + 1)
                SkipDimSize();
                if (_hasError) return;
            }
            else if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_EQUALS)
            {
                // Optional value: DIM arr$ = expression
                _pos++; // skip '='
                Value val = EvaluateExpression();
                if (_hasError) return;

                // key=value lines fill named keys, anything else goes to key "0"
                if (!TryPopulateArrayFromKeyValue(slot, val.AsString()))
                    _variables.SetArrayElement(slot, "0", val);
            }

            if (IsEndOfStatement() || _tokens[_pos].Type == TokenType.TOK_ELSE)
                return;

            if (_tokens[_pos].Type != TokenType.TOK_COMMA)
            {
                Error($"DIM: expected ',' or end of statement after {_variables.ArrayName(slot)}, got {DescribeToken(_tokens[_pos])}");
                return;
            }
            _pos++; // skip ','
        }
    }

    // Skip a balanced "( ... )" after a DIM name without evaluating it.
    // A missing ')' is reported on the line of the '('.
    private void SkipDimSize()
    {
        int open = _pos;
        int depth = 0;
        while (_pos < _tokens.Count)
        {
            TokenType t = _tokens[_pos].Type;
            if (t == TokenType.TOK_NEWLINE || t == TokenType.TOK_EOF || t == TokenType.TOK_COLON)
                break;
            _pos++;
            if (t == TokenType.TOK_LPAREN)
                depth++;
            else if (t == TokenType.TOK_RPAREN && --depth == 0)
                return;
        }
        _pos = open;
        Error("DIM: missing ')' after the array size");
    }

    // Parse "key=value\nkey=value\n..." string into array elements.
    // Returns true if content looked like key=value format.
    private bool TryPopulateArrayFromKeyValue(int slot, string content)
    {
        var rawLines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (rawLines.Length == 0) return false;

        // Blank lines already dropped above. Also skip full-line comments ('#').
        // Inline comments (KEY=value # note) are NOT handled yet.
        var lines = rawLines
            .Where(l => !l.TrimEnd('\r').TrimStart().StartsWith('#'))
            .ToArray();
        if (lines.Length == 0) return false;

        // All remaining lines must contain exactly one '=' to qualify
        foreach (var line in lines)
        {
            int eq = line.IndexOf('=');
            if (eq <= 0) return false;
        }

        foreach (var line in lines)
        {
            string trimmed = line.TrimEnd('\r');
            int eq = trimmed.IndexOf('=');
            string key = trimmed[..eq];
            string value = trimmed[(eq + 1)..];

            // Store as number if possible, otherwise as string
            if (double.TryParse(value, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double num))
                _variables.SetArrayElement(slot, key, Value.FromNumber(num));
            else
                _variables.SetArrayElement(slot, key, Value.FromString(value));
        }
        return true;
    }

    // Delete a specific key from an array
    private void ExecuteDelKey()
    {
        _pos++;
        
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("Expected array name after DELKEY");
            return;
        }
        
        int slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;
        
        if (!Expect(TokenType.TOK_LPAREN))
        {
            Error("Expected ( after array name");
            return;
        }
        
        string key = ReadArrayKey(out bool hasIndex);
        if (_hasError) return;                          // never delete on a half-parsed statement

        if (!hasIndex)                         // DELKEY arr$() must not silently delete key ""
        {
            Error("DELKEY needs a key, e.g. DELKEY arr$(key)");
            return;
        }

        try
        {
            _variables.DeleteKey(slot, key);         // missing key: no-op; unknown array: throws
        }
        catch (InvalidOperationException ex)
        {
            Error(ex.Message);
        }
    }

    // Delete an entire array variable
    private void ExecuteDelArray()
    {
        _pos++;
        
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("Expected array name after DELARRAY");
            return;
        }
        
        int slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;
        
        if (!_variables.ArrayExists(slot))
        {
            Error($"Array not found: {_variables.ArrayName(slot)}");
            return;
        }
        
        _variables.DeleteArray(slot);
    }

    // Merge two arrays into a destination array.
    // Keys from src2 overwrite matching keys from src1.
    // JOIN dest$, src1$, src2$
    private void ExecuteJoin()
    {
        _pos++;

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("JOIN: expected destination array name");
            return;
        }
        int destSlot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_COMMA)
        {
            Error("JOIN: expected comma after destination array");
            return;
        }
        _pos++;

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("JOIN: expected first source array name");
            return;
        }
        int src1Slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_COMMA)
        {
            Error("JOIN: expected comma after first source array");
            return;
        }
        _pos++;

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("JOIN: expected second source array name");
            return;
        }
        int src2Slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;

        var src1 = _variables.GetAllArrayElements(src1Slot);
        var src2 = _variables.GetAllArrayElements(src2Slot);

        if (src1 == null) { Error($"JOIN: array not found: {_variables.ArrayName(src1Slot)}"); return; }
        if (src2 == null) { Error($"JOIN: array not found: {_variables.ArrayName(src2Slot)}"); return; }

        if (!_variables.ArrayExists(destSlot))
            _variables.DeclareArray(destSlot);

        foreach (var kvp in src1)
            _variables.SetArrayElement(destSlot, kvp.Key, kvp.Value);

        foreach (var kvp in src2)
            _variables.SetArrayElement(destSlot, kvp.Key, kvp.Value);
    }

    // Cache only small exact nonnegative integers. Numeric -0 maps to "0",
    // while string keys such as "-0", "01" and the empty string stay verbatim.
    private string?[]? _integerKeys;
    private const int IntegerKeyLimit = 4096;

    private string ArrayIndexKey(Value index)
    {
        if (index.Type == BazzValueType.String)
            return index.AsString();

        double number = index.NumValue;
        if (number >= 0 && number < IntegerKeyLimit && number == (int)number)
        {
            _integerKeys ??= new string?[IntegerKeyLimit];
            int i = (int)number;
            return _integerKeys[i] ??= i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        return index.AsString();
    }

    // A single literal or name before a delimiter cannot have a trailing operator.
    // Keep the normal expression parser for calls, nested arrays and arithmetic.
    private Value ReadIndexValue()
    {
        if (_pos + 1 < _tokens.Count &&
            _tokens[_pos + 1].Type is TokenType.TOK_COMMA or TokenType.TOK_RPAREN &&
            _tokens[_pos].Type is TokenType.TOK_NUMBER or TokenType.TOK_STRING
                or TokenType.TOK_VARIABLE or TokenType.TOK_CONSTANT)
            return EvaluatePrimary();

        return EvaluateExpression();
    }

    // Consume through the closing parenthesis. Evaluate each expression once,
    // left to right. Keep arr$() distinct from arr$("") and skip stray commas.
    private string ReadArrayKey(out bool hasIndex)
    {
        string? first = null, second = null;
        List<string>? parts = null;
        while (_pos < _tokens.Count && !_hasError && _tokens[_pos].Type != TokenType.TOK_RPAREN)
        {
            if (_tokens[_pos].Type == TokenType.TOK_COMMA)
            {
                _pos++;
                continue;
            }

            string part = ArrayIndexKey(ReadIndexValue());
            if (first == null)
                first = part;
            else if (second == null)
                second = part;
            else
            {
                parts ??= [first, second];
                parts.Add(part);
            }
        }
        Require(TokenType.TOK_RPAREN);
        hasIndex = first != null;
        if (parts != null)
            return string.Join(",", parts);
        return second == null ? first ?? "" : string.Concat(first, ",", second);
    }

    // Check if a specific key exists in an array
    // HASKEY(arr$(key)) or HASKEY(arr$(i, j, ...)) - several indexes are joined
    // with "," exactly like element read/write, so HASKEY(m$(0, "name")) tests m$("0,name").
    private Value EvaluateHaskeyFunc()
    {
        _pos++;
        Require(TokenType.TOK_LPAREN);
        
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("HASKEY expects an array element, e.g. HASKEY(arr$(key))");
            return Value.Zero;
        }
        
        int slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;
        
        Require(TokenType.TOK_LPAREN);
        if (_hasError) return Value.Zero;
        string key = ReadArrayKey(out bool hasIndex);
        Require(TokenType.TOK_RPAREN);                  // outer ')'
        if (_hasError) return Value.Zero;

        if (!hasIndex)                         // HASKEY(arr$()) must stay an error, not a silent 0
        {
            Error("HASKEY needs a key, e.g. HASKEY(arr$(key))");
            return Value.Zero;
        }

        return Value.FromNumber(_variables.HasKey(slot, key) ? 1 : 0);
    }

    // Return number of unique first-dimension rows in a 2D array
    // Syntax: ROWCOUNT(arr$())
    private Value EvaluateRowCount()
    {
        _pos++; // consume TOK_ROWCOUNT
        Require(TokenType.TOK_LPAREN);

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("ROWCOUNT: expected array name");
            return Value.Zero;
        }
        int slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;

        Require(TokenType.TOK_LPAREN);  // inner (
        Require(TokenType.TOK_RPAREN);  // inner )
        Require(TokenType.TOK_RPAREN);  // outer )

        return Value.FromNumber(_variables.GetArrayRowCount(slot));
    }

    // Return the key at a given 0-based index in insertion order.
    // Pairs with LEN(arr$()) to loop over associative arrays with FOR/NEXT or WHILE/WEND.
    // Syntax: ARRKEY(arr$(), i)
    private Value EvaluateArrKeyFunc()
    {
        _pos++; // consume TOK_ARRKEY
        Require(TokenType.TOK_LPAREN);

        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("ARRKEY: expected array name");
            return Value.Empty;
        }
        int slot = ArrayArgumentSlot(_tokens[_pos]);
        _pos++;

        Require(TokenType.TOK_LPAREN);  // inner (
        Require(TokenType.TOK_RPAREN);  // inner )  -- empty parens: whole array, not one element

        Require(TokenType.TOK_COMMA);
        int index = (int)EvaluateExpression().AsNumber();

        Require(TokenType.TOK_RPAREN);  // outer )

        string? key = _variables.GetArrayKeyAt(slot, index);
        if (key == null)
        {
            Error($"ARRKEY: index {index} out of range for array {_variables.ArrayName(slot)}");
            return Value.Empty;
        }
        return Value.FromString(key);
    }
}
