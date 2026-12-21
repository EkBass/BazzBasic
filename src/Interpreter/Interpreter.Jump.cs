/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Interpreter.Jump.cs
 GOTO, GOSUB, RETURN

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
    // GOTO / GOSUB / RETURN
    // ========================================================================
    
    private void ExecuteGoto()  => ExecuteJumpCore("GOTO");
    private void ExecuteBegin() => ExecuteJumpCore("BEGIN");

    // Shared GOTO/BEGIN target resolution: a [label], or a variable/constant holding
    // a label name. Only the keyword name in the error messages differs.
    private void ExecuteJumpCore(string keyword)
    {
        _pos++;
        
        if (_pos >= _tokens.Count)
        {
            Error($"Expected label after {keyword}");
            return;
        }
        
        string labelName;
        
        if (_tokens[_pos].Type == TokenType.TOK_LABEL)
        {
            labelName = _tokens[_pos].StringValue ?? "";
            _pos++;
        }

        // Allowing GOTO to accept variables that contain label names makes me uber nerd (read lazy) but thats basic 
        else if (_tokens[_pos].Type == TokenType.TOK_VARIABLE || _tokens[_pos].Type == TokenType.TOK_CONSTANT)
        {
            Token target = _tokens[_pos];
            string varName = target.StringValue ?? "";
            _pos++;
            Value val;
            bool found = target.Type == TokenType.TOK_CONSTANT
                ? _variables.TryGetConstant(target.Slot, out val)
                : _variables.TryGetVariable(target.Slot, out val);
            if (!found)
            {
                Error($"Undefined variable: {varName}");
                return;
            }
            labelName = val.AsString().Trim('[', ']').ToUpperInvariant();
        }
        else
        {
            Error($"Expected label or variable after {keyword}");
            return;
        }
        
        if (!_labels.TryGetValue(labelName, out int targetPos))
        {
            Error($"Label '{labelName}' not found");
            return;
        }
        
        if (_inFunction)
        {
            if (targetPos < _functionStartPos || targetPos > _functionEndPos)
            {
                Error($"{keyword} cannot jump outside function: {labelName}");
                return;
            }
        }
        
        _pos = targetPos;
    }

    private void ExecuteGosub()
    {
        _pos++;
        
        if (_pos >= _tokens.Count)
        {
            Error("Expected label after GOSUB");
            return;
        }
        
        string labelName;
        
        if (_tokens[_pos].Type == TokenType.TOK_LABEL)
        {
            labelName = _tokens[_pos].StringValue ?? "";
            _pos++;
        }
        else if (_tokens[_pos].Type == TokenType.TOK_VARIABLE || _tokens[_pos].Type == TokenType.TOK_CONSTANT)
        {
            Token target = _tokens[_pos];
            string varName = target.StringValue ?? "";
            _pos++;
            Value val;
            bool found = target.Type == TokenType.TOK_CONSTANT
                ? _variables.TryGetConstant(target.Slot, out val)
                : _variables.TryGetVariable(target.Slot, out val);
            if (!found)
            {
                Error($"Undefined variable: {varName}");
                return;
            }
            labelName = val.AsString().Trim('[', ']').ToUpperInvariant();
        }
        else
        {
            Error("Expected label or variable after GOSUB");
            return;
        }
        
        if (!_labels.TryGetValue(labelName, out int targetPos))
        {
            Error($"Label '{labelName}' not found");
            return;
        }
        
        if (_inFunction)
        {
            if (targetPos < _functionStartPos || targetPos > _functionEndPos)
            {
                Error($"GOSUB cannot jump outside function: {labelName}");
                return;
            }
        }
        
        _gosubStack.Push(_pos);
        _pos = targetPos;
    }

    private void ExecuteReturn()
    {
        _pos++;
        
        if (_inFunction)
        {
            if (!IsEndOfStatement())
            {
                _returnValue = EvaluateExpression();
            }
            _running = false;
            return;
        }
        
        if (_gosubStack.Count == 0)
        {
            Error("RETURN without GOSUB");
            return;
        }
        
        _pos = _gosubStack.Pop();
    }
}
