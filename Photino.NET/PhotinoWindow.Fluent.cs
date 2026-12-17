using System.Buffers;
using System.Diagnostics;
using System.Drawing;

using static Photino.NET.NativeMethods;

namespace Photino.NET;

partial class PhotinoWindow
{
    #region Lifecycle / window actions

    /// <summary>
    /// Maximizes the native window.
    /// </summary>
    /// <remarks>
    /// If called before native window initialization, the window will be maximized on startup.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow Maximize()
    {
        Log($".{nameof(Maximize)}()");
        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            _startupParameters.Geometry.WindowState = PhotinoWindowState.Maximized;
        }
        else
        {
            Dispatcher.Invoke(static nativeInstance => Photino_Maximize(nativeInstance), _nativeInstance);
        }

        return this;
    }

    /// <summary>
    /// Minimizes the native window.
    /// </summary>
    /// <remarks>
    /// If called before native window initialization, the window will be minimized on startup.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow Minimize()
    {
        Log($".{nameof(Minimize)}()");
        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            _startupParameters.Geometry.WindowState = PhotinoWindowState.Minimized;
        }
        else
        {
            Dispatcher.Invoke(static nativeInstance => Photino_Minimize(nativeInstance), _nativeInstance);
        }

        return this;
    }

    /// <summary>
    /// Restores the native window from a minimized, maximized, or fullscreen state back to its normal state.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow Restore()
    {
        Log($".{nameof(Restore)}()");
        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            _startupParameters.Geometry.WindowState = PhotinoWindowState.Normal;
        }
        else
        {
            Dispatcher.Invoke(static nativeInstance => Photino_Restore(nativeInstance), _nativeInstance);
        }

        return this;
    }

    /// <summary>
    /// Brings the native Photino window to the front.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <remarks>
    /// If the window has not been initialized yet, it is initialized and shown.
    /// If the window is hidden, it is shown.
    /// If the window is minimized, it is restored before activation.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public PhotinoWindow BringToFront()
    {
        Log($".{nameof(BringToFront)}()");
        ThrowIfClosed();

        Show();

        if (WindowState == PhotinoWindowState.Minimized)
            Restore();

        Activate();
        return this;
    }

    #endregion

    #region Startup / initialization options

    /// <summary>
    /// Sets the native window <see cref="PhotinoWindow.Title"/>.
    /// Default is <c>PhotinoX</c>.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="title">Window title</param>
    public PhotinoWindow SetTitle(string title)
    {
        if (LogVerbosity > 1)
            Log($".{nameof(SetTitle)}({title})");
        else if (LogVerbosity == 1)
            Log($".{nameof(SetTitle)}()");

        Title = title;
        return this;
    }

    /// <summary>
    /// Sets the icon file for the native window title bar.
    /// The file must be located on the local machine and cannot be a URL. The default is none.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="iconFile"/> is null, empty, whitespace, or does not reference an existing file.
    /// </exception>
    /// <param name="iconFile">The file path to the icon.</param>
    public PhotinoWindow SetIconFile(string iconFile)
    {
        if (LogVerbosity > 1)
            Log($".{nameof(SetIconFile)}({iconFile})");
        else if (LogVerbosity == 1)
            Log($".{nameof(SetIconFile)}()");

        IconFile = iconFile;
        return this;
    }

    /// <summary>
    /// When true the native window starts at the OS Default size.
    /// Default is true.
    /// </summary>
    /// <remarks>
    /// Overrides <see cref="PhotinoWindow.Height"/> and <see cref="PhotinoWindow.Width"/> properties.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="useOsDefault">Whether the OS Default should be used.</param>
    public PhotinoWindow SetUseOsDefaultSize(bool useOsDefault)
    {
        Log($".{nameof(SetUseOsDefaultSize)}({useOsDefault})");
        UseOsDefaultSize = useOsDefault;
        return this;
    }

    /// <summary>
    /// When true the native window starts up at the OS Default location.
    /// Default is true.
    /// </summary>
    /// <remarks>
    /// Overrides <see cref="PhotinoWindow.Left"/> (X) and <see cref="PhotinoWindow.Top"/> (Y) properties.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="useOsDefault">Whether the OS Default should be used.</param>
    public PhotinoWindow SetUseOsDefaultLocation(bool useOsDefault)
    {
        Log($".{nameof(SetUseOsDefaultLocation)}({useOsDefault})");
        UseOsDefaultLocation = useOsDefault;
        return this;
    }

    /// <summary>
    /// Sets whether this window should use a native owner relationship with its logical parent where supported.
    /// Currently supported on Windows only. Default is false.
    /// </summary>
    /// <remarks>
    /// This option only has an effect before native window initialization and when the window has a parent.
    /// On Windows, owned windows stay above their owner and follow native owner-window behavior.
    /// </remarks>
    /// <param name="useNativeWindowOwner">
    /// <see langword="true"/> to use the native owner relationship; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetUseNativeWindowOwner(bool useNativeWindowOwner)
    {
        Log($".{nameof(SetUseNativeWindowOwner)}({useNativeWindowOwner})");
        UseNativeWindowOwner = useNativeWindowOwner;
        return this;
    }

    #endregion

    #region Geometry

    /// <summary>
    /// Sets the native window size. This represents the <see cref="PhotinoWindow.Width"/> and the <see cref="PhotinoWindow.Height"/> of the window.
    /// On Windows, the size uses 96-DPI logical units.
    /// The default size is 0,0.
    /// </summary>
    /// <seealso cref="UseOsDefaultSize"/>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="size">Width &amp; Height</param>
    public PhotinoWindow SetSize(Size size)
    {
        Log($".{nameof(SetSize)}({size})");
        Size = size;
        return this;
    }

    /// <summary>
    /// Sets the native window size. This represents the <see cref="PhotinoWindow.Width"/> and the <see cref="PhotinoWindow.Height"/> of the window.
    /// On Windows, the size uses 96-DPI logical units.
    /// The default size is 0,0.
    /// </summary>
    /// <seealso cref="UseOsDefaultSize"/>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="width">The window width.</param>
    /// <param name="height">The window height.</param>
    public PhotinoWindow SetSize(int width, int height)
    {
        Log($".{nameof(SetSize)}({width}, {height})");
        Size = new Size(width, height);
        return this;
    }

    /// <summary>
    /// Sets the native window <see cref="PhotinoWindow.Width"/>.
    /// On Windows, the width uses 96-DPI logical units.
    /// Default is 0.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <seealso cref="UseOsDefaultSize"/>
    /// <param name="width">The window width.</param>
    public PhotinoWindow SetWidth(int width)
    {
        Log($".{nameof(SetWidth)}({width})");
        Width = width;
        return this;
    }

    /// <summary>
    /// Sets the native window <see cref="PhotinoWindow.Height"/>.
    /// On Windows, the height uses 96-DPI logical units.
    /// Default is 0.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <seealso cref="UseOsDefaultSize"/>
    /// <param name="height">The window height.</param>
    public PhotinoWindow SetHeight(int height)
    {
        Log($".{nameof(SetHeight)}({height})");
        Height = height;
        return this;
    }

    /// <summary>
    /// Sets the native window <see cref="PhotinoWindow.Left"/> (X) and <see cref="PhotinoWindow.Top"/> coordinates (Y) in pixels.
    /// Default is 0,0 which means the window will be aligned to the top left edge of the screen.
    /// </summary>
    /// <seealso cref="UseOsDefaultLocation" />
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="location">Location as a <see cref="Point"/></param>
    public PhotinoWindow SetLocation(Point location)
    {
        Log($".{nameof(SetLocation)}({location})");
        Location = location;
        return this;
    }

    /// <summary>
    /// Sets the native window to a new <see cref="PhotinoWindow.Left"/> (X) coordinate in pixels.
    /// Default is 0.
    /// </summary>
    /// <seealso cref="UseOsDefaultLocation" />
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="left">Position in pixels from the left (X).</param>
    public PhotinoWindow SetLeft(int left)
    {
        Log($".{nameof(SetLeft)}({left})");
        Left = left;
        return this;
    }

    /// <summary>
    /// Sets the native window <see cref="PhotinoWindow.Top"/> (Y) coordinate in pixels.
    /// Default is 0.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <seealso cref="UseOsDefaultLocation"/>
    /// <param name="top">Position in pixels from the top (Y).</param>
    public PhotinoWindow SetTop(int top)
    {
        Log($".{nameof(SetTop)}({top})");
        Top = top;
        return this;
    }

    /// <summary>
    /// Moves the native window to the specified location on the screen in pixels using a Point.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="location">Position as <see cref="Point"/></param>
    /// <param name="allowOutsideWorkArea">Whether the window can go off-screen (work area)</param>
    public PhotinoWindow MoveTo(Point location, bool allowOutsideWorkArea = false)
    {
        if (LogVerbosity > 2)
        {
            Log($".{nameof(MoveTo)}({location}, {allowOutsideWorkArea}), Current location: {Location}");
        }
        else
        {
            Log($".{nameof(MoveTo)}({location}, {allowOutsideWorkArea})");
        }

        ThrowIfClosed();

        // If the window is outside the work area,
        // recalculate the position and continue.
        // When window isn't initialized yet, cannot determine screen size.
        if (allowOutsideWorkArea == false && _nativeInstance != IntPtr.Zero)
        {
            var size = Size;
            var workArea = MainMonitor.WorkArea;

            int horizontalWindowEdge = location.X + size.Width;
            int verticalWindowEdge = location.Y + size.Height;

            int horizontalWorkAreaEdge = workArea.Width;
            int verticalWorkAreaEdge = workArea.Height;

            bool isOutsideHorizontalWorkArea = horizontalWindowEdge > horizontalWorkAreaEdge;
            bool isOutsideVerticalWorkArea = verticalWindowEdge > verticalWorkAreaEdge;

            location = new Point(
                isOutsideHorizontalWorkArea ? horizontalWorkAreaEdge - size.Width : location.X,
                isOutsideVerticalWorkArea ? verticalWorkAreaEdge - size.Height : location.Y
            );
        }

        // Top-based Y is converted to AppKit coordinates once, in the native layer:
        // Photino::SetPosition() in Photino.Mac.Window.mm.
        Location = location;

        return this;
    }

    /// <summary>
    /// Moves the native window to the specified location on the screen in pixels
    /// using <see cref="PhotinoWindow.Left"/> (X) and <see cref="PhotinoWindow.Top"/> (Y) properties.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="left">Position from left in pixels</param>
    /// <param name="top">Position from top in pixels</param>
    /// <param name="allowOutsideWorkArea">Whether the window can go off-screen (work area)</param>
    public PhotinoWindow MoveTo(int left, int top, bool allowOutsideWorkArea = false)
    {
        Log($".{nameof(MoveTo)}({left}, {top}, {allowOutsideWorkArea})");
        return MoveTo(new Point(left, top), allowOutsideWorkArea);
    }

    /// <summary>
    /// Moves the native window relative to its current location on the screen
    /// using a <see cref="Point"/>.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="offset">Relative offset</param>
    public PhotinoWindow Offset(Point offset)
    {
        Log($".{nameof(Offset)}({offset})");
        var location = Location;
        int left = location.X + offset.X;
        int top = location.Y + offset.Y;
        return MoveTo(left, top);
    }

    /// <summary>
    /// Moves the native window relative to its current location on the screen in pixels
    /// using <see cref="PhotinoWindow.Left"/> (X) and <see cref="PhotinoWindow.Top"/> (Y) properties.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="left">Relative offset from left in pixels</param>
    /// <param name="top">Relative offset from top in pixels</param>
    public PhotinoWindow Offset(int left, int top)
    {
        Log($".{nameof(Offset)}({left}, {top})");
        return Offset(new Point(left, top));
    }

    /// <summary>
    /// Sets the native window minimum size.
    /// On Windows, the size uses 96-DPI logical units.
    /// </summary>
    /// <param name="minWidth">The minimum window width.</param>
    /// <param name="minHeight">The minimum window height.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMinSize(int minWidth, int minHeight)
    {
        Log($".{nameof(SetMinSize)}({minWidth}, {minHeight})");
        MinSize = new Point(minWidth, minHeight);
        return this;
    }

    /// <summary>
    /// Sets the native window minimum width.
    /// On Windows, the size uses 96-DPI logical units.
    /// </summary>
    /// <param name="minWidth">The minimum window width.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMinWidth(int minWidth)
    {
        Log($".{nameof(SetMinWidth)}({minWidth})");
        MinWidth = minWidth;
        return this;
    }

    /// <summary>
    /// Sets the native window minimum height.
    /// On Windows, the size uses 96-DPI logical units.
    /// </summary>
    /// <param name="minHeight">The minimum window height.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMinHeight(int minHeight)
    {
        Log($".{nameof(SetMinHeight)}({minHeight})");
        MinHeight = minHeight;
        return this;
    }

    /// <summary>
    /// Sets the native window maximum size.
    /// On Windows, the size uses 96-DPI logical units.
    /// </summary>
    /// <param name="maxWidth">The maximum window width.</param>
    /// <param name="maxHeight">The maximum window height.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMaxSize(int maxWidth, int maxHeight)
    {
        Log($".{nameof(SetMaxSize)}({maxWidth}, {maxHeight})");
        MaxSize = new Point(maxWidth, maxHeight);
        return this;
    }

    /// <summary>
    /// Sets the native window maximum width.
    /// On Windows, the size uses 96-DPI logical units.
    /// </summary>
    /// <param name="maxWidth">The maximum window width.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMaxWidth(int maxWidth)
    {
        Log($".{nameof(SetMaxWidth)}({maxWidth})");
        MaxWidth = maxWidth;
        return this;
    }

    /// <summary>
    /// Sets the native window maximum height.
    /// On Windows, the size uses 96-DPI logical units.
    /// </summary>
    /// <param name="maxHeight">The maximum window height.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMaxHeight(int maxHeight)
    {
        Log($".{nameof(SetMaxHeight)}({maxHeight})");
        MaxHeight = maxHeight;
        return this;
    }

    /// <summary>
    /// Centers the native window on the primary display.
    /// </summary>
    /// <remarks>
    /// If called before native window initialization, the window will be centered on startup.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow Center()
    {
        Log($".{nameof(Center)}()");
        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            _startupParameters.Geometry.CenterOnInitialize = true;
            _startupParameters.Geometry.UseOsDefaultLocation = false;
        }
        else
        {
            Dispatcher.Invoke(static nativeInstance => Photino_Center(nativeInstance), _nativeInstance);
        }

        return this;
    }

    #endregion

    #region Window state

    /// <summary>
    /// Sets the native window state.
    /// </summary>
    /// <param name="state">The native window state.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="state"/> is not a defined <see cref="PhotinoWindowState"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public PhotinoWindow SetWindowState(PhotinoWindowState state)
    {
        Log($".{nameof(SetWindowState)}({state})");
        ThrowIfClosed();

        WindowState = state;

        return this;
    }

    /// <summary>
    /// Sets whether the native window should be fullscreen.
    /// </summary>
    /// <remarks>
    /// If called before native window initialization, the window will be fullscreen on startup.
    /// </remarks>
    /// <param name="fullScreen">
    /// <see langword="true"/> to enter fullscreen mode; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public PhotinoWindow SetFullScreen(bool fullScreen)
    {
        Log($".{nameof(SetFullScreen)}({fullScreen})");
        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            if (fullScreen)
                _startupParameters.Geometry.WindowState = PhotinoWindowState.FullScreen;
            else if (_startupParameters.Geometry.WindowState == PhotinoWindowState.FullScreen)
                _startupParameters.Geometry.WindowState = PhotinoWindowState.Normal;
        }
        else
        {
            Dispatcher.Invoke(static state =>
            {
                Photino_SetFullScreen(state.NativeInstance, (byte)(state.FullScreen ? 1 : 0));
            }, (NativeInstance: _nativeInstance, FullScreen: fullScreen));
        }

        return this;
    }

    /// <summary>
    /// Sets whether the native window is maximized.
    /// Default is false.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="maximized">Whether the window should be maximized.</param>
    public PhotinoWindow SetMaximized(bool maximized)
    {
        Log($".{nameof(SetMaximized)}({maximized})");
        ThrowIfClosed();

        if (maximized)
            return Maximize();

        if (_nativeInstance == IntPtr.Zero)
        {
            if (_startupParameters.Geometry.WindowState == PhotinoWindowState.Maximized)
                _startupParameters.Geometry.WindowState = PhotinoWindowState.Normal;
        }
        else
        {
            Dispatcher.Invoke(static nativeInstance => Photino_SetMaximized(nativeInstance, 0), _nativeInstance);
        }

        return this;
    }

    /// <summary>
    /// Sets whether the native window is minimized (hidden).
    /// Default is false.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="minimized">Whether the window should be minimized.</param>
    public PhotinoWindow SetMinimized(bool minimized)
    {
        Log($".{nameof(SetMinimized)}({minimized})");
        ThrowIfClosed();

        if (minimized)
            return Minimize();

        if (_nativeInstance == IntPtr.Zero)
        {
            if (_startupParameters.Geometry.WindowState == PhotinoWindowState.Minimized)
                _startupParameters.Geometry.WindowState = PhotinoWindowState.Normal;
        }
        else
        {
            Dispatcher.Invoke(static nativeInstance => Photino_SetMinimized(nativeInstance, 0), _nativeInstance);
        }

        return this;
    }

    /// <summary>
    /// Sets whether the native window can be resized by the user.
    /// Default is true.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="resizable">Whether the window is resizable</param>
    public PhotinoWindow SetResizable(bool resizable)
    {
        Log($".{nameof(SetResizable)}({resizable})");
        Resizable = resizable;
        return this;
    }

    /// <summary>
    /// Sets whether the native window is always at the top of the z-order.
    /// Default is false.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="topmost">Whether the window is at the top</param>
    public PhotinoWindow SetTopmost(bool topmost)
    {
        Log($".{nameof(SetTopmost)}({topmost})");
        Topmost = topmost;
        return this;
    }

    #endregion

    #region Chrome / appearance

    /// <summary>
    /// When true, the native window will appear without a title bar or border.
    /// By default, this is set to false.
    /// </summary>
    /// <remarks>
    /// The application must provide its own title bar and window controls.
    /// Use <see cref="BeginWindowDrag()"/> and <see cref="BeginWindowResize(PhotinoWindowEdge)"/>
    /// to drive custom chrome interactions where supported.
    /// On Linux, native chromeless drag and resize are configured through
    /// <see cref="SetLinuxChromelessDragRegion(int, int, int, int)"/>,
    /// <see cref="SetLinuxChromelessDragRegions(IReadOnlyList{LayoutRegion}, IReadOnlyList{LayoutRegion}?)"/>,
    /// <see cref="SetLinuxChromelessResizeBorderThickness(int)"/>, or
    /// <see cref="LinuxChromelessSettings"/>.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="chromeless">Whether the window should be chromeless</param>
    public PhotinoWindow SetChromeless(bool chromeless)
    {
        Log($".{nameof(SetChromeless)}({chromeless})");
        Chromeless = chromeless;
        return this;
    }

    /// <summary>
    /// Sets the Linux-only native chromeless drag region.
    /// </summary>
    /// <param name="height">
    /// Height, in logical pixels, of the native drag region.
    /// Set to 0 to disable native Linux chromeless drag.
    /// </param>
    /// <param name="rightInset">
    /// Right inset, in logical pixels, excluded from the native drag region.
    /// This is the common case for excluding custom title bar buttons from native drag.
    /// </param>
    /// <param name="leftInset">
    /// Left inset, in logical pixels, excluded from the native drag region.
    /// </param>
    /// <param name="topInset">
    /// Top inset, in logical pixels, excluded from the native drag region.
    /// </param>
    /// <remarks>
    /// <para>
    /// Linux only. Ignored on Windows and macOS.
    /// </para>
    /// <para>
    /// Before native window initialization, the region is stored as startup configuration.
    /// After initialization, the region replaces all currently configured drag and no-drag regions.
    /// </para>
    /// <para>
    /// The native drag region is:
    /// y &gt;= topInset,
    /// y &lt; topInset + height,
    /// x &gt;= leftInset,
    /// x &lt; WebView width - rightInset.
    /// </para>
    /// <para>
    /// The parameter order preserves compatibility and is optimized for the common custom-title-bar
    /// layout where window buttons are placed on the right side.
    /// </para>
    /// </remarks>
    public PhotinoWindow SetLinuxChromelessDragRegion(int height, int rightInset = 0, int leftInset = 0, int topInset = 0)
    {
        Log($".{nameof(SetLinuxChromelessDragRegion)}({height}, {rightInset}, {leftInset}, {topInset})");
        ThrowIfClosed();

        ArgumentOutOfRangeException.ThrowIfNegative(height);
        ArgumentOutOfRangeException.ThrowIfNegative(rightInset);
        ArgumentOutOfRangeException.ThrowIfNegative(leftInset);
        ArgumentOutOfRangeException.ThrowIfNegative(topInset);

        if (_nativeInstance == IntPtr.Zero)
        {
            LinuxChromelessSettings = LinuxChromelessSettings with
            {
                DragRegionHeight = height,
                DragRegionLeftInset = leftInset,
                DragRegionTopInset = topInset,
                DragRegionRightInset = rightInset
            };

            return this;
        }

        if (!Platform.IsLinux)
            return this;

        var dragRegion = height > 0
            ? new NativeLayoutRegion(
                width: 0,
                height: height,
                margin: new NativeThickness(leftInset, topInset, rightInset, 0),
                horizontalAlignment: HorizontalAlignment.Stretch,
                verticalAlignment: VerticalAlignment.Top)
            : default;

        bool result = Dispatcher.Invoke(static state =>
        {
            unsafe
            {
                return Photino_SetChromelessDragRegions(state.NativeInstance,
                    state.DragRegion.height > 0 ? &state.DragRegion : null, state.DragRegion.height > 0 ? 1 : 0,
                    null, 0);
            }
        }, (NativeInstance: _nativeInstance, DragRegion: dragRegion));
        Debug.Assert(result, "Failed to set Linux chromeless drag region.");

        return this;
    }

    /// <summary>
    /// Replaces the Linux-only native chromeless drag and no-drag regions.
    /// </summary>
    /// <param name="dragRegions">
    /// The regions that initiate native window dragging.
    /// </param>
    /// <param name="noDragRegions">
    /// The optional regions excluded from native window dragging.
    /// No-drag regions take precedence over drag regions.
    /// </param>
    /// <remarks>
    /// <para>
    /// Linux only. Ignored on Windows and macOS.
    /// </para>
    /// <para>
    /// Each call replaces all previously configured drag and no-drag regions.
    /// Region dimensions and margins are measured in logical pixels relative to the WebView client area.
    /// </para>
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="dragRegions"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window is not initialized or has already been closed.
    /// </exception>
    public PhotinoWindow SetLinuxChromelessDragRegions(IReadOnlyList<LayoutRegion> dragRegions, IReadOnlyList<LayoutRegion>? noDragRegions = null)
    {
        ArgumentNullException.ThrowIfNull(dragRegions);

        Log($".{nameof(SetLinuxChromelessDragRegions)}({dragRegions.Count}, {noDragRegions?.Count ?? 0})");
        ThrowIfClosedOrNotInitialized();

        if (!Platform.IsLinux)
            return this;

        var dragRegionCount = dragRegions.Count;
        var noDragRegionCount = noDragRegions?.Count ?? 0;

        var pool = ArrayPool<NativeLayoutRegion>.Shared;

        var nativeDragRegions = pool.Rent(dragRegionCount);
        var nativeNoDragRegions = pool.Rent(noDragRegionCount);

        try
        {
            for (var i = 0; i < dragRegionCount; i++)
                nativeDragRegions[i] = new NativeLayoutRegion(dragRegions[i]);

            for (var i = 0; i < noDragRegionCount; i++)
                nativeNoDragRegions[i] = new NativeLayoutRegion(noDragRegions![i]);

            bool result = Dispatcher.Invoke(static state =>
            {
                unsafe
                {
                    fixed (NativeLayoutRegion* dragRegionsPointer = state.DragRegions)
                    fixed (NativeLayoutRegion* noDragRegionsPointer = state.NoDragRegions)
                    {
                        return Photino_SetChromelessDragRegions(state.NativeInstance,
                            dragRegionsPointer, state.DragRegionCount,
                            noDragRegionsPointer, state.NoDragRegionCount);
                    }
                }
            }, (
                NativeInstance: _nativeInstance,
                DragRegions: nativeDragRegions,
                DragRegionCount: dragRegionCount,
                NoDragRegions: nativeNoDragRegions,
                NoDragRegionCount: noDragRegionCount));
            Debug.Assert(result, "Failed to set Linux chromeless drag regions.");
        }
        finally
        {
            pool.Return(nativeDragRegions);
            pool.Return(nativeNoDragRegions);
        }

        return this;
    }

    /// <summary>
    /// Sets the Linux-only native chromeless resize border thickness.
    /// </summary>
    /// <param name="thickness">
    /// Thickness, in logical pixels, of the native resize border measured from the WebView edges.
    /// Set to 0 to disable native Linux chromeless resize borders.
    /// </param>
    /// <remarks>
    /// Linux only. Ignored on Windows and macOS.
    /// </remarks>
    public PhotinoWindow SetLinuxChromelessResizeBorderThickness(int thickness)
    {
        Log($".{nameof(SetLinuxChromelessResizeBorderThickness)}({thickness})");
        ThrowIfClosed();

        ArgumentOutOfRangeException.ThrowIfNegative(thickness);

        if (_nativeInstance == IntPtr.Zero)
        {
            LinuxChromelessSettings = LinuxChromelessSettings with
            {
                ResizeBorderThickness = thickness
            };

            return this;
        }

        if (Platform.IsLinux)
        {
            bool result = Dispatcher.Invoke(static state => Photino_SetChromelessResizeBorderThickness(state.NativeInstance, state.Thickness),
                (NativeInstance: _nativeInstance, Thickness: thickness));
            Debug.Assert(result, "Failed to set Linux chromeless resize border thickness.");
        }

        return this;
    }

    /// <summary>
    /// Enables or disables native window transparency.
    /// </summary>
    /// <remarks>
    /// Transparency is most useful with a chromeless window and page content with an alpha-based background.
    /// </remarks>
    /// <param name="enabled">
    /// <see langword="true"/> to enable transparency; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetTransparent(bool enabled)
    {
        Log($".{nameof(SetTransparent)}({enabled})");
        Transparent = enabled;
        return this;
    }

    /// <summary>
    /// Starts an OS-level drag of the window from the current mouse position, as if
    /// the user had pressed on a native title bar.
    /// </summary>
    /// <remarks>
    /// Call this from a pointer-down handler on a custom title bar to make a
    /// chromeless window draggable.
    ///
    /// The mouse button must still be pressed when this is called; the drag follows
    /// the cursor until the button is released.
    ///
    /// Implemented on Windows and macOS.
    ///
    /// On Linux, this generic WebView-message entry point is a no-op because GTK and
    /// Wayland require the originating trusted native button event. For Linux
    /// chromeless windows, configure the native drag region through
    /// <see cref="SetLinuxChromelessDragRegion(int, int, int, int)"/>,
    /// <see cref="SetLinuxChromelessDragRegions(IReadOnlyList{LayoutRegion}, IReadOnlyList{LayoutRegion}?)"/>, or
    /// <see cref="LinuxChromelessSettings"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window is not initialized or has already been closed.
    /// </exception>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <seealso cref="BeginWindowResize(PhotinoWindowEdge)" />
    /// <seealso cref="SetChromeless(bool)" />
    /// <seealso cref="SetLinuxChromelessDragRegion(int, int, int, int)" />
    /// <seealso cref="SetLinuxChromelessDragRegions(IReadOnlyList{LayoutRegion}, IReadOnlyList{LayoutRegion}?)" />
    public PhotinoWindow BeginWindowDrag()
    {
        Log($".{nameof(BeginWindowDrag)}()");
        ThrowIfClosedOrNotInitialized();

        Dispatcher.Invoke(static nativeInstance => Photino_BeginWindowDrag(nativeInstance), _nativeInstance);

        return this;
    }

    /// <summary>
    /// Starts an OS-level resize of the window from the given edge or corner, as if
    /// the user had dragged that part of a native window border.
    /// </summary>
    /// <remarks>
    /// Call this from a pointer-down handler on a custom resize grip to make a
    /// chromeless window resizable.
    ///
    /// The mouse button must still be pressed when this is called; the resize follows
    /// the cursor until the button is released.
    ///
    /// Implemented on Windows and macOS.
    ///
    /// On Linux, this generic WebView-message entry point is a no-op because GTK and
    /// Wayland require the originating trusted native button event. For Linux
    /// chromeless windows, configure native resize borders through
    /// <see cref="SetLinuxChromelessResizeBorderThickness(int)"/> or
    /// <see cref="LinuxChromelessSettings"/>.
    ///
    /// If the window is not resizable, user-initiated resize is ignored. Programmatic
    /// size changes through window size APIs remain allowed.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window is not initialized or has already been closed.
    /// </exception>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="edge">The edge or corner to resize from.</param>
    /// <seealso cref="BeginWindowDrag()" />
    /// <seealso cref="SetChromeless(bool)" />
    /// <seealso cref="SetLinuxChromelessResizeBorderThickness(int)" />
    public PhotinoWindow BeginWindowResize(PhotinoWindowEdge edge)
    {
        Log($".{nameof(BeginWindowResize)}({edge})");
        ThrowIfClosedOrNotInitialized();

        if (!Enum.IsDefined(edge))
            throw new ArgumentOutOfRangeException(nameof(edge), edge, "Invalid window edge.");

        Dispatcher.Invoke(static state =>
        {
            Photino_BeginWindowResize(state.NativeInstance, state.Edge);
        }, (NativeInstance: _nativeInstance, Edge: edge));

        return this;
    }

    #endregion

    #region Browser content

    /// <summary>
    /// Loads the specified <see cref="Uri"/> into the browser control.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <remarks>
    /// If called before native window initialization, the URI is stored as startup content.
    /// Otherwise, the current browser content is navigated immediately.
    /// Runtime navigation requires an absolute URI.
    /// </remarks>
    /// <param name="uri">
    /// The URI to load. Relative URIs are allowed before native window initialization.
    /// Runtime navigation requires an absolute URI.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="uri"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the window is already initialized and <paramref name="uri"/> is not an absolute URI.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public PhotinoWindow Load(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (LogVerbosity > 1)
            Log($".{nameof(Load)}({uri})");
        else if (LogVerbosity == 1)
            Log($".{nameof(Load)}()");

        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            _startupParameters.Browser.StartUrl = uri.ToString();
            _startupParameters.Browser.StartString = null;
        }
        else
        {
            if (!uri.IsAbsoluteUri)
                throw new ArgumentException("Runtime navigation URI must be absolute.", nameof(uri));

            Dispatcher.Invoke(static state =>
            {
                Photino_NavigateToUrl(state.NativeInstance, state.Url);
            }, (NativeInstance: _nativeInstance, Url: uri.ToString()));
        }

        return this;
    }

    /// <summary>
    /// Loads the specified path, HTTP/HTTPS URL, file URI, or registered custom-scheme URI into the browser control.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <remarks>
    /// If called before native window initialization, the resolved content is used as startup content.
    /// Otherwise, the current browser content is navigated immediately.
    /// Relative paths are resolved first against the current working directory and then against
    /// <see cref="AppContext.BaseDirectory"/>.
    /// Registered custom-scheme URI strings, such as <c>app://index.html</c>, are loaded as URIs.
    /// </remarks>
    /// <param name="path">
    /// A local file path, relative file path, HTTP/HTTPS URL, file URI, or registered custom-scheme URI to load.
    /// </param>
    public PhotinoWindow Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (LogVerbosity > 1)
            Log($".{nameof(Load)}({path})");
        else if (LogVerbosity == 1)
            Log($".{nameof(Load)}()");

        ThrowIfClosed();

        // ––––––––––––––––––––––
        // SECURITY RISK!
        // This needs validation!
        // ––––––––––––––––––––––
        // Open a scheme string path
        if (path.Contains("://", StringComparison.Ordinal) &&
            Uri.TryCreate(path, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp ||
             uri.Scheme == Uri.UriSchemeHttps ||
             uri.Scheme == Uri.UriSchemeFile ||
             IsCustomSchemeRegistered(uri.Scheme)))
        {
            return Load(uri);
        }

        // Open a file resource string path
        string absolutePath = Path.GetFullPath(path);

        // For bundled app it can be necessary to consider
        // the app context base directory. Check there too.
        if (File.Exists(absolutePath) == false)
        {
            absolutePath = Path.Combine(AppContext.BaseDirectory, path);

            if (File.Exists(absolutePath) == false)
            {
                if (LogVerbosity > 1)
                    Log($" ** File \"{path}\" could not be found.");
                else if (LogVerbosity == 1)
                    Log(" ** File could not be found.");

                return this;
            }
        }

        return Load(new Uri(absolutePath, UriKind.Absolute));
    }

    /// <summary>
    /// Loads a raw string into the browser control.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <remarks>
    /// If called before native window initialization, the content is loaded on startup.
    /// Otherwise, the current browser content is navigated immediately.
    /// </remarks>
    /// <param name="content">Raw content (such as HTML)</param>
    public PhotinoWindow LoadString(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        switch (LogVerbosity)
        {
            case > 2:
            {
                var shortContent = content.Length > 50 ? string.Concat(content.AsSpan(0, 50), "...") : content;
                Log($".{nameof(LoadString)}({shortContent})");
                break;
            }
            case 2:
                Log($".{nameof(LoadString)}({content.Length} chars)");
                break;
            case 1:
                Log($".{nameof(LoadString)}()");
                break;
        }

        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
        {
            _startupParameters.Browser.StartString = content;
            _startupParameters.Browser.StartUrl = null;
        }
        else
        {
            Dispatcher.Invoke(static state =>
            {
                Photino_NavigateToString(state.NativeInstance, state.Content);
            }, (NativeInstance: _nativeInstance, Content: content));
        }

        return this;
    }

    #endregion

    #region Browser behavior

    /// <summary>
    /// When true, the user can access the browser control's context menu.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="enabled">Whether the context menu should be available</param>
    public PhotinoWindow SetContextMenuEnabled(bool enabled)
    {
        Log($".{nameof(SetContextMenuEnabled)}({enabled})");
        ContextMenuEnabled = enabled;
        return this;
    }

    /// <summary>
    /// When true, the user can zoom.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="enabled">Whether the zoom should be available</param>
    public PhotinoWindow SetZoomEnabled(bool enabled)
    {
        Log($".{nameof(SetZoomEnabled)}({enabled})");
        ZoomEnabled = enabled;
        return this;
    }

    /// <summary>
    /// When true, the user can access the browser control's developer tools.
    /// By default, this is set to true.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="enabled">Whether developer tools should be available</param>
    public PhotinoWindow SetDevToolsEnabled(bool enabled)
    {
        Log($".{nameof(SetDevToolsEnabled)}({enabled})");
        DevToolsEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Sets whether browser-specific accelerator keys are enabled.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. When disabled, WebView2 browser shortcuts such as Ctrl+F, Ctrl+P, Ctrl+R, F5, and F12 are disabled.
    /// Standard text-editing shortcuts remain enabled. Changing this setting after initialization reloads the current page.
    /// </remarks>
    /// <param name="enabled">Whether browser-specific accelerator keys should be enabled.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetBrowserAcceleratorKeysEnabled(bool enabled)
    {
        Log($".{nameof(SetBrowserAcceleratorKeysEnabled)}({enabled})");
        BrowserAcceleratorKeysEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Sets whether general form autofill is enabled.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. This setting is shared by WebView2 instances that use the same browser profile. Changes take effect immediately.
    /// </remarks>
    /// <param name="enabled">Whether general form autofill should be enabled.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetGeneralAutofillEnabled(bool enabled)
    {
        Log($".{nameof(SetGeneralAutofillEnabled)}({enabled})");
        GeneralAutofillEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Sets whether password autosave is enabled.
    /// By default, this is set to false.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. This setting is independent of <see cref="GeneralAutofillEnabled"/> and
    /// is shared by WebView2 instances that use the same browser profile. Changes take effect immediately.
    /// </remarks>
    /// <param name="enabled">Whether password autosave should be enabled.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetPasswordAutosaveEnabled(bool enabled)
    {
        Log($".{nameof(SetPasswordAutosaveEnabled)}({enabled})");
        PasswordAutosaveEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Sets whether Microsoft Defender SmartScreen reputation checking is required.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. This setting affects WebView2 instances that use the same user data folder and
    /// may be overridden by system policy. Changing this setting after initialization reloads the current page.
    /// </remarks>
    /// <param name="required">Whether Microsoft Defender SmartScreen reputation checking should be required.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetReputationCheckingRequired(bool required)
    {
        Log($".{nameof(SetReputationCheckingRequired)}({required})");
        ReputationCheckingRequired = required;
        return this;
    }

    /// <summary>
    /// Sets the native browser control <see cref="PhotinoWindow.Zoom"/>.
    /// Default is 100.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="zoom">Zoom level (in percent).</param>
    /// <example>100 = 100%, 50 = 50%</example>
    public PhotinoWindow SetZoom(int zoom)
    {
        Log($".{nameof(SetZoom)}({zoom})");
        Zoom = zoom;
        return this;
    }

    /// <summary>
    /// Sets whether the embedded WebView status bar is enabled.
    /// </summary>
    /// <remarks>
    /// On Windows, this controls the WebView2 status bar shown for link hover URLs
    /// and similar browser status text.
    /// On macOS and Linux, this option is stored but currently has no native effect.
    /// </remarks>
    /// <param name="enabled">
    /// <see langword="true"/> to enable the WebView status bar; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetStatusBarEnabled(bool enabled)
    {
        Log($".{nameof(SetStatusBarEnabled)}({enabled})");
        StatusBarEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Sets the browser control user agent at initialization.
    /// </summary>
    /// <param name="userAgent">
    /// The user agent string.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetUserAgent(string userAgent)
    {
        if (LogVerbosity > 1)
            Log($".{nameof(SetUserAgent)}({userAgent})");
        else if (LogVerbosity == 1)
            Log($".{nameof(SetUserAgent)}()");

        UserAgent = userAgent;
        return this;
    }

    /// <summary>
    /// Sets <see cref="PhotinoWindow.BrowserControlInitParameters"/> platform‑specific
    /// initialization parameters for the native browser control on startup.
    /// Default is none.
    /// </summary>
    /// <remarks>
    /// The value is passed to the native browser backend during initialization.
    /// Supported format and options are platform-specific.
    /// <para><b>Windows:</b> WebView2-specific arguments (space-separated).</para>
    /// <para>See:</para>
    /// <para>https://peter.sh/experiments/chromium-command-line-switches/</para>
    /// <para>https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2environmentoptions.additionalbrowserarguments</para>
    /// <para>https://www.chromium.org/developers/how-tos/run-chromium-with-flags/</para>
    ///
    /// <para><b>Linux:</b> WebKit2GTK-specific JSON settings.</para>
    /// <para>Example: <c>{ "set_enable_encrypted_media": true }</c></para>
    /// <para>See:</para>
    /// <para>https://webkitgtk.org/reference/webkit2gtk/2.5.1/WebKitSettings.html</para>
    /// <para>https://lazka.github.io/pgi-docs/WebKit2-4.0/classes/Settings.html</para>
    ///
    /// <para><b>macOS:</b> WebKit (WKWebView) JSON settings.</para>
    /// <para>Example: <c>{ "minimumFontSize": 8 }</c></para>
    /// <para>See:</para>
    /// <para>https://developer.apple.com/documentation/webkit/wkwebviewconfiguration</para>
    /// <para>https://developer.apple.com/documentation/webkit/wkpreferences</para>
    /// </remarks>
    /// <param name="parameters">Platform‑specific initialization string.</param>
    /// <returns>The current <see cref="PhotinoWindow"/> instance.</returns>
    public PhotinoWindow SetBrowserControlInitParameters(string parameters)
    {
        if (LogVerbosity > 1)
            Log($".{nameof(SetBrowserControlInitParameters)}({parameters})");
        else if (LogVerbosity == 1)
            Log($".{nameof(SetBrowserControlInitParameters)}()");

        BrowserControlInitParameters = parameters;
        return this;
    }

    #endregion

    #region Browser permissions / security

    /// <summary>
    /// Sets whether browser permission requests are granted automatically.
    /// </summary>
    /// <param name="grant">
    /// <see langword="true"/> to grant browser permission requests automatically; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetGrantBrowserPermissions(bool grant)
    {
        Log($".{nameof(SetGrantBrowserPermissions)}({grant})");
        GrantBrowserPermissions = grant;
        return this;
    }

    /// <summary>
    /// Enables or disables browser media autoplay at initialization.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    /// <param name="enable">
    /// <see langword="true"/> to enable media autoplay; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMediaAutoplayEnabled(bool enable)
    {
        Log($".{nameof(SetMediaAutoplayEnabled)}({enable})");
        MediaAutoplayEnabled = enable;
        return this;
    }

    /// <summary>
    /// Enables or disables browser file system access at initialization.
    /// </summary>
    /// <param name="enable">
    /// <see langword="true"/> to enable file system access; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetFileSystemAccessEnabled(bool enable)
    {
        Log($".{nameof(SetFileSystemAccessEnabled)}({enable})");
        FileSystemAccessEnabled = enable;
        return this;
    }

    /// <summary>
    /// Enables or disables browser web security at initialization.
    /// </summary>
    /// <param name="enable">
    /// <see langword="true"/> to enable web security; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetWebSecurityEnabled(bool enable)
    {
        Log($".{nameof(SetWebSecurityEnabled)}({enable})");
        WebSecurityEnabled = enable;
        return this;
    }

    /// <summary>
    /// Enables or disables JavaScript clipboard access at initialization.
    /// </summary>
    /// <param name="enable">
    /// <see langword="true"/> to enable JavaScript clipboard access; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetJavascriptClipboardAccessEnabled(bool enable)
    {
        Log($".{nameof(SetJavascriptClipboardAccessEnabled)}({enable})");
        JavascriptClipboardAccessEnabled = enable;
        return this;
    }

    /// <summary>
    /// Enables or disables browser media stream support at initialization.
    /// </summary>
    /// <param name="enable">
    /// <see langword="true"/> to enable media stream support; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetMediaStreamEnabled(bool enable)
    {
        Log($".{nameof(SetMediaStreamEnabled)}({enable})");
        MediaStreamEnabled = enable;
        return this;
    }

    /// <summary>
    /// Enables or disables ignoring browser certificate errors at initialization.
    /// </summary>
    /// <param name="enable">
    /// <see langword="true"/> to ignore certificate errors; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetIgnoreCertificateErrorsEnabled(bool enable)
    {
        Log($".{nameof(SetIgnoreCertificateErrorsEnabled)}({enable})");
        IgnoreCertificateErrorsEnabled = enable;
        return this;
    }

    #endregion

    #region Browser platform/features

    /// <summary>
    /// Enables or disables browser smooth scrolling at initialization.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    /// <param name="enable">
    /// <see langword="true"/> to enable smooth scrolling; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow SetSmoothScrollingEnabled(bool enable)
    {
        Log($".{nameof(SetSmoothScrollingEnabled)}({enable})");
        SmoothScrollingEnabled = enable;
        return this;
    }

    /// <summary>
    /// Sets the WebView user data folder used by the native browser control.
    /// </summary>
    /// <remarks>
    /// Windows only. The default value is the <c>%LOCALAPPDATA%\Photino</c> folder.
    /// Set the value to <see langword="null"/> to use the platform default WebView2 behavior.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="userDataFolder">Path to the WebView user data folder, or <see langword="null"/>.</param>
    public PhotinoWindow SetUserDataFolder(string? userDataFolder)
    {
        if (LogVerbosity > 1)
            Log($".{nameof(SetUserDataFolder)}({userDataFolder})");
        else if (LogVerbosity == 1)
            Log($".{nameof(SetUserDataFolder)}()");

        UserDataFolder = userDataFolder;
        return this;
    }

    /// <summary>
    /// Clears the autofill data in the browser control.
    /// </summary>
    /// <remarks>
    /// This method is only supported on the Windows platform.
    /// </remarks>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    public PhotinoWindow ClearBrowserAutoFill()
    {
        Log($".{nameof(ClearBrowserAutoFill)}()");
        ThrowIfClosedOrNotInitialized();

        if (Platform.IsWindows)
        {
            Dispatcher.Invoke(static nativeInstance => Photino_ClearBrowserAutoFill(nativeInstance), _nativeInstance);
        }
        else
        {
            Log($"{nameof(ClearBrowserAutoFill)} is only supported on the Windows platform");
        }

        return this;
    }

    #endregion

    #region Menu

    /// <summary>
    /// Sets the menu of the window. <see langword="null"/> makes the window use the application menu.
    /// </summary>
    /// <param name="menu">The menu to assign, or <see langword="null"/> to use the application menu.</param>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the tree is invalid, for example when an item identifier is missing or duplicated.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the native layer rejects the menu.
    /// </exception>
    public PhotinoWindow SetMenu(PhotinoMenu? menu)
    {
        Menu = menu;
        return this;
    }

    #endregion

    #region Diagnostics

    /// <summary>
    /// Sets the logging verbosity to standard output (Console/Terminal).
    /// 0 = Disabled
    /// 1 = Standard
    /// 2 = Verbose
    /// >2 = All Details
    /// Default is 1.
    /// </summary>
    /// <returns>
    /// Returns the current <see cref="PhotinoWindow"/> instance.
    /// </returns>
    /// <param name="verbosity">The logging verbosity level.</param>
    public PhotinoWindow SetLogVerbosity(int verbosity)
    {
        LogVerbosity = verbosity;
        if (verbosity > 0)
            Log($".{nameof(SetLogVerbosity)}({verbosity})");
        return this;
    }

    #endregion
}