/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Interpreter.Functions.cs
 User Functions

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
    // User-Defined Functions (DEF FN / END DEF)
    // ========================================================================
    
    private void ExecuteDefFn()
    {
        _pos++;
        
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_FN)
        {
            Error("Expected FN after DEF");
            return;
        }
        _pos++;
        
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("Expected function name after DEF FN");
            return;
        }
        
        string funcName = _tokens[_pos].StringValue ?? "";
        _pos++;
        
        // Parameters: $ names separated by commas. DEF FN F$ and DEF FN F$() take none.
        // Anything else (a # constant, a number, a missing comma) is an error - it used
        // to be skipped silently, so DEF FN P$(a$, b#) became a 1-parameter function.
        var parameters = new List<int>();
        if (Expect(TokenType.TOK_LPAREN) && !Expect(TokenType.TOK_RPAREN))
        {
            while (true)
            {
                if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
                {
                    string found = _pos < _tokens.Count ? DescribeToken(_tokens[_pos]) : "end of file";
                    string hint = _pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_CONSTANT
                        ? " - # names are constants and cannot be parameters"
                        : "";
                    Error($"DEF FN {funcName}: expected a parameter name ending in $, got {found}{hint}");
                    return;
                }
                string paramName = _tokens[_pos].StringValue ?? "";
                parameters.Add(_tokens[_pos].Slot);
                _pos++;

                if (Expect(TokenType.TOK_COMMA))
                    continue;
                if (Expect(TokenType.TOK_RPAREN))
                    break;

                string next = _pos < _tokens.Count ? DescribeToken(_tokens[_pos]) : "end of file";
                Error($"DEF FN {funcName}: expected ',' or ')' after {paramName}, got {next}");
                return;
            }
        }
        
        int startPos = _pos;
        int endPos = FindEndDef(startPos);
        
        if (endPos < 0)
        {
            Error($"END DEF missing for function: {funcName}");
            return;
        }
        
        _functions[funcName] = new UserFunction
        {
            Name = funcName,
            Parameters = [.. parameters],
            StartPosition = startPos,
            EndPosition = endPos
        };
        
        _pos = endPos;
        SkipToNextLine();
    }

    private int FindEndDef(int startPos)
    {
        int depth = 1;
        int pos = startPos;
        
        while (pos < _tokens.Count && depth > 0)
        {
            if (_tokens[pos].Type == TokenType.TOK_DEF)
            {
                depth++;
            }
            else if (_tokens[pos].Type == TokenType.TOK_END)
            {
                if (pos + 1 < _tokens.Count && _tokens[pos + 1].Type == TokenType.TOK_DEF)
                {
                    depth--;
                    if (depth == 0)
                        return pos;
                }
            }
            pos++;
        }
        
        return -1;
    }

    private Value EvaluateUserFunction()
    {
        _pos++;
        
        if (_pos >= _tokens.Count || _tokens[_pos].Type != TokenType.TOK_VARIABLE)
        {
            Error("Expected function name after FN");
            return Value.Zero;
        }
        
        string funcName = _tokens[_pos].StringValue ?? "";
        _pos++;
        
        var args = new List<Value>();
        if (Expect(TokenType.TOK_LPAREN))
        {
            while (_pos < _tokens.Count && !_hasError && _tokens[_pos].Type != TokenType.TOK_RPAREN)
            {
                if (_tokens[_pos].Type == TokenType.TOK_COMMA)
                {
                    _pos++;
                    continue;
                }
                args.Add(EvaluateExpression());
                
                if (_pos < _tokens.Count && _tokens[_pos].Type == TokenType.TOK_COMMA)
                    _pos++;
            }
            Require(TokenType.TOK_RPAREN);
        }
        
        return CallUserFunction(funcName, args);
    }

    private Value CallUserFunction(string funcName, List<Value> args)
    {
        if (!_functions.TryGetValue(funcName, out UserFunction func))
        {
            Error($"Function not found: {funcName}");
            return Value.Zero;
        }

        // Missing arguments used to become 0 and extra ones were ignored silently.
        if (args.Count != func.Parameters.Length)
        {
            int expected = func.Parameters.Length;
            Error($"FN {funcName}: expected {expected} argument{(expected == 1 ? "" : "s")}, got {args.Count}");
            return Value.Zero;
        }

        // Each BASIC call nests several C# frames. Stop with a BASIC error while there
        // is still stack left, instead of letting .NET kill the process with an
        // uncatchable StackOverflowException.
        if (!System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            Error($"Recursion too deep in FN {funcName} - out of stack space");
            return Value.Zero;
        }
        
        int savedPos = _pos;
        bool savedRunning = _running;
        bool savedInFunction = _inFunction;
        int savedFunctionStartPos = _functionStartPos;
        int savedFunctionEndPos = _functionEndPos;
        Value savedReturnValue = _returnValue;
        int savedForStackCount = _forStack.Count;
        int savedWhileStackCount = _whileStack.Count;
        int savedIfStackCount = _ifStack.Count;
        
        _variables.PushScope();
        
        for (int i = 0; i < func.Parameters.Length; i++)
        {
            Value argVal = i < args.Count ? args[i] : Value.Zero;
            _variables.SetVariable(func.Parameters[i], argVal);
        }
        
        _pos = func.StartPosition;
        _running = true;
        _inFunction = true;
        _functionStartPos = func.StartPosition;
        _functionEndPos = func.EndPosition;
        _returnValue = Value.Zero;
        
        while (_running && !_hasError && _pos < func.EndPosition)
        {
            ExecuteStatement();
        }
        
        Value result = _returnValue;
        
        // Clean up any stacks left dirty by early RETURN inside loops/ifs
        while (_forStack.Count > savedForStackCount) _forStack.Pop();
        while (_whileStack.Count > savedWhileStackCount) _whileStack.Pop();
        while (_ifStack.Count > savedIfStackCount) _ifStack.Pop();

        _variables.PopScope();
        _pos = savedPos;
        _running = !_hasError && savedRunning;
        _inFunction = savedInFunction;
        _functionStartPos = savedFunctionStartPos;
        _functionEndPos = savedFunctionEndPos;
        _returnValue = savedReturnValue;
        
        return result;
    }
}
