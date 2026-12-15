using System.Collections;

namespace Photino.NET;

/// <summary>
/// The child items of one menu node, or the top-level items of a <see cref="PhotinoMenu"/>.
/// </summary>
/// <remarks>
/// The collection owns its items: an item belongs to exactly one parent, so a subtree cannot be placed
/// twice and an item cannot contain itself. Both are rejected here, at the call site, instead of failing
/// later while the tree is serialized. Only a submenu accepts children; the top-level collection of a
/// menu has no type restriction.
/// Mutations stay enabled while the tree is being built. <see cref="Freeze"/> fixes the structure; after
/// that the collection rejects changes, while the item values such as <see cref="PhotinoMenuItem.Enabled"/>
/// stay editable.
/// </remarks>
public sealed class PhotinoMenuItemCollection : IReadOnlyList<PhotinoMenuItem>
{
    private readonly PhotinoMenuItem? _owner;
    private readonly List<PhotinoMenuItem> _items = [];

    internal PhotinoMenuItemCollection(PhotinoMenuItem? owner) => _owner = owner;

    /// <inheritdoc />
    public int Count => _items.Count;

    /// <summary>
    /// Gets a value indicating whether the structure is frozen.
    /// </summary>
    /// <remarks>
    /// A frozen collection rejects <see cref="Add"/>, <see cref="Insert"/>, <see cref="Remove"/>,
    /// <see cref="RemoveAt"/> and <see cref="Clear"/>; the items themselves keep their editable values.
    /// </remarks>
    public bool IsFrozen { get; private set; }

    /// <summary>
    /// Gets the child at the given position.
    /// </summary>
    /// <param name="index">Zero-based position of the child.</param>
    public PhotinoMenuItem this[int index] => _items[index];

    /// <summary>
    /// Adds an item to the end of the collection.
    /// </summary>
    /// <param name="item">Item to add; it must not belong to another parent.</param>
    /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The item already belongs to a parent, or it is the owner itself.</exception>
    /// <exception cref="InvalidOperationException">The owner is not a submenu, or the collection is frozen.</exception>
    public void Add(PhotinoMenuItem item) => Insert(_items.Count, item);

    /// <summary>
    /// Inserts an item at the given position.
    /// </summary>
    /// <param name="index">Zero-based position to insert at.</param>
    /// <param name="item">Item to insert; it must not belong to another parent.</param>
    /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the valid range.</exception>
    /// <exception cref="ArgumentException">The item already belongs to a parent, or it is the owner itself.</exception>
    /// <exception cref="InvalidOperationException">The owner is not a submenu, or the collection is frozen.</exception>
    public void Insert(int index, PhotinoMenuItem item)
    {
        ThrowIfFrozen();
        Validate(item);

        item.Attach();
        _items.Insert(index, item);
    }

    /// <summary>
    /// Removes the given item from the collection.
    /// </summary>
    /// <param name="item">Item to remove.</param>
    /// <returns><see langword="true"/> when the item was found and removed.</returns>
    /// <exception cref="InvalidOperationException">The collection is frozen.</exception>
    public bool Remove(PhotinoMenuItem item)
    {
        ThrowIfFrozen();

        if (!_items.Remove(item))
            return false;

        item.Detach();
        return true;
    }

    /// <summary>
    /// Removes the child at the given position.
    /// </summary>
    /// <param name="index">Zero-based position of the child.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the valid range.</exception>
    /// <exception cref="InvalidOperationException">The collection is frozen.</exception>
    public void RemoveAt(int index)
    {
        ThrowIfFrozen();

        _items[index].Detach();
        _items.RemoveAt(index);
    }

    /// <summary>
    /// Removes every child of the collection.
    /// </summary>
    /// <exception cref="InvalidOperationException">The collection is frozen.</exception>
    public void Clear()
    {
        ThrowIfFrozen();

        foreach (var item in _items)
            item.Detach();

        _items.Clear();
    }

    /// <summary>
    /// Determines whether the collection contains the given item.
    /// </summary>
    /// <param name="item">Item to look for.</param>
    public bool Contains(PhotinoMenuItem item) => _items.Contains(item);

    /// <summary>
    /// Returns the position of the given item.
    /// </summary>
    /// <param name="item">Item to look for.</param>
    /// <returns>The zero-based position, or -1 when the item is not part of the collection.</returns>
    public int IndexOf(PhotinoMenuItem item) => _items.IndexOf(item);

    /// <summary>
    /// Prevents further structural changes to this collection and to every nested one.
    /// </summary>
    /// <remarks>
    /// Freezing is idempotent: calling it again does nothing. Item values such as
    /// <see cref="PhotinoMenuItem.Enabled"/> and <see cref="PhotinoMenuItem.Checked"/> are not affected;
    /// <see cref="PhotinoMenuItem.Shortcut"/> belongs to the structure and is fixed when the menu is applied.
    /// </remarks>
    public void Freeze()
    {
        if (IsFrozen)
            return;

        IsFrozen = true;

        foreach (var item in _items)
            item.FreezeChildren();
    }

    /// <summary>
    /// Returns an enumerator over the children in their current order.
    /// </summary>
    /// <returns>
    /// The enumerator of the underlying list. It is invalidated by any change to the collection, and the concrete
    /// type keeps <c>foreach</c> free of boxing.
    /// </returns>
    public List<PhotinoMenuItem>.Enumerator GetEnumerator() => _items.GetEnumerator();

    IEnumerator<PhotinoMenuItem> IEnumerable<PhotinoMenuItem>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void ThrowIfFrozen()
    {
        if (IsFrozen)
            throw new InvalidOperationException("The menu structure is frozen and cannot be changed.");
    }

    private void Validate(PhotinoMenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_owner is not null && _owner.Type != PhotinoMenuItemType.Submenu)
            throw new InvalidOperationException("Only a submenu item can have child items.");

        if (ReferenceEquals(item, _owner))
            throw new ArgumentException("A menu item cannot contain itself.", nameof(item));

        if (item.IsAttached)
            throw new ArgumentException("The menu item already belongs to a parent.", nameof(item));
    }
}
