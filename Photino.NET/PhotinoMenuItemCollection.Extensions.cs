namespace Photino.NET;

/// <summary>
/// Provides extension members for <see cref="PhotinoMenuItemCollection"/>.
/// </summary>
public static class PhotinoMenuItemCollectionExtensions
{
    extension(PhotinoMenuItemCollection collection)
    {
        /// <summary>
        /// Links every item in this collection and its nested submenus to the applied menu.
        /// </summary>
        /// <param name="menu">Menu that owns the applied tree.</param>
        internal void LinkItems(PhotinoMenu menu)
        {
            foreach (var item in collection)
            {
                item.SetMenu(menu);

                if (item.HasItems)
                    item.Items.LinkItems(menu);
            }
        }

        /// <summary>
        /// Finds an item by its identifier in this collection and its nested submenus.
        /// </summary>
        /// <param name="id">Identifier of the item; an empty value means "not found".</param>
        /// <returns>The item, or <see langword="null"/> when no item with this identifier exists.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
        public PhotinoMenuItem? FindMenuItem(string id)
        {
            ArgumentNullException.ThrowIfNull(id);

            if (id.Length == 0)
                return null;

            foreach (var item in collection)
            {
                if (string.Equals(item.Id, id, StringComparison.Ordinal))
                    return item;

                if (item.HasItems)
                {
                    var nested = item.Items.FindMenuItem(id);
                    if (nested is not null)
                        return nested;
                }
            }

            return null;
        }

        /// <summary>
        /// Adds items to the collection.
        /// </summary>
        /// <param name="items">Items to add.</param>
        /// <returns>The same collection, to allow chaining.</returns>
        /// <exception cref="ArgumentNullException">An item is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">An item already belongs to a parent, or it is the owner itself.</exception>
        /// <exception cref="InvalidOperationException">The owner is not a submenu, or the collection is frozen.</exception>
        public PhotinoMenuItemCollection AddRange(params ReadOnlySpan<PhotinoMenuItem> items)
        {
            foreach (var item in items)
                collection.Add(item);

            return collection;
        }

        /// <summary>
        /// Adds a prepared item to the collection.
        /// </summary>
        /// <param name="item">Item to add.</param>
        /// <returns>The same collection, to allow chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">The item already belongs to a parent, or it is the owner itself.</exception>
        /// <exception cref="InvalidOperationException">The owner is not a submenu, or the collection is frozen.</exception>
        public PhotinoMenuItemCollection AddItem(PhotinoMenuItem item)
        {
            collection.Add(item);
            return collection;
        }

        /// <summary>
        /// Adds a command item to the collection.
        /// </summary>
        /// <param name="id">The unique identifier reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.</param>
        /// <param name="text">The title of the item.</param>
        /// <param name="role">An optional role; roles are executed by the platform.</param>
        /// <param name="shortcut">An optional keyboard shortcut.</param>
        /// <returns>The same collection, to allow chaining.</returns>
        /// <exception cref="ArgumentException">The item identifier or title is empty.</exception>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenuItemCollection AddCommand(string id, string text, PhotinoMenuItemRole role = PhotinoMenuItemRole.None, PhotinoMenuShortcut? shortcut = null)
        {
            collection.Add(PhotinoMenuItem.Command(id, text, role, shortcut));
            return collection;
        }

        /// <summary>
        /// Adds a submenu to the collection.
        /// </summary>
        /// <param name="submenu">Submenu item to add.</param>
        /// <returns>The same collection, to allow chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="submenu"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="submenu"/> is not a submenu or already belongs to a parent.</exception>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenuItemCollection AddSubmenu(PhotinoMenuItem submenu)
        {
            ArgumentNullException.ThrowIfNull(submenu);

            if (submenu.Type != PhotinoMenuItemType.Submenu)
                throw new ArgumentException("Only submenu items can be added as a submenu.", nameof(submenu));

            collection.Add(submenu);
            return collection;
        }

        /// <summary>
        /// Adds a separator to the collection.
        /// </summary>
        /// <returns>The same collection, to allow chaining.</returns>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenuItemCollection AddSeparator()
        {
            collection.Add(PhotinoMenuItem.Separator());
            return collection;
        }
    }
}
