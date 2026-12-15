using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Photino.NET;

/// <summary>
/// A native menu tree.
/// </summary>
/// <remarks>
/// The same tree can be assigned to <see cref="PhotinoApplication.MainMenu"/> and to
/// <see cref="PhotinoWindow.Menu"/>. Item identifiers must be unique within one tree and are
/// reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.
/// </remarks>
public sealed class PhotinoMenu
{
    private readonly PhotinoMenuItemCollection _items = new(null);

    /// <summary>
    /// Maps the numeric command identifier assigned by the serializer back to the item, for the applied tree;
    /// <see langword="null"/> until the menu is applied. Assigned once: a frozen tree keeps the same identifiers.
    /// </summary>
    private Dictionary<int, PhotinoMenuItem>? _commandIds;

    /// <summary>
    /// Hosts this tree is applied to: zero for the application menu, otherwise the native window handle. One tree can
    /// be shown by several hosts, and a state change is broadcast to every one of them.
    /// </summary>
    private readonly List<IntPtr> _hosts = [];

    /// <summary>
    /// Dispatcher captured at the first application; once the menu is applied it stays bound to that application's
    /// dispatcher even if <see cref="PhotinoApplication.Current"/> is reset later.
    /// </summary>
    private PhotinoDispatcher? _dispatcher;

    /// <summary>
    /// Gets the top-level items of the menu.
    /// </summary>
    public PhotinoMenuItemCollection Items => _items;

    /// <summary>
    /// Gets the generation of the tree, or 0 when the tree has not been applied yet. Identifiers of one tree stay the
    /// same across repeated applications; a different tree gets a different generation.
    /// </summary>
    internal int Generation { get; private set; }

    /// <summary>
    /// Gets the dispatcher item mutators marshal to: the application dispatcher captured at the first application.
    /// </summary>
    internal PhotinoDispatcher Dispatcher => _dispatcher ?? PhotinoApplication.Current.Dispatcher;

    /// <summary>
    /// Gets a value indicating whether the tree is applied to at least one host.
    /// </summary>
    internal bool HasHosts => _hosts.Count > 0;

    /// <summary>
    /// Records the generation assigned to this tree at its first application.
    /// </summary>
    internal void SetGeneration(int generation)
    {
        Debug.Assert(generation is > 0 and <= PhotinoMenuSerializer.GenerationCount, "Generation must be in 1..15.");
        Debug.Assert(Generation == 0, "Generation is assigned once, at the first application.");
        ArgumentOutOfRangeException.ThrowIfLessThan(generation, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(generation, PhotinoMenuSerializer.GenerationCount);
        if (Generation != 0)
            throw new InvalidOperationException("Generation is assigned once, at the first application.");
        Generation = generation;
    }

    /// <summary>
    /// Throws when the tree is structurally invalid; native memory is not touched.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The tree violates the menu contract, for example a duplicated identifier or a shortcut on a submenu.
    /// </exception>
    public void Validate() => PhotinoMenuSerializer.Validate(this);

    /// <summary>
    /// Resolves the command identifier reported by the native side to the item of the applied tree.
    /// </summary>
    /// <param name="commandId">Identifier reported when the command was invoked.</param>
    /// <param name="item">Item that carried the identifier, or <see langword="null"/> when it is unknown.</param>
    /// <returns><see langword="true"/> when the identifier belongs to the last applied tree.</returns>
    internal bool TryGetMenuItem(int commandId, out PhotinoMenuItem? item)
    {
        if (_commandIds is not null && _commandIds.TryGetValue(commandId, out var found))
        {
            item = found;
            return true;
        }

        item = null;
        return false;
    }

    /// <summary>
    /// Adds a host: <see cref="IntPtr.Zero"/> for the application menu, otherwise the native window handle.
    /// </summary>
    internal void AddHost(IntPtr host)
    {
        if (!_hosts.Contains(host))
            _hosts.Add(host);
    }

    /// <summary>
    /// Removes a host from the tree.
    /// </summary>
    internal void RemoveHost(IntPtr host) => _hosts.Remove(host);

    /// <summary>
    /// Marks the tree as applied: captures the dispatcher, freezes its structure, links every item to this menu and
    /// records the command map produced by the application.
    /// </summary>
    /// <param name="commandIds">Command map to keep; assigned once, because the frozen tree keeps the same identifiers.</param>
    internal void MarkApplied(Dictionary<int, PhotinoMenuItem>? commandIds)
    {
        _dispatcher ??= PhotinoApplication.Current.Dispatcher;
        _commandIds ??= commandIds;
        _items.Freeze();
        _items.LinkItems(this);
    }

    /// <summary>
    /// Changes the enabled state in every host and updates the model after the native side accepts it.
    /// </summary>
    internal void ApplyEnabled(PhotinoMenuItem item, bool value)
    {
        foreach (var host in _hosts)
        {
            bool accepted = NativeMethods.Photino_SetMenuItemEnabled(host, item.CommandId, value);

            if (!accepted)
                ThrowMenuItemStateRejected(item, "enabled state");
        }
    }

    /// <summary>
    /// Changes the checked state in every host and updates the model after the native side accepts it.
    /// </summary>
    internal void ApplyChecked(PhotinoMenuItem item, bool value)
    {
        foreach (var host in _hosts)
        {
            bool accepted = NativeMethods.Photino_SetMenuItemChecked(host, item.CommandId, value);

            if (!accepted)
                ThrowMenuItemStateRejected(item, "checked state");
        }
    }

    /// <summary>
    /// Changes the text in every host and updates the model after the native side accepts it.
    /// </summary>
    internal void ApplyText(PhotinoMenuItem item, string value)
    {
        foreach (var host in _hosts)
        {
            bool accepted = NativeMethods.Photino_SetMenuItemText(host, item.CommandId, value);

            if (!accepted)
                ThrowMenuItemStateRejected(item, "text");
        }
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowMenuItemStateRejected(PhotinoMenuItem item, string state)
    {
        throw new InvalidOperationException($"The native layer refused the {state} of the item '{item.Id}'.");
    }
}
