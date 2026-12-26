using BazzBasic.Lexer;

internal static class SourceExtractor
{
    // Null label denotes the main file. Labels retain the original INCLUDE spelling.
    private sealed record SourceFile(string Path, string? Label)
    {
        public List<string> Lines { get; } = new();
    }

    public static void Extract(string package, string source)
    {
        string stem = Path.GetFileNameWithoutExtension(package);
        if (string.IsNullOrWhiteSpace(stem))
            throw new InvalidDataException("Missing executable name.");

        string parent = Path.GetDirectoryName(package)!;
        string output = Path.Combine(parent, stem + "_extracted");
        if (Path.Exists(output))
            throw new IOException($"Destination already exists: {output}");

        string staging = Path.Combine(parent, ".bb-" + Guid.NewGuid().ToString("N"));
        var main = new SourceFile(Path.Combine(staging, stem + ".bas"), null);
        var files = new Dictionary<string, SourceFile>(StringComparer.OrdinalIgnoreCase)
        {
            [main.Path] = main
        };
        var stack = new Stack<SourceFile>();
        stack.Push(main);

        foreach (string raw in source.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            var current = stack.Peek();
            if (SourceMap.TryReadMarker(line, SourceMap.BeginPrefix, out string name))
            {
                string path = IncludePath(staging, current.Path, name);
                var child = new SourceFile(path, name);
                if (!files.TryAdd(path, child))
                    throw new InvalidDataException($"Conflicting INCLUDE path: {name}");
                current.Lines.Add($"INCLUDE \"{name}\"");
                stack.Push(child);
            }
            else if (SourceMap.TryReadMarker(line, SourceMap.EndPrefix, out string end))
            {
                if (current.Label != end)
                    throw new InvalidDataException($"Unexpected INCLUDE end: {end}");
                stack.Pop();
            }
            else
                current.Lines.Add(line);
        }
        if (stack.Count != 1)
            throw new InvalidDataException($"Missing INCLUDE end: {stack.Peek().Label}");

        Directory.CreateDirectory(staging);
        try
        {
            foreach (var file in files.Values)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file.Path)!);
                using var stream = new FileStream(file.Path, FileMode.CreateNew, FileAccess.Write);
                using var writer = new StreamWriter(stream);
                writer.Write(string.Join("\n", file.Lines));
            }
            Directory.Move(staging, output);
        }
        catch
        {
            Directory.Delete(staging, recursive: true);
            throw;
        }
        Console.WriteLine($"Extracted {files.Count} source file(s) to {output}");
        Console.WriteLine($"Main: {Path.Combine(output, stem + ".bas")}");
        Console.WriteLine("External .bb libraries and assets are not embedded.");
    }

    private static string IncludePath(string root, string current, string name)
    {
        if (Path.IsPathRooted(name) || name.Contains(':') || name.Contains('"'))
            throw new InvalidDataException($"Unsafe INCLUDE path: {name}");

        // Reject Windows aliases before normalization. Allow ../ only within this tree.
        foreach (string part in name.Split('/', '\\'))
        {
            if (part is "." or "..") continue;
            string device = part.Split('.')[0].TrimEnd().ToUpperInvariant();
            if (part.Length == 0 || part.EndsWith('.') || part.EndsWith(' ') ||
                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                device is "CON" or "NUL" or "AUX" or "PRN" or "CONIN$" or "CONOUT$" ||
                (device.Length == 4 && (device.StartsWith("COM") || device.StartsWith("LPT"))
                 && "0123456789¹²³".Contains(device[3])))
                throw new InvalidDataException($"Invalid INCLUDE path: {name}");
        }

        string path = Path.GetFullPath(name, Path.GetDirectoryName(current)!);
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"INCLUDE leaves extraction directory: {name}");
        return path;
    }
}
