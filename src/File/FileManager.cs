/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic
 
 File: File\FileManager.cs
 Handles file operations 

 Copyright (c):
	- 2025 - 2026
	- Kristian Virtanen
	- krisu.virtanen@gmail.com

	- Licensed under the MIT License. See LICENSE file in the project root for full license information.
*/

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace BazzBasic.File;

public class FileManager(string rootPath)
{
    private readonly string _rootPath = rootPath;
    private const int ShellCommandTimeout = 5000; // Default timeout for shell commands in milliseconds

    public string RootPath => _rootPath;

    // Read entire file contents as string
    public string ReadFile(string path)
    {
        try
        {
            string fullPath = ResolvePath(path);
            return System.IO.File.ReadAllText(fullPath);
        }
        catch
        {
            return string.Empty; // Return empty string on error
        }
    }

    // Check if file exists
    public bool FileExists(string path)
    {
        try
        {
            string fullPath = ResolvePath(path);
            return System.IO.File.Exists(fullPath);
        }
        catch
        {
            return false;
        }
    }

    // Write content to file (overwrites existing file)
    public bool WriteFile(string path, string content)
    {
        try
        {
            string fullPath = ResolvePath(path);

            // Ensure directory exists
            string? directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            System.IO.File.WriteAllText(fullPath, content);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Append content to end of file
    public bool AppendFile(string path, string content)
    {
        try
        {
            string fullPath = ResolvePath(path);

            // Ensure directory exists
            string? directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            System.IO.File.AppendAllText(fullPath, content);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Delete file
    public bool DeleteFile(string path)
    {
        try
        {
            string fullPath = ResolvePath(path);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }
    /*  List file namesbut no paths/directories in folder, sorted alphabetically.
        pattern uses Windows wildcards (* and ?), default "*".
     Missing folder or any error returns an empty list
    */
    public List<string> ListFiles(string path, string pattern = "*")
    {
        try
        {
            string fullPath = ResolvePath(string.IsNullOrEmpty(path) ? "." : path);
            if (!Directory.Exists(fullPath))
                return [];

            if (string.IsNullOrEmpty(pattern))
                pattern = "*";

            var options = new EnumerationOptions
            {
                MatchType = MatchType.Simple,
                RecurseSubdirectories = false,
                IgnoreInaccessible = true
            };
            var names = Directory.GetFiles(fullPath, pattern, options)
                .Select(f => Path.GetFileName(f))
                .ToList();
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }
        catch
        {
            return [];
        }
    }

    // Execute SHELL command and return output
    // timeout: 0 or omitted = 5000ms default
    public async Task<string> ExecuteShellCommandAsync(string command, int timeout, CancellationToken cancel)
    {
        if (string.IsNullOrWhiteSpace(command))
            return string.Empty;

        if (timeout <= 0)
            timeout = ShellCommandTimeout;

        try
        {
            var processInfo = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c {command}")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var job = CreateJobObjectW(IntPtr.Zero, IntPtr.Zero);
            using var process = System.Diagnostics.Process.Start(processInfo);
            if (process == null) return string.Empty;
            bool assigned = !job.IsInvalid && AssignProcessToJobObject(job, process.SafeHandle);

            // Drain stdout immediately. stderr stays inherited unless the caller uses 2>&1.
            // A child can keep the pipe open after cmd.exe exits, so bound BOTH waits.
            using var stdout = process.StandardOutput;
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            deadline.CancelAfter(timeout);
            try
            {
                var output = stdout.ReadToEndAsync(deadline.Token);
                await Task.WhenAll(process.WaitForExitAsync(deadline.Token), output)
                    .WaitAsync(deadline.Token).ConfigureAwait(false);
                return await output.ConfigureAwait(false);
            }
            catch
            {
                // A job also covers descendants whose immediate parent has already exited.
                if (!assigned || !TerminateJobObject(job, 1))
                    process.Kill(entireProcessTree: true);
                return string.Empty;
            }
        }
        catch
        {
            return string.Empty;
        }
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern SafeFileHandle CreateJobObjectW(IntPtr attributes, IntPtr name);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);

    [DllImport("kernel32.dll")]
    private static extern bool TerminateJobObject(SafeFileHandle job, uint exitCode);

    // Resolve path relative to root or as absolute
    public string ResolvePath(string path)
    {
        // If already absolute, use as-is
        if (Path.IsPathRooted(path))
        {
            return path;
        }

        // Or combine with root path
        return Path.Combine(_rootPath, path);
    }
}
