using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoApplicationLifecycleTests
{
    [TestMethod]
    public void Current_ReturnsSameApplication_AndSecondInstanceIsRejected()
    {
        var first = PhotinoApplication.Current;
        var second = PhotinoApplication.Current;

        Assert.AreSame(first, second);
        Assert.AreSame(first.Dispatcher, second.Dispatcher);
        Assert.IsFalse(first.IsRunning);
        Assert.ThrowsExactly<InvalidOperationException>(() => _ = new PhotinoApplication());
    }
}
