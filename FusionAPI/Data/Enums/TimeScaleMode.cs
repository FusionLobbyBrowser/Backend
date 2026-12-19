using System.ComponentModel;

namespace FusionAPI.Data.Enums
{
    /// <summary>
    /// The time scale mode for a lobby, determines how slow motion button is handled
    /// </summary>
    [Description("The time scale mode for a lobby, determines how slow motion button is handled")]
    [DefaultValue(LOW_GRAVITY)]
    public enum TimeScaleMode
    {
        /// <summary>
        /// Slow motion button does nothing
        /// </summary>
        [Description("Slow motion button does nothing")]
        DISABLED = 0,

        /// <summary>
        /// Slow motion button can be triggered by everyone, triggers only low gravity, does not affect time
        /// </summary>
        [Description("Slow motion button can be triggered by everyone, triggers only low gravity, does not affect time")]
        LOW_GRAVITY = 1,

        /// <summary>
        /// Slow motion can only be triggered by the host, affects time for all players
        /// </summary>
        [Description("Slow motion can only be triggered by the host, affects time for all players")]
        HOST_ONLY = 2,

        /// <summary>
        /// Slow motion can be triggered by everyone, affects time for all players
        /// </summary>
        [Description("Slow motion can be triggered by everyone, affects time for all players")]
        EVERYONE = 3,

        /// <summary>
        /// Slow motion can be triggered by everyone, but only affects the player, not the host or other players.
        /// </summary>
        [Description("Slow motion can be triggered by everyone, but only affects the player, not the host or other players.")]
        CLIENT_SIDE_UNSTABLE = 4,
    }
}