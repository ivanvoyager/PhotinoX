using System.Diagnostics;

using Photino.NET;

namespace PhotinoX.Tests;

internal static class DispatcherTestHelpers
{
    internal static PhotinoDispatcher CreateBoundDispatcher()
    {
        var dispatcher = new PhotinoDispatcher();
        dispatcher.VerifyAccessToCreateWindow();
        return dispatcher;
    }

    internal static bool WaitForPendingInvokeCount(PhotinoDispatcher dispatcher, int expected, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            if (dispatcher.PendingInvokeCount == expected)
                return true;

            Thread.Sleep(1);
        }

        return dispatcher.PendingInvokeCount == expected;
    }

    internal static bool ThrowsInvalidOperation(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    internal static Exception? CaptureException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }
}
