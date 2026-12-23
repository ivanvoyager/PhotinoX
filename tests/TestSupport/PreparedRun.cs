using Photino.NET;

namespace PhotinoX.Tests;

/// <summary>
/// Opens the native preparing phase for a future run so tests can exercise generation-bound
/// dispatch contracts without starting a native message loop.
/// </summary>
internal sealed class PreparedRun : IDisposable
{
    private bool _completed;

    private PreparedRun(ulong generation) => Generation = generation;

    internal ulong Generation { get; }

    internal static PreparedRun Begin()
    {
        Assert.IsTrue(NativeMethods.PrepareRunNative(out ulong generation), "The native layer did not accept a prepared run.");
        Assert.AreNotEqual(0UL, generation);
        return new PreparedRun(generation);
    }

    internal bool TryAbort()
    {
        if (_completed)
            return false;

        _completed = true;
        return NativeMethods.AbortPreparedRunNative(Generation);
    }

    public void Dispose() => _ = TryAbort();
}
