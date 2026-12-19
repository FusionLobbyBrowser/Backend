using System.Text.Json.Serialization;

namespace FLB_API
{
    /// <summary>
    /// Information about a LabFusion lobby
    /// </summary>
    public class LobbyInfo : FusionAPI.Data.Containers.LobbyInfo
    {
        public LobbyInfo()
        {
        }

        public LobbyInfo(FusionAPI.Data.Containers.LobbyInfo info, bool lobbyHasFurries) : base(info)
        {
            LobbyHasFurries = lobbyHasFurries;
        }

        /// <summary>
        /// Whether the lobbies has furries in it (this is determined by avatars), no this is not used to harass
        /// filters, the filter on the website was requested by furries they wanted it
        /// </summary>
        /// <example>true</example>
        [JsonPropertyName("lobbyHasFurries")]
        public bool LobbyHasFurries { get; set; }
    }
}