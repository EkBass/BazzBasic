/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: Program.cs
 BazzBasic - BASIC Interpreter (console). The IDE is a separate exe: BazzBasic-IDE.exe

 Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/

using System.Runtime.InteropServices;
using System.Text;
using BazzBasic.Lexer;
using BazzBasic.Interpreter;
using BazzBasic.Preprocessor;

// Win32 API
[DllImport("kernel32.dll")]
static extern uint GetConsoleProcessList(uint[] processList, uint processCount);

// IDE "BazzBasic.exe" without arguments starts
const string IDE_EXE_NAME = "BazzBasic-IDE.exe";

// DirectSound
Environment.SetEnvironmentVariable("SDL_AUDIODRIVER", "directsound");

// Unicode console I/O.
try { Console.OutputEncoding = Encoding.UTF8; } catch { }
try { Console.InputEncoding  = Encoding.UTF8; } catch { }

// Standalone format: interpreter | UTF-8 source | Int64 byte count (LE) | signature.
const string PackageSignature = "---BAZZBASIC-V2---";
string? embeddedCode;
try
{
    embeddedCode = GetEmbeddedCode(Environment.ProcessPath);
}
catch (Exception ex)
{
    Console.WriteLine($"Error reading embedded program: {ex.Message}");
    return 1;
}
if (embeddedCode != null)
{
    // Run embedded code
    try
    {
        string exePath = Environment.ProcessPath ?? "";
        string basePath = Path.GetDirectoryName(exePath) ?? Directory.GetCurrentDirectory();
        if (!RunProgram(embeddedCode, basePath, null, args))
            return 1;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
        return 1;
    }
    return 0;
}

// Read the requested package as data. Never start the target executable.
if (args.Length > 0 && args[0].Equals("-extract", StringComparison.OrdinalIgnoreCase))
{
    if (args.Length != 2 || !Path.GetExtension(args[1]).Equals(".exe", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Usage: BazzBasic.exe -extract program.exe");
        return 1;
    }
    try
    {
        string path = Path.GetFullPath(args[1]);
        string source = GetEmbeddedCode(path)
            ?? throw new InvalidDataException("No embedded BazzBasic source found.");
        SourceExtractor.Extract(path, source);
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error extracting source: {ex.Message}");
        return 1;
    }
}

// Check for -exe packaging command
if (args.Length >= 2 && args[0].ToLower() == "-exe")
{
    Console.WriteLine("Packaging to standalone exe...");
    string sourceFile = args[1];
    return PackageExe(sourceFile);
}

// Check for -lib library compilation command
if (args.Length >= 2 && args[0].ToLower() == "-lib")
{
    Console.WriteLine("Generating library (.bb)...");
    string sourceFile = args[1];
    return CompileLibrary(sourceFile);
}

// Check for -v version info
if (args.Length == 1 && (args[0].ToLower() == "-v" || args[0].ToLower() == "-version"))
{
    Console.WriteLine($"Version: {BazzBasic.AppInfo.Version}");
    Console.WriteLine($"Url: {BazzBasic.AppInfo.Url}");
    return 0;
}

// Check for -guide for beginner's guide link
if (args.Length == 1 && (args[0].ToLower() == "-guide" || args[0].ToLower() == "-help"))
{
    Console.WriteLine("BazzBasic - Beginner's Guide");
    Console.WriteLine("Url: https://github.com/EkBass/BazzBasic-Beginners-Guide/releases");
    return 0;
}

// Check for -checkupdate
// (-checkupdates accepted too: older manual pages used that spelling)
if (args.Length == 1 && (args[0].ToLower() == "-checkupdate" || args[0].ToLower() == "-checkupdates"))
{
    string result = await BazzBasic.UpdateChecker.CheckAsync();
    Console.WriteLine(result);
    return 0;
}

// Normal operation: no arguments -> start the IDE next to us, otherwise run a file
if (args.Length == 0)
{
    // Backward compatibility: double-clicking BazzBasic.exe used to open the IDE
    string exeDir = Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? "";
    string idePath = Path.Combine(exeDir, IDE_EXE_NAME);
    if (File.Exists(idePath))
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = idePath,
                WorkingDirectory = exeDir,
                UseShellExecute = true
            });
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: could not start {IDE_EXE_NAME}: {ex.Message}");
        }
    }

    PrintUsage();

    // Started by double-click: keep the window open so the text can be read
    bool ownConsole = false;
    try { ownConsole = GetConsoleProcessList(new uint[2], 2) == 1; } catch { }
    if (ownConsole)
    {
        Console.WriteLine();
        Console.Write("Press any key to close...");
        try { Console.ReadKey(true); } catch { }
    }
    return 0;
}
else
{
    // File argument - run interpreter (console stays attached)
    string filename = args[0];
    if (!File.Exists(filename))
    {
        Console.WriteLine($"Error: File not found: {filename}");
        return 1;
    }
    
    string[] userArgs = args.Length > 1 ? args[1..] : [];
    
    try
    {
        string source = File.ReadAllText(filename);
        string basePath = Path.GetDirectoryName(Path.GetFullPath(filename)) ?? Directory.GetCurrentDirectory();
        if (!RunProgram(source, basePath, filename, userArgs))
            return 1;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
        return 1;
    }
}

return 0;

// ============================================================================
// Helper functions
// ============================================================================

static void PrintUsage()
{
    Console.WriteLine($"{BazzBasic.AppInfo.Name} {BazzBasic.AppInfo.Version} - {BazzBasic.AppInfo.Url}");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  BazzBasic.exe program.bas [args...]   Run a program");
    Console.WriteLine("  BazzBasic.exe -exe program.bas        Compile to a standalone .exe");
    Console.WriteLine("  BazzBasic.exe -extract program.exe    Recover source into program_extracted/");
    Console.WriteLine("  BazzBasic.exe -lib library.bas        Compile a library to .bb");
    Console.WriteLine("  BazzBasic.exe -v | -version           Show version");
    Console.WriteLine("  BazzBasic.exe -checkupdate            Check for a newer version");
    Console.WriteLine("  BazzBasic.exe -guide | -help          Beginner's guide link");
    Console.WriteLine();
    Console.WriteLine($"The editor is {IDE_EXE_NAME} (not found next to BazzBasic.exe).");
}

// Runs the program on its own thread with a large stack.
// DEF FN calls recurse on the C# call stack (~13 frames per BASIC call), so the default
// 1 MB main-thread stack crashed the whole process with "Stack overflow" at only
// ~500-700 levels of BASIC recursion. 256 MB is reserved virtually and committed only
// as it is used. CallUserFunction also checks the remaining stack and reports a clean
// BASIC error before it runs out.
static bool RunProgram(string source, string basePath = "", string? filename = null, string[]? userArgs = null)
{
    const int INTERPRETER_STACK_SIZE = 256 * 1024 * 1024;
    bool ok = false;
    Exception? failure = null;

    var thread = new System.Threading.Thread(() =>
    {
        try { ok = RunProgramCore(source, basePath, filename, userArgs); }
        catch (Exception ex) { failure = ex; }
    }, INTERPRETER_STACK_SIZE);

    thread.Start();
    thread.Join();

    // Re-throw on the caller's thread so the existing "Error: ..." handlers still apply
    if (failure != null)
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();

    return ok;
}

static bool RunProgramCore(string source, string basePath, string? filename, string[]? userArgs)
{
    try
    {
        // Preprocess - handle INCLUDE directives for .bas files
        var preprocessor = new Preprocessor(basePath);
        string processedSource = preprocessor.Process(source, filename);

        // Line map merged line -> (file, line) from the INCLUDE markers, for error messages (T27)
        var sourceMap = SourceMap.Build(processedSource);

        // Tokenize
        var lexer = new Lexer(processedSource, sourceMap);
        var tokens = lexer.Tokenize();

        // Load .bb libraries (if any INCLUDE "*.bb" statements)
        // .bb are tokenized libraries, so this step adds their tokens into the main token list
        var libraryLoader = new LibraryLoader(basePath, sourceMap);
        tokens = libraryLoader.ProcessLibraries(tokens);

        // Run
        var interpreter = new Interpreter(tokens, basePath, userArgs, sourceMap);
        interpreter.Run();
        return !interpreter.HasError;
    }
    finally
    {
        // Always shutdown graphics on exit
        if (BazzBasic.Graphics.Graphics.IsInitialized)
        {
            BazzBasic.Graphics.Graphics.Shutdown();
        }
    }
}


// Check if this exe has embedded BASIC code appended to it.
// Returns the code if found, null otherwise.
static string? GetEmbeddedCode(string? path)
{
    if (string.IsNullOrEmpty(path)) return null;

    using var exe = File.OpenRead(path);
    byte[] signature = Encoding.ASCII.GetBytes(PackageSignature);
    int footerSize = sizeof(long) + signature.Length;
    if (exe.Length < footerSize) return null;

    exe.Seek(-footerSize, SeekOrigin.End);
    using var reader = new BinaryReader(exe);
    long length = reader.ReadInt64();
    if (reader.ReadBytes(signature.Length).AsSpan().SequenceEqual(signature))
    {
        if (length < 0 || length > Array.MaxLength || length > exe.Length - footerSize)
            throw new InvalidDataException("Invalid embedded program length.");

        exe.Seek(-footerSize - length, SeekOrigin.End);
        byte[] source = new byte[(int)length];
        exe.ReadExactly(source);
        return new UTF8Encoding(false, true).GetString(source);
    }

    // Legacy packages have no length. Keep their original 1 MiB search window.
    int size = (int)Math.Min(exe.Length, 1024 * 1024);
    exe.Seek(-size, SeekOrigin.End);
    byte[] tail = new byte[size];
    exe.ReadExactly(tail);
    byte[] marker = Encoding.ASCII.GetBytes("---BAZZBASIC---");
    int index = tail.AsSpan().LastIndexOf(marker);
    if (index < 0 || index + marker.Length == size) return null;
    return Encoding.UTF8.GetString(tail.AsSpan(index + marker.Length));
}

// Package a BASIC file into a standalone exe
static int PackageExe(string sourceFile)
{
    if (!File.Exists(sourceFile))
    {
        Console.WriteLine($"Error: File not found: {sourceFile}");
        return 1;
    }
    
    // Determine output filename
    string outputFile = Path.GetFileNameWithoutExtension(sourceFile) + ".exe";
    string outputPath = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(sourceFile)) ?? Directory.GetCurrentDirectory(),
        outputFile
    );
    
    // Get path to this exe
    string? thisExe = Environment.ProcessPath;
    if (string.IsNullOrEmpty(thisExe) || !File.Exists(thisExe))
    {
        Console.WriteLine("Error: Cannot locate BazzBasic executable");
        return 1;
    }
    
    try
    {
        // Read source BASIC code and process INCLUDE directives
        // so the standalone exe contains the fully merged source
        string rawSource = File.ReadAllText(sourceFile);
        string basePath = Path.GetDirectoryName(Path.GetFullPath(sourceFile)) ?? Directory.GetCurrentDirectory();
        var preprocessor = new Preprocessor(basePath);
        string sourceCode = preprocessor.Process(rawSource, sourceFile);
        
        // Embedded programs run before argument dispatch, so this is the clean interpreter.
        using var interpreter = File.OpenRead(thisExe);
        using var output = File.Create(outputPath);
        interpreter.CopyTo(output);
        long start = output.Position;
        using (var writer = new StreamWriter(output, new UTF8Encoding(false), leaveOpen: true))
            writer.Write(sourceCode);

        using var footer = new BinaryWriter(output, Encoding.UTF8, leaveOpen: true);
        footer.Write(output.Position - start);
        footer.Write(Encoding.ASCII.GetBytes(PackageSignature));
        output.Flush();
        Console.WriteLine($"Created: {outputPath}");
        Console.WriteLine($"Size: {output.Length:N0} bytes");
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error creating exe: {ex.Message}");
        return 1;
    }
}


// Compile a BASIC library file to tokenized .bb format
static int CompileLibrary(string sourceFile)
{
    if (!File.Exists(sourceFile))
    {
        Console.WriteLine($"Error: File not found: {sourceFile}");
        return 1;
    }
    
    // Determine output filename and library name
    string baseName = Path.GetFileNameWithoutExtension(sourceFile);
    string libraryName = baseName.ToUpperInvariant();
    string outputFile = baseName + ".bb";
    string outputPath = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(sourceFile)) ?? Directory.GetCurrentDirectory(),
        outputFile
    );
    
    try
    {
        // Read and tokenize source
        string source = File.ReadAllText(sourceFile);
        var lexer = new Lexer(source);
        var tokens = lexer.Tokenize();
        
        // Validate: only DEF FN allowed
        var errors = TokenSerializer.ValidateLibraryContent(tokens);
        if (errors.Count > 0)
        {
            Console.WriteLine("Library validation failed:");
            foreach (var error in errors)
            {
                Console.WriteLine($"  {error}");
            }
            return 1;
        }
        
        // Add library prefix to function names
        TokenSerializer.AddFunctionPrefix(tokens, libraryName);
        
        // Serialize to binary
        byte[] data = TokenSerializer.Serialize(tokens, libraryName);
        
        // Write output
        File.WriteAllBytes(outputPath, data);
        
        Console.WriteLine($"Created library: {outputPath}");
        Console.WriteLine($"Library name: {libraryName}");
        Console.WriteLine($"Size: {data.Length:N0} bytes");
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error compiling library: {ex.Message}");
        return 1;
    }
}
