using FusionAPI.Data.Enums;

using System.Text.Json.Serialization;

namespace FusionAPI.Data.Containers;

/// <summary>
/// Represents information about a player
/// </summary>
[Serializable]
public class PlayerInfo()
{
    /// <summary>
    /// The ID of the player
    /// </summary>
    /// <example>76561198320980868</example>
    [JsonPropertyName("platformID")]
    [JsonConverter(typeof(NumberToStringConverter))]
    public string PlatformID { get; set; } = "0";

    /// <summary>
    /// The username of the player
    /// </summary>
    /// <example>HAHOOS</example>
    [JsonPropertyName("username")]
    public string? Username { get; set; } = null;

    /// <summary>
    /// The nickname of the player, this is displayed in the UI and name tag
    /// </summary>
    /// <example>RottenCheese</example>
    [JsonPropertyName("nickname")]
    public string? Nickname { get; set; } = null;

    /// <summary>
    /// The description of the player, this is displayed when checking the profile of a player
    /// </summary>
    /// <example>I HATE FURRIES!!!!!!</example>
    [JsonPropertyName("description")]
    public string? Description { get; set; } = null;

    /// <summary>
    /// The permission level of the player
    /// </summary>
    /// <example>2</example>
    [JsonPropertyName("permissionLevel")]
    public PermissionLevel PermissionLevel { get; set; } = PermissionLevel.DEFAULT;

    /// <summary>
    /// The title of the avatar used by the player
    /// </summary>
    /// <example>Strong</example>
    [JsonPropertyName("avatarTitle")]
    public string? AvatarTitle { get; set; } = null;

    /// <summary>
    /// The mod ID of the avatar used by the player
    /// </summary>
    /// <example>-1</example>
    [JsonPropertyName("avatarModID")]
    public int AvatarModID { get; set; } = -1;
}