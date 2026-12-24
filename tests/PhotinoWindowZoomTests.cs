using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoWindowZoomTests
{
    [TestMethod]
    public void Zoom_BeforeRun_DefaultsTo100_AndClampsToSupportedRange()
    {
        var window = new PhotinoWindow();

        Assert.AreEqual(100, window.Zoom);

        window.Zoom = 1;
        Assert.AreEqual(25, window.Zoom);

        window.Zoom = 1000;
        Assert.AreEqual(500, window.Zoom);

        window.Zoom = 150;
        Assert.AreEqual(150, window.Zoom);
    }

    [TestMethod]
    public void ZoomEnabled_BeforeRun_DefaultsToTrue()
    {
        var window = new PhotinoWindow();

        Assert.IsTrue(window.ZoomEnabled);

        window.ZoomEnabled = false;
        Assert.IsFalse(window.ZoomEnabled);
    }

    [TestMethod]
    public void RegisterZoomChangedHandler_ThrowsForNullHandler()
    {
        var window = new PhotinoWindow();

        Assert.ThrowsExactly<ArgumentNullException>(() => window.RegisterZoomChangedHandler(null!));
    }

    [TestMethod]
    public void RegisterZoomChangedHandler_ReturnsWindow_AndRaisesEvent()
    {
        var window = new PhotinoWindow();
        var observed = new List<int>();

        var returned = window.RegisterZoomChangedHandler((_, args) => observed.Add(args.Zoom));

        Assert.AreSame(window, returned);

        window.OnZoomChanged(150);

        CollectionAssert.AreEqual(new[] { 150 }, observed);
    }
}
