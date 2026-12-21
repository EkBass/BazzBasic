/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Interpreter\Variables.cs
 Handles variables ($), constants (#), and arrays
 With fonts, I did need some guiding from Claude AI on this one :)
 
Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/

using BazzBasic.Parser;
using System.Diagnostics.CodeAnalysis;

namespace BazzBasic.Interpreter;

public class Variables
{
    // Regular variables (name ends with $)
    private readonly Dictionary<string, int> _variableSlots = new(StringComparer.Ordinal);
    private Value?[] _globals = [];
    private (int Depth, Value Value)[] _locals = [];
    private readonly Stack<(int Slot, int Depth, Value Value)> _savedLocals = new();

    // Constants (name ends with #) - immutable after first assignment
    private readonly Dictionary<string, int> _constantSlots = new(StringComparer.Ordinal);
    private Value?[] _constants = new Value?[256];

    // Arrays - stored as OrderedDictionary<string, Value> per array.
    // OrderedDictionary (System.Collections.Generic, .NET 9+) guarantees insertion order
    // and gives O(1) indexed access via GetAt() - a plain Dictionary only preserves
    // insertion order as an implementation detail, not a documented guarantee, which
    // matters once arrays are enumerated by index (see ARRKEY).
    // A scalar and an array can share a slot without sharing their values.
    private OrderedDictionary<string, Value>?[] _arrays = [];
    private (int Depth, OrderedDictionary<string, Value>? Cells)[] _localArrays = [];
    private readonly Stack<(int Slot, int Depth, OrderedDictionary<string, Value>? Cells)> _savedArrays = new();
    private readonly Stack<(int Scalars, int Arrays)> _localScopes = new();
    private readonly List<string> _slotNames = [""];

    // ========================================================================
    // Variables
    // ========================================================================
    
    public int BindVariable(string name)
    {
        if (!_variableSlots.TryGetValue(name, out int slot))
        {
            slot = _variableSlots.Count + 1;
            _variableSlots.Add(name, slot);
            _slotNames.Add(name);
        }
        return slot;
    }

    public void AllocateVariables()
    {
        _globals = new Value?[_variableSlots.Count + 1];
        _locals = new (int, Value)[_globals.Length];
        _arrays = new OrderedDictionary<string, Value>?[_globals.Length];
        _localArrays = new (int, OrderedDictionary<string, Value>?)[_globals.Length];
    }

    public void SetVariable(int slot, Value value)
    {
        int depth = _localScopes.Count;
        if (depth == 0)
        {
            _globals[slot] = value;
            return;
        }

        // Save the caller's entry only on the first write at this depth.
        ref var entry = ref _locals[slot];
        if (entry.Depth != depth)
            _savedLocals.Push((slot, entry.Depth, entry.Value));
        entry = (depth, value);
    }

    public bool TryGetVariable(int slot, out Value value)
    {
        int depth = _localScopes.Count;
        if (depth == 0)
        {
            ref readonly var global = ref _globals[slot];
            value = global.GetValueOrDefault();
            return global.HasValue;
        }
        ref readonly var entry = ref _locals[slot];
        value = entry.Value;
        return entry.Depth == depth;
    }

    // Only dynamic FSTRING placeholders fall back to globals inside a function.
    public bool TryGetVariable(string name, out Value value)
    {
        if (_variableSlots.TryGetValue(name, out int slot))
        {
            if (TryGetVariable(slot, out value))
                return true;
            if (_globals[slot] is Value global)
            {
                value = global;
                return true;
            }
        }
        value = Value.Zero;
        return false;
    }

    public bool VariableExists(int slot) => _localScopes.Count == 0
        ? _globals[slot].HasValue : _locals[slot].Depth == _localScopes.Count;

    // ========================================================================
    // Constants
    // ========================================================================
    
    // Reserving a slot does not execute LET. Null means the declaration has not run.
    public int BindConstant(string name)
    {
        if (_constantSlots.TryGetValue(name, out int slot))
            return slot;

        slot = _constantSlots.Count + 1;
        if (slot >= _constants.Length)
            Array.Resize(ref _constants, _constants.Length * 2);
        _constantSlots.Add(name, slot);
        return slot;
    }

    public bool SetConstant(string name, Value value) => SetConstant(BindConstant(name), value);

    public bool SetConstant(int slot, Value value)
    {
        if (slot == 0 || _constants[slot].HasValue)
            return false;
        _constants[slot] = value;
        return true;
    }

    // FSTRING placeholders are parsed at runtime and have no source token.
    public bool TryGetConstant(string name, out Value value) =>
        TryGetConstant(_constantSlots.GetValueOrDefault(name), out value);

    public bool TryGetConstant(int slot, out Value value)
    {
        ref readonly var entry = ref _constants[slot];
        value = entry.GetValueOrDefault();
        return entry.HasValue;
    }

    public bool IsConstant(int slot) => _constants[slot].HasValue;

    // ========================================================================
    // Arrays
    // ========================================================================
    
    // Dynamic placeholders do not have a bound variable token.
    public string ArrayName(int slot) => _slotNames[slot];
    public int FindArraySlot(string name) => _variableSlots.GetValueOrDefault(name);

    // Data import also accepts names supplied as string literals.
    public int BindArrayName(string name)
    {
        int slot = BindVariable(name);
        if (slot >= _arrays.Length)
        {
            int size = _arrays.Length * 2;
            Array.Resize(ref _arrays, size);
            Array.Resize(ref _localArrays, size);
            Array.Resize(ref _globals, size);
            Array.Resize(ref _locals, size);
        }
        return slot;
    }

    private bool TryResolveArray(int slot, [NotNullWhen(true)] out OrderedDictionary<string, Value>? array)
    {
        int depth = _localScopes.Count;
        if (depth == 0)
            array = _arrays[slot];
        else
        {
            ref readonly var local = ref _localArrays[slot];
            array = local.Depth == depth ? local.Cells : null;
        }
        return array != null;
    }

    private string ArrayNotDeclaredMessage(int slot)
    {
        string arrayName = _slotNames[slot];
        if (IsInLocalScope && _arrays[slot] != null)
            return $"Global array {arrayName} is not visible inside DEF FN - pass it as a parameter with ASJSON() and rebuild it with ASARRAY()";
        return $"Array not declared, use DIM first: {arrayName}";
    }

    public void DeclareArray(int slot)
    {
        if (!ArrayExists(slot))
            DimArray(slot);
    }

    public void DimArray(int slot)
    {
        int depth = _localScopes.Count;
        if (depth == 0)
        {
            _arrays[slot] ??= new(StringComparer.Ordinal);
            return;
        }

        // Local DIM starts fresh. Save the caller only once, even after DELARRAY.
        ref var entry = ref _localArrays[slot];
        if (entry.Depth != depth)
            _savedArrays.Push((slot, entry.Depth, entry.Cells));
        entry = (depth, new OrderedDictionary<string, Value>(StringComparer.Ordinal));
    }

    public bool ArrayExists(int slot) => TryResolveArray(slot, out _);

    public void SetArrayElement(int slot, string index, Value value)
    {
        // Check if array is declared - do NOT auto-declare
        if (!TryResolveArray(slot, out var array))
        {
            throw new InvalidOperationException(ArrayNotDeclaredMessage(slot));
        }

        array[index] = value;
    }

    public Value GetArrayElement(int slot, string index)
    {
        if (!TryResolveArray(slot, out var array))
        {
            throw new InvalidOperationException(ArrayNotDeclaredMessage(slot));
        }
        
        if (array.TryGetValue(index, out Value value))
            return value;
        
        throw new InvalidOperationException($"Array element {_slotNames[slot]}({index}) not initialized");
    }

    public bool HasKey(int slot, string index)
    {
        if (!TryResolveArray(slot, out var array))
            return false;
        
        return array.ContainsKey(index);
    }

    public bool DeleteKey(int slot, string index)
    {
        // Unknown array = error, like element read/write (T22). A missing key is not: false.
        if (!TryResolveArray(slot, out var array))
            throw new InvalidOperationException(ArrayNotDeclaredMessage(slot));
        
        return array.Remove(index);
    }

    public bool DeleteArray(int slot)
    {
        if (!ArrayExists(slot))
            return false;
        if (IsInLocalScope)
            _localArrays[slot].Cells = null;
        else
            _arrays[slot] = null;
        return true;
    }

    public int GetArrayLength(int slot)
    {
        if (!TryResolveArray(slot, out var array))
            return 0;
        
        return array.Count;
    }

    public OrderedDictionary<string, Value>? GetAllArrayElements(int slot)
    {
        return TryResolveArray(slot, out var array) ? array : null;
    }

    // Count unique first-dimension values (for ROWCOUNT)
    // e.g. keys "0,name", "0,gravity", "1,name" → 2 unique rows
    public int GetArrayRowCount(int slot)
    {
        var elements = GetAllArrayElements(slot);
        if (elements == null) return 0;

        var uniqueFirst = new HashSet<string>();
        foreach (var k in elements.Keys)
        {
            int comma = k.IndexOf(',');
            uniqueFirst.Add(comma >= 0 ? k[..comma] : k);
        }
        return uniqueFirst.Count;
    }

    // Return the key at a given 0-based index, in insertion order.
    // Used by ARRKEY() to loop over associative arrays with FOR/NEXT or WHILE/WEND.
    // Returns null if the array doesn't exist or the index is out of range.
    public string? GetArrayKeyAt(int slot, int index)
    {
        if (!TryResolveArray(slot, out var array))
            return null;

        if (index < 0 || index >= array.Count)
            return null;

        return array.GetAt(index).Key;
    }

    // ========================================================================
    // Scope management (for user functions)
    // ========================================================================
    
    public void PushScope()
    {
        _localScopes.Push((_savedLocals.Count, _savedArrays.Count));
    }

    public void PopScope()
    {
        if (_localScopes.TryPop(out var start))
        {
            while (_savedLocals.Count > start.Scalars)
            {
                var saved = _savedLocals.Pop();
                _locals[saved.Slot] = (saved.Depth, saved.Value);
            }
            while (_savedArrays.Count > start.Arrays)
            {
                var saved = _savedArrays.Pop();
                _localArrays[saved.Slot] = (saved.Depth, saved.Cells);
            }
        }
    }

    public bool IsInLocalScope => _localScopes.Count > 0;
}
