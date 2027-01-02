using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoWindowWebMessageTests
{
    [TestMethod]
    public void OnWebMessageReceived_DeliversEmptyString()
    {
        var window = new PhotinoWindow();
        var observed = new List<WebMessageReceivedEventArgs>();
        window.WebMessageReceived += (_, args) => observed.Add(args);

        window.OnWebMessageReceived(string.Empty, "https://example.invalid/", null);

        Assert.HasCount(1, observed);
        Assert.AreEqual(string.Empty, observed[0].Message);
        Assert.AreEqual(new Uri("https://example.invalid/"), observed[0].Uri);
    }

    [TestMethod]
    public void OnWebMessageReceived_WithNullMessage_DoesNotDeliver()
    {
        var window = new PhotinoWindow();
        var observed = new List<WebMessageReceivedEventArgs>();
        window.WebMessageReceived += (_, args) => observed.Add(args);

        window.OnWebMessageReceived(null!, "https://example.invalid/", null);

        Assert.HasCount(0, observed);
    }

    [TestMethod]
    public void OnWebMessageReceived_DeliversNormalStringUnchanged()
    {
        var window = new PhotinoWindow();
        var observed = new List<WebMessageReceivedEventArgs>();
        window.WebMessageReceived += (_, args) => observed.Add(args);

        window.OnWebMessageReceived("hello", "https://example.invalid/", null);

        Assert.HasCount(1, observed);
        Assert.AreEqual("hello", observed[0].Message);
        Assert.AreEqual(new Uri("https://example.invalid/"), observed[0].Uri);
    }

    [TestMethod]
    public void OnWebMessageReceived_DeliversOriginValuesUnchanged()
    {
        var window = new PhotinoWindow();
        var observed = new List<WebMessageReceivedEventArgs>();
        window.WebMessageReceived += (_, args) => observed.Add(args);

        window.OnWebMessageReceived("no-origin", "https://example.invalid/frame", null);
        window.OnWebMessageReceived("opaque", "https://example.invalid/frame", "null");
        window.OnWebMessageReceived("origin", "https://example.invalid/frame", "https://example.invalid");

        Assert.HasCount(3, observed);
        Assert.IsNull(observed[0].Origin);
        Assert.AreEqual("null", observed[1].Origin);
        Assert.AreEqual("https://example.invalid", observed[2].Origin);
        Assert.AreEqual(new Uri("https://example.invalid/frame"), observed[2].Uri);
    }
}
