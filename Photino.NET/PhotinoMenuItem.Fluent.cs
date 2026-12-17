namespace Photino.NET;
partial class PhotinoMenuItem
{
    /// <summary>
    /// Sets the title of the item.
    /// </summary>
    /// <param name="text">The new title.</param>
    /// <returns>The current <see cref="PhotinoMenuItem"/> instance.</returns>
    /// <exception cref="ArgumentException">The title is empty.</exception>
    /// <exception cref="InvalidOperationException">The item is a separator or a container role.</exception>
    public PhotinoMenuItem SetText(string text)
    {
        Text = text;
        return this;
    }

    /// <summary>
    /// Sets a value indicating whether the item is enabled.
    /// </summary>
    /// <param name="enabled">Whether the item is enabled.</param>
    /// <returns>The current <see cref="PhotinoMenuItem"/> instance.</returns>
    /// <exception cref="InvalidOperationException">
    /// The item is a container role, or on macOS its state belongs to the responder chain.
    /// </exception>
    public PhotinoMenuItem SetEnabled(bool enabled)
    {
        Enabled = enabled;
        return this;
    }

    /// <summary>
    /// Sets a value indicating whether the item is checked.
    /// </summary>
    /// <param name="isChecked">Whether the item is checked.</param>
    /// <returns>The current <see cref="PhotinoMenuItem"/> instance.</returns>
    /// <exception cref="InvalidOperationException">The item is a container role.</exception>
    public PhotinoMenuItem SetChecked(bool isChecked)
    {
        Checked = isChecked;
        return this;
    }

    /// <summary>
    /// Sets the keyboard shortcut of the item.
    /// </summary>
    /// <param name="shortcut">The keyboard shortcut, or <see langword="null"/> to use the role's conventional shortcut.</param>
    /// <returns>The current <see cref="PhotinoMenuItem"/> instance.</returns>
    /// <exception cref="InvalidOperationException">The item belongs to an applied menu.</exception>
    public PhotinoMenuItem SetShortcut(PhotinoMenuShortcut? shortcut)
    {
        Shortcut = shortcut;
        return this;
    }
}
