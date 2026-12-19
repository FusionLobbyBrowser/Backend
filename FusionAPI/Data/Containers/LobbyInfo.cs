using System.Text.Json;
using System.Text.Json.Serialization;

using FusionAPI.Data.Enums;
using FusionAPI.Data.Interfaces;

namespace FusionAPI.Data.Containers;

/// <summary>
/// Represents information about a lobby
/// </summary>
[Serializable]
public class LobbyInfo
{
    public static readonly LobbyInfo Empty = new();

    // Info

    /// <summary>
    /// The ID of the lobby. This is usually the same as the host's platform ID.
    /// </summary>
    /// <example>76561198320980868</example>
    [JsonPropertyName("lobbyID")]
    [JsonConverter(typeof(NumberToStringConverter))]
    public string LobbyID { get; set; } = "0";

    /// <summary>
    /// The code of the lobby. This is used to join the lobby.
    /// </summary>
    /// <example>G2TPB3RW</example>
    [JsonPropertyName("lobbyCode")]
    public string? LobbyCode { get; set; } = null;

    /// <summary>
    /// The name of the lobby. If null, the lobby is named "{Host's username}'s Lobby"
    /// </summary>
    /// <example>My Lobby</example>
    [JsonPropertyName("lobbyName")]
    public string? LobbyName { get; set; } = null;

    /// <summary>
    /// The description of the lobby.
    /// </summary>
    /// <example>Join our fun little lobby!</example>
    [JsonPropertyName("lobbyDescription")]
    public string? LobbyDescription { get; set; } = null;

    /// <summary>
    /// The platform of the lobby. This has two potential values - "Steam" or "Epic"
    /// </summary>
    /// <example>Steam</example>
    [JsonPropertyName("lobbyPlatform")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Platform LobbyPlatform { get; set; } = Platform.Steam;

    /// <summary>
    /// The date in unix time seconds that the lobby was first discovered. This is used to determine how long the lobby
    /// has been up for.
    /// </summary>
    /// <example>1795601068</example>
    [JsonPropertyName("lobbyUptime")]
    public long LobbyUptime { get; set; } = -1;

    /// <summary>
    /// The version of LabFusion that the host is on.
    /// </summary>
    /// <example>1.14.3</example>
    [JsonPropertyName("lobbyVersion")]
    public string LobbyVersion { get; set; } = "1.14.3";

    /// <summary>
    /// The username of the host of the lobby.
    /// </summary>
    /// <example>HAHOOS</example>
    [JsonPropertyName("lobbyHostName")]
    public string? LobbyHostName { get; set; } = null;

    /// <summary>
    /// The amount of players currently in a lobby
    /// </summary>
    /// <example>1</example>
    [JsonPropertyName("playerCount")]
    public int PlayerCount { get; set; } = 0;

    /// <summary>
    /// The list of players in the lobby.
    /// </summary>
    [JsonPropertyName("playerList")]
    public PlayerList PlayerList { get; set; } = new();

    // Location
    /// <summary>
    /// The title of the level that the lobby is currently on.
    /// </summary>
    /// <example>15 - Void G114</example>
    [JsonPropertyName("levelTitle")]
    public string? LevelTitle { get; set; } = null;

    /// <summary>
    /// The barcode of the level that the lobby is currently on.
    /// </summary>
    /// <example>fa534c5a868247138f50c62e424c4144.Level.VoidG114</example>
    [JsonPropertyName("levelBarcode")]
    public string? LevelBarcode { get; set; } = null;

    /// <summary>
    /// The mod ID of the level that the lobby is currently on. This is -1 if the level is not a modded level.
    /// </summary>
    [JsonPropertyName("levelModID")]
    public int LevelModID { get; set; } = -1;

    // Gamemode
    /// <summary>
    /// The title of the gamemode that the lobby is currently on. This is null if the gamemode is Sandbox (essentially
    /// no gamemode)
    /// </summary>
    /// <example></example>
    [JsonPropertyName("gamemodeTitle")]
    public string? GamemodeTitle { get; set; } = null;

    /// <summary>
    /// The barcode of the gamemode that the lobby is currently on. This is null if the gamemode is Sandbox (essentially
    /// no gamemode)
    /// </summary>
    /// <example></example>
    [JsonPropertyName("gamemodeBarcode")]
    public string? GamemodeBarcode { get; set; } = null;

    /// <summary>
    /// The amount of time in seconds between gamemode rounds
    /// </summary>
    /// <example>15</example>
    [JsonPropertyName("timeBetweenGamemodeRounds")]
    public int TimeBetweenGamemodeRounds { get; set; } = 30;

    // Settings
    /// <summary>
    /// Whether the name tags are displayed or not
    /// </summary>
    /// <example>true</example>
    [JsonPropertyName("nameTags")]
    public bool NameTags { get; set; } = false;

    /// <summary>
    /// The visibility of the lobby.
    /// </summary>
    /// <example>0</example>
    [JsonPropertyName("privacy")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LobbyPrivacy Privacy { get; set; } = LobbyPrivacy.PUBLIC;

    /// <summary>
    /// How slow motion is handled on the lobby
    /// </summary>
    /// <example>0</example>
    [JsonPropertyName("slowMoMode")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TimeScaleMode SlowMoMode { get; set; } = TimeScaleMode.DISABLED;

    /// <summary>
    /// The max possible players in the lobby
    /// </summary>
    /// <example>10</example>
    [JsonPropertyName("maxPlayers")]
    public int MaxPlayers { get; set; } = 0;

    /// <summary>
    /// Whether voice chat is enabled or not
    /// </summary>
    /// <example>true</example>
    [JsonPropertyName("voiceChat")]
    public bool VoiceChat { get; set; } = false;

    /// <summary>
    /// Whether players can be constrained or not
    /// </summary>
    /// <example>false</example>
    [JsonPropertyName("playerConstraining")]
    public bool PlayerConstraining { get; set; } = false;

    /// <summary>
    /// Whether players can die or not
    /// </summary>
    /// <example>true</example>
    [JsonPropertyName("mortality")]
    public bool Mortality { get; set; } = false;

    /// <summary>
    /// Whether players can kill eachother or not
    /// </summary>
    /// <example>true</example>
    [JsonPropertyName("friendlyFire")]
    public bool FriendlyFire { get; set; } = false;

    /// <summary>
    /// Whether the players ragdoll for a time specified in <seealso cref="KnockoutLength"/> or not
    /// </summary>
    /// <example>true</example>
    [JsonPropertyName("knockout")]
    public bool Knockout { get; set; } = false;

    /// <summary>
    /// The amount of time in seconds that players ragdoll for when knocked out. This is only relevant if
    /// <seealso cref="Knockout"/> is true.
    /// </summary>
    /// <example>5</example>
    [JsonPropertyName("knockoutLength")]
    public int KnockoutLength { get; set; } = 0;

    /// <summary>
    /// The max height of avatars in the lobby.
    /// </summary>
    [JsonPropertyName("maxAvatarHeight")]
    public float MaxAvatarHeight { get; set; } = 0f;

    // Permissions
    /// <summary>
    /// Who can use the dev tools (Spawn Gun etc.) in the lobby
    /// </summary>
    /// <example>0</example>
    [JsonPropertyName("devTools")]
    public PermissionLevel DevTools { get; set; } = PermissionLevel.DEFAULT;

    /// <summary>
    /// Who can use the constrainer in the lobby
    /// </summary>
    /// <example>2</example>
    [JsonPropertyName("constrainer")]
    public PermissionLevel Constrainer { get; set; } = PermissionLevel.DEFAULT;

    /// <summary>
    /// Who can use modded avatars in the lobby
    /// </summary>
    /// <example>DEFAULT</example>
    [JsonPropertyName("customAvatars")]
    public PermissionLevel CustomAvatars { get; set; } = PermissionLevel.DEFAULT;

    /// <summary>
    /// Who can kick players from a lobby
    /// </summary>
    /// <example>2</example>
    [JsonPropertyName("kicking")]
    public PermissionLevel Kicking { get; set; } = PermissionLevel.DEFAULT;

    /// <summary>
    /// Who can ban players from a lobby
    /// </summary>
    /// <example>2</example>
    [JsonPropertyName("banning")]
    public PermissionLevel Banning { get; set; } = PermissionLevel.DEFAULT;

    /// <summary>
    /// Who can teleport players in a lobby
    /// </summary>
    /// <example>2</example>
    [JsonPropertyName("teleportation")]
    public PermissionLevel Teleportation { get; set; } = PermissionLevel.DEFAULT;

    [JsonConstructor]
    public LobbyInfo()
    {
    }

    public LobbyInfo(LobbyInfo old)
    {
        LobbyID = old.LobbyID;
        LobbyCode = old.LobbyCode;
        LobbyName = old.LobbyName;
        LobbyDescription = old.LobbyDescription;
        LobbyPlatform = old.LobbyPlatform;
        LobbyUptime = old.LobbyUptime;
        LobbyVersion = old.LobbyVersion;
        LobbyHostName = old.LobbyHostName;
        PlayerCount = old.PlayerCount;
        PlayerList = new(old.PlayerList);
        LevelTitle = old.LevelTitle;
        LevelBarcode = old.LevelBarcode;
        LevelModID = old.LevelModID;
        GamemodeTitle = old.GamemodeTitle;
        GamemodeBarcode = old.GamemodeBarcode;
        TimeBetweenGamemodeRounds = old.TimeBetweenGamemodeRounds;
        NameTags = old.NameTags;
        Privacy = old.Privacy;
        SlowMoMode = old.SlowMoMode;
        MaxPlayers = old.MaxPlayers;
        VoiceChat = old.VoiceChat;
        PlayerConstraining = old.PlayerConstraining;
        Mortality = old.Mortality;
        FriendlyFire = old.FriendlyFire;
        Knockout = old.Knockout;
        KnockoutLength = old.KnockoutLength;
        MaxAvatarHeight = old.MaxAvatarHeight;
        DevTools = old.DevTools;
        Constrainer = old.Constrainer;
        CustomAvatars = old.CustomAvatars;
        Kicking = old.Kicking;
        Banning = old.Banning;
        Teleportation = old.Teleportation;
    }
}

public class NumberToStringConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
            return reader.GetString();

        using var document = JsonDocument.ParseValue(ref reader);
        return document.RootElement.ToString();
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        if (value != null)
            writer.WriteStringValue(value);
        else
            writer.WriteNullValue();
    }
}