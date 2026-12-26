namespace BazzBasic.Interpreter;

public partial class Interpreter
{
    // A close request ends the entire BASIC statement, including any enclosing FN.
    private sealed class WindowClosedException : OperationCanceledException { }

    private static void ThrowIfWindowClosed()
    {
        if (Graphics.Graphics.QuitRequested) throw new WindowClosedException();
    }

    private static void WaitForDelay(int ms) => WaitForTask(null, ms);

    // A null task is a timed pause. SDL stays on the interpreter thread.
    // WaitAny wakes immediately on completion and leaves exceptions to the caller.
    private static bool WaitForTask(Task? task, int timeoutMs = Timeout.Infinite)
    {
        if (!Graphics.Graphics.IsInitialized)
        {
            if (task != null) return task.IsCompleted || Task.WaitAny([task], timeoutMs) != -1;
            Thread.Sleep(timeoutMs);
            return false;
        }

        long end = timeoutMs < 0 ? long.MaxValue : Environment.TickCount64 + timeoutMs;
        Graphics.Graphics.Flush();
        Task[]? tasks = task == null ? null : [task];
        while (true)
        {
            Graphics.Graphics.Tick();
            ThrowIfWindowClosed();
            if (task?.IsCompleted == true) return true;
            long left = end - Environment.TickCount64;
            if (left <= 0) return false;
            int slice = (int)Math.Min(left, 10);
            if (tasks == null) Thread.Sleep(slice);
            else Task.WaitAny(tasks, slice);
        }
    }

    private static T WaitForResult<T>(Task<T> task)
    {
        WaitForTask(task);
        return task.GetAwaiter().GetResult();
    }
}
