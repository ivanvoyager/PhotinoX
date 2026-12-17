using System.Diagnostics.CodeAnalysis;

namespace Photino.NET;

/// <summary>
/// Provides extension members for <see cref="PhotinoMenu"/>.
/// </summary>
public static class PhotinoMenuExtensions
{
    extension(PhotinoMenu menu)
    {
        /// <summary>
        /// Finds an item by its identifier on any tree, applied or not.
        /// </summary>
        /// <param name="id">Identifier of the item; an empty value means "not found".</param>
        /// <returns>The item, or <see langword="null"/> when no item with this identifier exists.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
        public PhotinoMenuItem? FindMenuItem(string id) => menu.Items.FindMenuItem(id);

        /// <summary>
        /// Finds an item by its identifier on any tree, applied or not.
        /// </summary>
        /// <param name="id">Identifier of the item; an empty value means "not found".</param>
        /// <param name="item">The item, or <see langword="null"/> when no item with this identifier exists.</param>
        /// <returns><see langword="true"/> when the item exists.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
        public bool TryGetMenuItem(string id, [NotNullWhen(true)] out PhotinoMenuItem? item)
        {
            item = menu.Items.FindMenuItem(id);
            return item is not null;
        }

        /// <summary>
        /// Adds items to the menu.
        /// </summary>
        /// <param name="items">Items to add.</param>
        /// <returns>The menu, to allow chaining.</returns>
        /// <exception cref="ArgumentNullException">An item is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">An item already belongs to a parent.</exception>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenu AddRange(params ReadOnlySpan<PhotinoMenuItem> items)
        {
            menu.Items.AddRange(items);
            return menu;
        }

        /// <summary>
        /// Adds a prepared item to the menu.
        /// </summary>
        /// <param name="item">Item to add.</param>
        /// <returns>The menu, to allow chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">The item already belongs to a parent.</exception>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenu AddItem(PhotinoMenuItem item)
        {
            menu.Items.Add(item);
            return menu;
        }

        /// <summary>
        /// Adds a command item to the menu.
        /// </summary>
        /// <param name="id">The unique identifier reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.</param>
        /// <param name="text">The title of the item.</param>
        /// <param name="role">An optional role; roles are executed by the platform.</param>
        /// <param name="shortcut">An optional keyboard shortcut.</param>
        /// <returns>The menu, to allow chaining.</returns>
        /// <exception cref="ArgumentException">The item identifier or title is empty.</exception>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenu AddCommand(string id, string text, PhotinoMenuItemRole role = PhotinoMenuItemRole.None, PhotinoMenuShortcut? shortcut = null)
        {
            menu.Items.Add(PhotinoMenuItem.Command(id, text, role, shortcut));
            return menu;
        }

        /// <summary>
        /// Adds a submenu to the menu.
        /// </summary>
        /// <param name="submenu">Submenu item to add.</param>
        /// <returns>The menu, to allow chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="submenu"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="submenu"/> is not a submenu or already belongs to a parent.</exception>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenu AddSubmenu(PhotinoMenuItem submenu)
        {
            ArgumentNullException.ThrowIfNull(submenu);

            if (submenu.Type != PhotinoMenuItemType.Submenu)
                throw new ArgumentException("Only submenu items can be added as a submenu.", nameof(submenu));

            menu.Items.Add(submenu);
            return menu;
        }

        /// <summary>
        /// Adds a separator to the menu.
        /// </summary>
        /// <returns>The menu, to allow chaining.</returns>
        /// <exception cref="InvalidOperationException">The menu structure is frozen and cannot be changed.</exception>
        public PhotinoMenu AddSeparator()
        {
            menu.Items.Add(PhotinoMenuItem.Separator());
            return menu;
        }
    }
}
