namespace Photino.NET;

/// <summary>
/// Provides extension members for <see cref="PhotinoMenuItemCollection"/>.
/// </summary>
public static class PhotinoMenuItemCollectionExtensions
{
    extension(PhotinoMenuItemCollection items)
    {
        /// <summary>
        /// Links every item in this collection and its nested submenus to the applied menu.
        /// </summary>
        /// <param name="menu">Menu that owns the applied tree.</param>
        internal void LinkItems(PhotinoMenu menu)
        {
            foreach (var item in items)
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

            foreach (var item in items)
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
    }
}
