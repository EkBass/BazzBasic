/*
 BazzBasic project
 Url: https://github.com/EkBass/BazzBasic

 File: Interpreter\Interpreter.Pipe.cs
 Named pipe mailbox: lets other programs send text lines to a
 running BazzBasic program.

 OPENPIPE name$
 LET msg$ = READPIPE()
 CLOSEPIPE

 - OPENPIPE creates \\.\pipe\<name$>. Anything written to that path
   is queued line by line, e.g. from cmd:  echo hello>\\.\pipe\mygame
 - Receiving runs on a background thread, so the program keeps running.
 - READPIPE() never blocks: next queued line, or "" when nothing waits.
   Empty lines are dropped, so "" always means "no message".
 - One pipe per program. A name already owned by another process
   is an error (FirstPipeInstance).
 - Text is read as UTF-8; a byte order mark (e.g. UTF-16 from
   PowerShell 5.1 redirection) is detected automatically.
 - Default Windows pipe security: only the current user can write.

 Copyright (c):
    - 2025 - 2026
    - Kristian Virtanen
    - krisu.virtanen@gmail.com

    - Licensed under the MIT License. See LICENSE file in the project root.
*/

using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using BazzBasic.Lexer;
using BazzBasic.Parser;

namespace BazzBasic.Interpreter;

public partial class Interpreter
{
    // Instances kept listening at the same time. Some senders (PowerShell)
    // open the path more than once per write; with a single listening
    // instance the second open fails with "all pipe instances are busy".
    private const int PIPE_LISTENERS = 4;

    private ConcurrentQueue<string>? _pipeQueue;     // null = no pipe open
    private CancellationTokenSource? _pipeCts;
    private Task[]? _pipeTasks;
    private volatile string? _pipeError;             // set by a background listener

    // OPENPIPE name$
    private void ExecuteOpenPipe()
    {
        _pos++; // consume OPENPIPE
        string name = EvaluateExpression().AsString().Trim();
        if (_hasError) return;

        if (_pipeQueue != null)
        {
            Error("OPENPIPE: a pipe is already open. Call CLOSEPIPE first.");
            return;
        }
        if (name == "")
        {
            Error("OPENPIPE: pipe name cannot be empty.");
            return;
        }
        if (name.IndexOfAny(['\\', '/', ':']) >= 0 || name.Any(char.IsControl))
        {
            Error($"OPENPIPE: invalid pipe name \"{name}\". Give only the name, not a path.");
            return;
        }

        // Create all listening instances here, so a name conflict is reported
        // at the OPENPIPE line instead of failing silently in the background.
        var instances = new List<NamedPipeServerStream>();
        try
        {
            for (int i = 0; i < PIPE_LISTENERS; i++)
                instances.Add(CreatePipeInstance(name, firstInstance: i == 0));
        }
        catch (Exception ex)
        {
            foreach (var s in instances) s.Dispose();
            if (ex is UnauthorizedAccessException or IOException)
                Error($"OPENPIPE: pipe name \"{name}\" is already in use by another program.");
            else
                Error($"OPENPIPE: {ex.Message}");
            return;
        }

        var queue = new ConcurrentQueue<string>();
        var cts = new CancellationTokenSource();
        _pipeQueue = queue;
        _pipeCts = cts;
        _pipeError = null;
        // Thread-pool tasks: background by nature, never keep the process alive after END
        _pipeTasks = instances
            .Select(s => Task.Run(() => PipeAcceptLoop(name, s, queue, cts.Token)))
            .ToArray();
    }

    // READPIPE() -> next queued line, or "" if nothing is waiting
    private Value EvaluateReadPipe()
    {
        _pos++; // consume READPIPE
        Require(TokenType.TOK_LPAREN, "Expected '(' after READPIPE");
        Require(TokenType.TOK_RPAREN, "Expected ')' after READPIPE");
        if (_hasError) return Value.Empty;

        if (_pipeQueue == null)
        {
            Error("READPIPE: no pipe open. Call OPENPIPE first.");
            return Value.Empty;
        }

        if (_pipeQueue.TryDequeue(out string? msg))
            return Value.FromString(msg);

        // Queue drained: report a background failure, if any
        string? err = _pipeError;
        if (err != null)
        {
            Error($"READPIPE: pipe stopped receiving: {err}");
            return Value.Empty;
        }

        return Value.Empty;
    }

    // CLOSEPIPE — silent no-op if no pipe is open
    private void ExecuteClosePipe()
    {
        _pos++; // consume CLOSEPIPE

        if (_pipeCts != null)
        {
            try { _pipeCts.Cancel(); } catch { /* ignore */ }
            try { if (_pipeTasks != null) Task.WaitAll(_pipeTasks, 1000); } catch { /* ignore */ }
            _pipeCts.Dispose();
        }

        _pipeCts = null;
        _pipeTasks = null;
        _pipeQueue = null;
        _pipeError = null;
    }

    // ----- helpers -----

    private static NamedPipeServerStream CreatePipeInstance(string name, bool firstInstance)
    {
        var options = PipeOptions.Asynchronous;
        if (firstInstance) options |= PipeOptions.FirstPipeInstance;

        // InOut: accepts senders that open the pipe for write or read/write
        return new NamedPipeServerStream(
            name,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            options);
    }

    // One listener: accept senders one after another until CLOSEPIPE.
    private async Task PipeAcceptLoop(string name, NamedPipeServerStream server,
                                      ConcurrentQueue<string> queue, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await server.WaitForConnectionAsync(token).ConfigureAwait(false);

                // Open the next instance before reading, so a second sender
                // right behind this one doesn't get "all pipe instances are busy".
                var next = CreatePipeInstance(name, firstInstance: false);
                var connected = server;
                server = next;

                _ = Task.Run(() => ReadPipeClient(connected, queue));
            }
        }
        catch (OperationCanceledException) { /* CLOSEPIPE */ }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested) _pipeError = ex.Message;
        }
        finally
        {
            try { server.Dispose(); } catch { /* ignore */ }
        }
    }

    // Read one sender until it disconnects; every non-empty line is a message.
    private static void ReadPipeClient(NamedPipeServerStream stream, ConcurrentQueue<string> queue)
    {
        try
        {
            using (stream)
            using (var reader = new StreamReader(stream, new UTF8Encoding(false),
                                                 detectEncodingFromByteOrderMarks: true))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length > 0) queue.Enqueue(line);
                }
            }
        }
        catch { /* sender vanished mid-send: keep what already arrived */ }
    }
}
