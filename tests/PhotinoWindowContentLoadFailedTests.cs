using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoWindowContentLoadFailedTests
{
    [TestMethod]
    public void RegisterContentLoadFailedHandler_ThrowsForNullHandler()
    {
        var window = new PhotinoWindow();

        Assert.ThrowsExactly<ArgumentNullException>(() => window.RegisterContentLoadFailedHandler(null!));
    }

    [TestMethod]
    public void RegisterContentLoadFailedHandler_ReturnsWindow_AndRaisesEvent()
    {
        var window = new PhotinoWindow();
        var observed = new List<ContentLoadFailedEventArgs>();

        var returned = window.RegisterContentLoadFailedHandler((_, args) => observed.Add(args));

        Assert.AreSame(window, returned);

        window.OnContentLoadFailed("https://example.invalid/page", "CoreWebView2.WebErrorStatus", 13, null);

        Assert.HasCount(1, observed);

        var args = observed[0];
        Assert.IsNotNull(args.Uri);
        Assert.AreEqual(new Uri("https://example.invalid/page"), args.Uri);
        Assert.AreEqual("CoreWebView2.WebErrorStatus", args.ErrorDomain);
        Assert.AreEqual(13L, args.ErrorCode);
        Assert.IsNull(args.ErrorMessage);
    }

    [TestMethod]
    public void OnContentLoadFailed_WithMissingUri_LeavesUriNull()
    {
        var window = new PhotinoWindow();
        var observed = new List<ContentLoadFailedEventArgs>();

        window.ContentLoadFailed += (_, args) => observed.Add(args);

        window.OnContentLoadFailed(null, "NSURLErrorDomain", -1009, "The Internet connection appears to be offline.");

        Assert.HasCount(1, observed);

        var args = observed[0];
        Assert.IsNull(args.Uri);
        Assert.AreEqual("NSURLErrorDomain", args.ErrorDomain);
        Assert.AreEqual(-1009L, args.ErrorCode);
        Assert.AreEqual("The Internet connection appears to be offline.", args.ErrorMessage);
    }

    [TestMethod]
    public void OnContentLoadFailed_PropagatesLongErrorCode()
    {
        var window = new PhotinoWindow();
        long? observedCode = null;

        window.ContentLoadFailed += (_, args) => observedCode = args.ErrorCode;

        window.OnContentLoadFailed("https://example.invalid/", "WebKitNetworkError", 0x1_0000_0001L, "message");

        Assert.AreEqual(0x1_0000_0001L, observedCode);
    }
}
