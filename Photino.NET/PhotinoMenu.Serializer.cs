using System.Runtime.InteropServices;

namespace Photino.NET;

/// <summary>
/// Turns a managed menu tree into the flat native array and back-references command identifiers.
/// </summary>
internal static class PhotinoMenuSerializer
{
    /// <summary>
    /// Native array of the flat menu tree together with the identifiers assigned to its commands.
    /// </summary>
    /// <param name="items">Unmanaged block with <c>count</c> native items, or <see cref="IntPtr.Zero"/> for an empty menu.</param>
    /// <param name="count">Number of items in <paramref name="items"/>.</param>
    /// <param name="commandIds">Map from the command identifier to the item that received it; <see langword="null"/> when there is nothing to report.</param>
    /// <param name="strings">Copied UTF-8 strings that back the string pointers of the items; empty for an empty result.</param>
    internal readonly ref struct SerializedMenu(IntPtr items, int count, Dictionary<int, PhotinoMenuItem>? commandIds, IReadOnlyList<IntPtr> strings)
    {
        internal IntPtr Items { get; } = items;
        internal int Count { get; } = count;
        internal Dictionary<int, PhotinoMenuItem>? CommandIds { get; } = commandIds;

        /// <summary>
        /// Frees the item block and every copied string, so it must run exactly once, at the exit of the enclosing <c>using</c>.
        /// </summary>
        public void Dispose() => ReleaseAllocations(Items, strings);
    }

    /// <summary>
    /// One entry of the flattened menu tree: the source item, the position of its parent and the assigned command identifier.
    /// </summary>
    private readonly record struct MenuNode(PhotinoMenuItem Item, int ParentIndex, int CommandId);

    /// <summary>
    /// Hands out command identifiers in flattening order and, only when the menu is really serialized, records
    /// which item each identifier belongs to. Validation passes <see langword="null"/> and pays for a counter only.
    /// </summary>
    /// <param name="commandIds">Map to fill, or <see langword="null"/> when only validation runs.</param>
    private ref struct CommandIdGenerator(Dictionary<int, PhotinoMenuItem>? commandIds)
    {
        /// <summary>Number of identifiers handed out so far.</summary>
        internal int Count { get; private set; }

        /// <summary>Filled map, or <see langword="null"/> when only validation runs.</summary>
        internal readonly Dictionary<int, PhotinoMenuItem>? CommandIds => commandIds;

        /// <summary>
        /// Returns the next identifier and, when a map is present, records the item under it.
        /// </summary>
        /// <param name="item">Item that receives the new command identifier.</param>
        internal int Next(PhotinoMenuItem item)
        {
            Count++;

            commandIds?.Add(Count, item);

            return Count;
        }
    }

    /// <summary>
    /// Validates the tree without touching native memory; an invalid tree throws before any menu change.
    /// </summary>
    /// <param name="menu">Menu to validate; <see langword="null"/> is valid and means no menu.</param>
    /// <exception cref="ArgumentException">The tree is structurally invalid.</exception>
    internal static void Validate(PhotinoMenu? menu) => _ = Create(menu, allocate: false);

    /// <summary>
    /// Validates the tree and allocates the native array for it.
    /// </summary>
    /// <param name="menu">Menu to serialize; <see langword="null"/> removes the menu.</param>
    /// <returns>The native array and the command map; the caller must dispose the result.</returns>
    /// <exception cref="ArgumentException">The tree is structurally invalid.</exception>
    internal static SerializedMenu Serialize(PhotinoMenu? menu) => Create(menu, allocate: true);

    /// <summary>
    /// Flattens the tree in preorder and, when <paramref name="allocate"/> is set, fills the native array.
    /// </summary>
    /// <param name="menu">Menu to process; <see langword="null"/> produces an empty result.</param>
    /// <param name="allocate"><see langword="true"/> to allocate and fill the unmanaged block; <see langword="false"/> to validate only.</param>
    /// <returns>The populated result, or an empty one when only validation was requested or the menu has no items.</returns>
    /// <exception cref="ArgumentException">The tree is structurally invalid.</exception>
    private static unsafe SerializedMenu Create(PhotinoMenu? menu, bool allocate)
    {
        // An absent or empty menu needs no collections at all: nothing to flatten, no identifiers to
        // check and no command identifiers to report.
        if (menu is null || menu.Items.Count == 0)
            return new SerializedMenu(IntPtr.Zero, 0, null, []);

        var nodes = new List<MenuNode>(menu.Items.Count);
        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<PhotinoMenuItem>(ReferenceEqualityComparer.Instance);
        var commandIds = new CommandIdGenerator(allocate ? new Dictionary<int, PhotinoMenuItem>() : null);

        AddItems(menu.Items, parentIndex: -1, nodes, identifiers, visited, ref commandIds);

        if (!allocate)
            return new SerializedMenu(IntPtr.Zero, 0, null, []);

        var size = Marshal.SizeOf<PhotinoMenuItemNativeParameters>();
        var items = Marshal.AllocCoTaskMem(size * nodes.Count);
        var strings = new List<IntPtr>(nodes.Count * 2);

        // The block holds exactly count elements of the same sequential, blittable type, so it is written
        // as a span of that type instead of paying for a marshaller call per item.
        var slots = new Span<PhotinoMenuItemNativeParameters>((void*)items, nodes.Count);

        try
        {
            for (int index = 0; index < nodes.Count; index++)
            {
                var node = nodes[index];
                var item = node.Item;
                var separator = item.Type == PhotinoMenuItemType.Separator;

                var parameters = new PhotinoMenuItemNativeParameters
                {
                    Size = size,
                    AbiVersion = PhotinoMenuItemNativeParameters.NativeAbiVersion,
                    CommandId = node.CommandId,
                    ParentIndex = node.ParentIndex,
                    Id = separator ? IntPtr.Zero : CopyUtf8(item.Id, strings),
                    Text = separator ? IntPtr.Zero : CopyUtf8(item.Text!, strings),
                    ShortcutKey = item.Shortcut is { } shortcut ? CopyUtf8(shortcut.Key, strings) : IntPtr.Zero,
                    ShortcutModifiers = item.Shortcut?.Modifiers ?? PhotinoMenuShortcutModifiers.None,
                    Type = item.Type,
                    Role = item.Role,
                    Enabled = item.Enabled ? (byte)1 : (byte)0,
                    Checked = item.Checked ? (byte)1 : (byte)0
                };

                slots[index] = parameters;
            }
        }
        catch
        {
            ReleaseAllocations(items, strings);
            throw;
        }

        return new SerializedMenu(items, nodes.Count, commandIds.CommandIds, strings);
    }

    /// <summary>
    /// Appends the items to the flat list: assigns command identifiers, rejects structurally invalid trees and
    /// recurses into submenus, so a parent always precedes its children.
    /// </summary>
    /// <param name="items">Siblings to append, in display order.</param>
    /// <param name="parentIndex">Index of the parent node, or -1 for the top level.</param>
    /// <param name="nodes">Flat list accumulated so far; new nodes are appended to it.</param>
    /// <param name="identifiers">Identifiers already used, checked for uniqueness across the whole tree.</param>
    /// <param name="visited">Items already flattened, so a cycle or a reused item is rejected instead of recursing forever.</param>
    /// <param name="commandIds">Identifier generator; records the item only when a map is present.</param>
    /// <exception cref="ArgumentNullException">The collection contains a <see langword="null"/> item.</exception>
    /// <exception cref="ArgumentException">
    /// An item violates the menu contract, for example a duplicated identifier, an item that appears twice in the
    /// tree or a shortcut on a submenu.
    /// </exception>
    private static void AddItems(
        IEnumerable<PhotinoMenuItem> items,
        int parentIndex,
        List<MenuNode> nodes,
        HashSet<string> identifiers,
        HashSet<PhotinoMenuItem> visited,
        ref CommandIdGenerator commandIds)
    {
        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (!visited.Add(item))
                throw new ArgumentException($"The menu item '{(item.Id.Length == 0 ? "<separator>" : item.Id)}' appears more than once in the tree.", nameof(items));

            if (item.Type == PhotinoMenuItemType.Separator)
            {
                if (item.Role != PhotinoMenuItemRole.None)
                    throw new ArgumentException("A separator cannot have a role.", nameof(items));

                if (item.Shortcut is not null)
                    throw new ArgumentException("A separator cannot have a shortcut.", nameof(items));

                nodes.Add(new MenuNode(item, parentIndex, 0));
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Id))
                throw new ArgumentException("Every menu item except a separator requires an identifier.", nameof(items));

            if (!identifiers.Add(item.Id))
                throw new ArgumentException($"The menu item identifier '{item.Id}' is used more than once.", nameof(items));

            if (string.IsNullOrWhiteSpace(item.Text))
                throw new ArgumentException($"The menu item '{item.Id}' requires a title.", nameof(items));

            var container = item.Role is PhotinoMenuItemRole.AppMenu or PhotinoMenuItemRole.WindowMenu or PhotinoMenuItemRole.HelpMenu;

            if (container)
            {
                if (item.Type != PhotinoMenuItemType.Submenu || parentIndex != -1)
                    throw new ArgumentException($"The container role of '{item.Id}' requires a top-level submenu.", nameof(items));
            }
            else if (item.Type == PhotinoMenuItemType.Submenu)
            {
                if (item.Shortcut is not null)
                    throw new ArgumentException($"The submenu '{item.Id}' cannot have a shortcut.", nameof(items));
            }
            else if (item.Shortcut is { } shortcut)
            {
                if (string.IsNullOrWhiteSpace(shortcut.Key))
                    throw new ArgumentException($"The shortcut of '{item.Id}' requires a key.", nameof(items));
            }

            if (commandIds.Count >= ushort.MaxValue)
                throw new ArgumentException("The menu contains too many items.", nameof(items));

            nodes.Add(new MenuNode(item, parentIndex, commandIds.Next(item)));

            if (item.HasItems)
                AddItems(item.Items, nodes.Count - 1, nodes, identifiers, visited, ref commandIds);
        }
    }

    /// <summary>
    /// Copies the string to unmanaged UTF-8 memory and records the allocation, so <see cref="ReleaseAllocations"/> can free it.
    /// </summary>
    /// <param name="value">String to copy.</param>
    /// <param name="strings">Allocations made so far, extended with the new pointer.</param>
    /// <returns>Pointer to the null-terminated UTF-8 copy.</returns>
    private static IntPtr CopyUtf8(string value, List<IntPtr> strings)
    {
        var pointer = Marshal.StringToCoTaskMemUTF8(value);
        strings.Add(pointer);
        return pointer;
    }

    /// <summary>
    /// Frees the item block and every copied string with the allocator that produced them.
    /// </summary>
    /// <param name="items">Item block to free; <see cref="IntPtr.Zero"/> is ignored.</param>
    /// <param name="strings">Copied strings to free.</param>
    private static void ReleaseAllocations(IntPtr items, IReadOnlyList<IntPtr> strings)
    {
        if (items != IntPtr.Zero)
            Marshal.FreeCoTaskMem(items);

        foreach (var value in strings)
            Marshal.FreeCoTaskMem(value);
    }
}
