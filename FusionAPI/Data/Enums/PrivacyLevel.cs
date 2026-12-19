using System.ComponentModel;

namespace FusionAPI.Data.Enums
{
    /// <summary>
    /// The permission level of a user in a lobby
    /// </summary>
    [Description("The permission level of a user in a lobby")]
    [DefaultValue(DEFAULT)]
    public enum PermissionLevel : sbyte
    {
        /// <summary>
        /// Someone with less permissions than the normal user.
        /// </summary>
        [Description("Someone with less permissions than the normal user.")]
        GUEST = -1,

        /// <summary>
        /// The default permission level for a user.
        /// </summary>
        [Description("The default permission level for a user.")]
        DEFAULT = 0,

        /// <summary>
        /// Permissions of a moderator or operator on the server.
        /// </summary>
        [Description("Permissions of a moderator or operator on the server.")]
        OPERATOR = 1,

        /// <summary>
        /// Permissions of an owner on the server.
        /// </summary>
        [Description("Permissions of an owner on the server.")]
        OWNER = 2,
    }
}