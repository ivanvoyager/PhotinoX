namespace Photino.NET;

/// <summary>
/// Describes what a menu item is.
/// </summary>
public enum PhotinoMenuItemType
{
    /// <summary>The framework sends <see cref="PhotinoApplication.MenuItemInvoked"/> for the item.</summary>
    Command = 0,

    /// <summary>A separator line.</summary>
    Separator = 1,

    /// <summary>A submenu that contains other items.</summary>
    Submenu = 2,
}

/// <summary>
/// Describes what a menu item does.
/// </summary>
/// <remarks>
/// Roles are executed by the platform and do not raise <see cref="PhotinoApplication.MenuItemInvoked"/>.
/// Container roles mark a top-level submenu as the application, window or help menu.
/// <see cref="OpenDevTools"/> opens the platform developer tools and never closes them: the Windows
/// backend has no API to close them, so the role does not promise a toggle. It is created disabled
/// on macOS, where the Web Inspector cannot be opened programmatically.
/// </remarks>
public enum PhotinoMenuItemRole
{
    None = 0,

    About = 1,
    Quit = 2,
    Hide = 3,
    HideOthers = 4,
    ShowAll = 5,
    BringAllToFront = 6,

    Undo = 7,
    Redo = 8,
    Cut = 9,
    Copy = 10,
    Paste = 11,
    Delete = 12,
    SelectAll = 13,
    MinimizeWindow = 14,
    CloseWindow = 15,
    ToggleFullScreen = 16,

    // Framework

    Reload = 17,
    OpenDevTools = 18,
    ZoomIn = 19,
    ZoomOut = 20,
    ResetZoom = 21,
    MaximizeWindow = 22,
    GoBack = 23,
    GoForward = 24,

    // Container

    AppMenu = 100,
    WindowMenu = 101,
    HelpMenu = 102,
}

/// <summary>
/// Classification bits of a menu role returned by the native layer.
/// </summary>
[Flags]
internal enum PhotinoMenuItemRoleFlags : uint
{
    None = 0,
    Known = 1u << 0,
    Supported = 1u << 1,
    Container = 1u << 2,
    Framework = 1u << 3,
}

/// <summary>
/// Provides extension members for <see cref="PhotinoMenuItemRole"/>.
/// </summary>
public static class PhotinoMenuItemRoleExtensions
{
    extension(PhotinoMenuItemRole role)
    {
        /// <summary>
        /// Gets a value indicating whether the native library recognizes the role value.
        /// </summary>
        /// <remarks>
        /// All roles defined by the managed enum are known to the matching native version. A role from a newer
        /// wrapper or an invalid numeric value returns <see langword="false"/>.
        /// </remarks>
        public bool IsKnown => RoleSupportCache.HasFlag(role, PhotinoMenuItemRoleFlags.Known);

        /// <summary>
        /// Gets a value indicating whether the current platform can execute the role's action.
        /// </summary>
        /// <remarks>
        /// The answer comes from the native layer, so platform capabilities stay in one place. Container
        /// roles are not platform actions and return <see langword="true"/>; use the IsContainer property
        /// to classify them. Invalid role values return <see langword="false"/>.
        /// </remarks>
        public bool IsSupported => RoleSupportCache.HasFlag(role, PhotinoMenuItemRoleFlags.Supported);

        /// <summary>
        /// Gets a value indicating whether the role marks the top-level application, window or help menu container.
        /// </summary>
        /// <remarks>The classification comes from the native role metadata, loaded once per process.</remarks>
        public bool IsContainer => RoleSupportCache.HasFlag(role, PhotinoMenuItemRoleFlags.Container);

        /// <summary>
        /// Gets a value indicating whether PhotinoX executes the role itself instead of the platform.
        /// </summary>
        /// <remarks>The classification comes from the native role metadata, loaded once per process.</remarks>
        public bool IsFramework => RoleSupportCache.HasFlag(role, PhotinoMenuItemRoleFlags.Framework);
    }

    /// <summary>
    /// Loads role flags once on first use and keeps them in a compact lookup table indexed by role value.
    /// </summary>
    private static class RoleSupportCache
    {
        private static readonly PhotinoMenuItemRoleFlags[] RoleFlags;

        static RoleSupportCache()
        {
            var roles = Enum.GetValues<PhotinoMenuItemRole>();
            var rawFlags = new PhotinoMenuItemRoleFlags[roles.Length];
            var max = 0;

            foreach (var role in roles)
                max = Math.Max(max, (int)role);

            unsafe
            {
                fixed (PhotinoMenuItemRole* rolesPointer = roles)
                fixed (PhotinoMenuItemRoleFlags* flagsPointer = rawFlags)
                {
                    if (!NativeMethods.Photino_GetMenuItemRoleFlags(rolesPointer, roles.Length, flagsPointer))
                        throw new InvalidOperationException("The native menu role metadata query failed.");
                }
            }

            var flagsByRole = new PhotinoMenuItemRoleFlags[max + 1];

            for (var index = 0; index < roles.Length; index++)
                flagsByRole[(int)roles[index]] = rawFlags[index];

            RoleFlags = flagsByRole;
        }

        internal static bool HasFlag(PhotinoMenuItemRole role, PhotinoMenuItemRoleFlags flag)
        {
            var index = (int)role;
            return (uint)index < (uint)RoleFlags.Length && (RoleFlags[index] & flag) != 0;
        }
    }
}

/// <summary>
/// Modifier keys of a menu shortcut.
/// </summary>
/// <remarks>
/// <see cref="Primary"/> is the conventional command modifier: Command on macOS and Control on Windows and Linux.
/// <see cref="Meta"/> is the physical OS key: Command on macOS, the Windows key on Windows and Super on Linux;
/// it is not a synonym for <see cref="Primary"/>. Role default shortcuts use <see cref="Primary"/>.
/// </remarks>
[Flags]
public enum PhotinoMenuShortcutModifiers
{
    /// <summary>No modifier key.</summary>
    None = 0,

    /// <summary>The Control key.</summary>
    Control = 1 << 0,

    /// <summary>The Alt key.</summary>
    Alt = 1 << 1,

    /// <summary>The Shift key.</summary>
    Shift = 1 << 2,

    /// <summary>The physical OS key: Command on macOS, the Windows key on Windows, Super on Linux.</summary>
    Meta = 1 << 3,

    /// <summary>The conventional command modifier: Command on macOS, Control on Windows and Linux.</summary>
    Primary = 1 << 4,
}
