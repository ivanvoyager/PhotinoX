namespace Photino.NET;

/// <summary>
/// The exception thrown when a JavaScript call made through <see cref="PhotinoWindow.ExecuteScriptAsync"/>
/// fails with a JavaScript exception.
/// </summary>
/// <remarks>
/// <para><see cref="Exception.Message"/> always carries the engine's message. The other members are optional because
/// engines report different amounts of detail: WebKit and WebKitGTK expose only a message, while WebView2 also reports
/// the error name, line and column and its raw payload.</para>
/// <para>When the engine cannot represent the JavaScript result at all (a DOM node, a function or a promise),
/// <see cref="NotSupportedException"/> is thrown instead of this exception.</para>
/// </remarks>
public sealed class PhotinoScriptException : Exception
{
    internal PhotinoScriptException(string message, string? name, int? lineNumber, int? columnNumber, string? detailJson)
        : base(message)
    {
        Name = string.IsNullOrEmpty(name) ? null : name;
        LineNumber = lineNumber;
        ColumnNumber = columnNumber;
        DetailJson = string.IsNullOrEmpty(detailJson) ? null : detailJson;
    }

    /// <summary>
    /// Gets the JavaScript error name reported by the engine, or <see langword="null"/> when the engine did not
    /// provide one (for example when a non-error value was thrown).
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Gets the source line reported by the engine, or <see langword="null"/> when it is unknown.
    /// </summary>
    public int? LineNumber { get; }

    /// <summary>
    /// Gets the source column reported by the engine, or <see langword="null"/> when it is unknown.
    /// </summary>
    public int? ColumnNumber { get; }

    /// <summary>
    /// Gets the raw engine detail payload (for example the WebView2 exception JSON), or <see langword="null"/> when
    /// there is none.
    /// </summary>
    public string? DetailJson { get; }
}
