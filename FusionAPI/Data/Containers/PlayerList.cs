using System.Text.Json.Serialization;

namespace FusionAPI.Data.Containers;

/// <summary>
/// Represents a list of players in a lobby
/// </summary>
[Serializable]
public class PlayerList
{
    /// <summary>
    /// The list of players in the lobby
    /// </summary>
    [JsonPropertyName("players")]
    public PlayerInfo[] Players { get; set; } = [];

    [JsonConstructor]
    public PlayerList()
    {
    }

    public PlayerList(PlayerList old)
    {
        Players = (PlayerInfo[])old.Players.Clone();
    }
}