using System.ComponentModel;

namespace FusionAPI.Data.Enums
{
    /// <summary>
    /// Privacy type for a lobby
    /// </summary>
    [Description("Privacy type for a lobby.")]
    [DefaultValue(PUBLIC)]
    public enum LobbyPrivacy
    {
        /// <summary>
        /// The lobby is public and can be joined by anyone
        /// </summary>
        [Description("The lobby is public and can be joined by anyone")]
        PUBLIC = 0,

        /// <summary>
        /// The lobby is private and can only be joined using a code
        /// </summary>
        [Description("The lobby is private and can only be joined using a code")]
        PRIVATE = 1,

        /// <summary>
        /// The lobby is friends only and can only be joined by friends of the owner
        /// </summary>
        [Description("The lobby is friends only and can only be joined by friends of the owner")]
        FRIENDS_ONLY = 2,

        /// <summary>
        /// The lobby is locked and nobody can join
        /// </summary>
        [Description("The lobby is locked and nobody can join")]
        LOCKED = 3,
    }
}