using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

using FLB_API.Swagger;

using Microsoft.AspNetCore.Mvc;

using Steam.Models.SteamCommunity;

using SteamWebAPI2.Interfaces;
using SteamWebAPI2.Utilities;

using Swashbuckle.AspNetCore.Filters;

namespace FLB_API.Controllers.Steam
{
    [ApiController]
    [Route("steam/profile/{steamId}")]
    public class ProfileController : ControllerBase
    {
        private const float CacheTime = 60 * 0.5f;

        internal static HttpClient HttpClient { get; } = new();

        private static List<ProfileCache> Cache { get; } = [];

        [HttpGet(Name = "GetSteamProfile")]
        [Tags("Steam")]
        [EndpointSummary("Get the Steam profile of a specified user")]
        [ProducesResponseType<SteamUser>(200, "application/json", Description = "Returns the Steam profile of the specified user")]
        [ProducesResponseType<ProblemDetails>(400, contentType: "application/problem+json", Description = "Invalid Steam ID, must be a number or the Steam API returned no profile for the specified ID")]
        [SwaggerResponseExample(400, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(500, contentType: "application/problem+json", Description = "Backend is not properly set up for using Steam API")]
        [SwaggerResponseExample(500, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(501, contentType: "application/problem+json", Description = "Feature is disabled")]
        [SwaggerResponseExample(501, typeof(ProblemDetailsExamples))]
        public async Task<IActionResult> Get(
            [FromRoute(Name = "steamId")][Description("Steam ID of the user you want to get the profile of")][Required] string steamId)
        {
            if (Program.Settings?.Steam?.WebApi?.Enabled == false)
                return Problem("The server does not support fetching Steam profiles as the functionality has been disabled by the person hosting", statusCode: 501, title: "Feature Disabled");

            if (Program.Settings?.Steam?.WebApi?.IsValid() != true)
                return Problem("Backend is not properly set up for using Steam Web API!", statusCode: 500, title: "Not Set Up");

            if (!ulong.TryParse(steamId, out var id))
                return Problem("Invalid Steam ID was provided, must be a number!", statusCode: 400, title: "Invalid ID");

            var profile = await GetProfile(id);
            if (profile?.Profile == null || profile?.ProfileJson == null)
                return Problem("Steam API returned no profile for such ID!", statusCode: 400, title: "No Profile");

            return Program.CreateResult(profile.ProfileJson, contentType: "application/json");
        }

        public static async Task<ProfileCache?> GetProfile(ulong id)
        {
            var cache = Cache.FirstOrDefault(x => x.Profile?.SteamId == id.ToString());
            if (cache?.Profile != null)
            {
                if ((DateTimeOffset.Now - cache.Start).TotalSeconds > CacheTime)
                    Cache.Remove(cache);
                else
                    return cache;
            }

            var factory = new SteamWebInterfaceFactory(Program.Settings!.Steam!.WebApi!.WebToken);
            var user = factory.CreateSteamWebInterface<SteamWebAPI2.Interfaces.SteamUser>(HttpClient);

            var summaries = await user.GetPlayerSummariesAsync([id]);
            var profile = summaries?.Data?.FirstOrDefault();
            if (profile == null)
                return null;

            var cached = new ProfileCache(profile);
            Cache.Add(cached);
            return cached;
        }
    }

    public class ProfileCache
    {
        public string? ProfileJson { get; private set; }

        public SteamUser? Profile
        {
            get;
            set
            {
                field = value;
                ProfileJson = JsonSerializer.Serialize(value, JsonSerializerOptions.Web);
            }
        }

        public ProfileCache(PlayerSummaryModel profile)
        {
            Profile = new SteamUser(profile);
            Start = DateTimeOffset.Now;
        }

        public DateTimeOffset Start { get; }
    }

    /// <summary>
    /// Information about a Steam user, as returned by the Steam Web API
    /// </summary>
    public class SteamUser(PlayerSummaryModel summary)
    {
        /// <summary>
        /// The Steam ID of the user
        /// </summary>
        /// <example>76561198320980868</example>
        public string SteamId { get; set; } = summary.SteamId.ToString();

        /// <summary>
        /// The visibility of the profile, this is used to determine who can see the details of the profile
        /// </summary>
        /// <example>3</example>
        public ProfileVisibility ProfileVisibility { get; set; } = (ProfileVisibility)summary.ProfileVisibility;

        /// <summary>
        /// If set to 1, the user has their community profile configured
        /// </summary>
        /// <example>1</example>
        public uint ProfileState { get; set; } = summary.ProfileState;

        /// <summary>
        /// The nickname of the user
        /// </summary>
        /// <example>RottenCheese</example>
        public string Nickname { get; set; } = summary.Nickname;

        /// <summary>
        /// The last time the user logged off
        /// </summary>
        /// <example>1795601068</example>
        public ulong LastLoggedOffDate { get; set; } = summary.LastLoggedOffDate.ToUnixTimeStamp();

        /// <summary>
        /// Who can comment on the profile
        /// </summary>
        /// <example>3</example>
        public CommentPermission CommentPermission { get; set; } = (CommentPermission)summary.CommentPermission;

        /// <summary>
        /// The URL of the profile
        /// </summary>
        /// <example>https://steamcommunity.com/id/hahoos/</example>
        public string ProfileUrl { get; set; } = summary.ProfileUrl;

        /// <summary>
        /// The URL of the avatar of the user (32x32)
        /// </summary>
        /// <example>https://avatars.steamstatic.com/57d2647b204929180f21b5a01355dcb67d5742ca.jpg</example>
        public string AvatarUrl { get; set; } = summary.AvatarUrl;

        /// <summary>
        /// The URL of the avatar of the user in medium size (64x64)
        /// </summary>
        /// <example>https://avatars.steamstatic.com/57d2647b204929180f21b5a01355dcb67d5742ca_medium.jpg</example>
        public string AvatarMediumUrl { get; set; } = summary.AvatarMediumUrl;

        /// <summary>
        /// The URL of the avatar of the user in full size (184x184)
        /// </summary>
        /// <example>https://avatars.steamstatic.com/57d2647b204929180f21b5a01355dcb67d5742ca_full.jpg</example>
        public string AvatarFullUrl { get; set; } = summary.AvatarFullUrl;

        /// <summary>
        /// The status of the user
        /// </summary>
        /// <example>1</example>
        public UserStatus UserStatus { get; set; } = (UserStatus)summary.UserStatus;

        /// <summary>
        /// The real name of the user
        /// </summary>
        /// <example></example>
        public string RealName { get; set; } = summary.RealName;

        /// <summary>
        /// The player's primary group, as configured in their Steam Community profile.
        /// </summary>
        /// <example>103582791429521408</example>
        public string PrimaryGroupId { get; set; } = summary.PrimaryGroupId;

        /// <summary>
        /// The date the account was created
        /// </summary>
        /// <example>1795601068</example>
        public ulong AccountCreatedDate { get; set; } = summary.AccountCreatedDate.ToUnixTimeStamp();

        /// <summary>
        /// If set on the user's Steam Community profile, The user's country of residence, 2-character ISO country code
        /// </summary>
        /// <example>PL</example>
        public string CountryCode { get; set; } = summary.CountryCode;

        /// <summary>
        /// If set on the user's Steam Community profile, The user's state of residence
        /// </summary>
        /// <example></example>
        public string StateCode { get; set; } = summary.StateCode;

        /// <summary>
        /// The city code of the user
        /// </summary>
        /// <example>0</example>
        public uint CityCode { get; set; } = summary.CityCode;

        /// <summary>
        /// The name of the game the user is currently playing
        /// </summary>
        /// <example></example>
        public string PlayingGameName { get; set; } = summary.PlayingGameName;

        /// <summary>
        /// The ID of the game the user is currently playing
        /// </summary>
        /// <example></example>
        public string PlayingGameId { get; set; } = summary.PlayingGameId;

        /// <summary>
        /// The IP of the server the user is currently playing on
        /// </summary>
        /// <example></example>
        public string PlayingGameServerIP { get; set; } = summary.PlayingGameServerIP;
    }

    /// <summary>
    /// The permission of who can comment on the profile
    /// </summary>
    [Description("The permission of who can comment on the profile")]
    [DefaultValue(Public)]
    public enum CommentPermission
    {
        /// <summary>
        /// The permission is unknown
        /// </summary>
        [Description("The permission is unknown")]
        Unknown,

        /// <summary>
        /// Only friends can comment on the profile
        /// </summary>
        [Description("Only friends can comment on the profile")]
        FriendsOnly,

        /// <summary>
        /// Nobody except the user can comment on the profile
        /// </summary>
        [Description("Nobody except the user can comment on the profile")]
        Private,

        /// <summary>
        /// Everybody can comment on the profile
        /// </summary>
        [Description("Everybody can comment on the profile")]
        Public
    }

    /// <summary>
    /// Who can view details about a user (see their profile)
    /// </summary>
    [Description("Who can view details about a user (see their profile)")]
    public enum ProfileVisibility
    {
        /// <summary>
        /// The profile visibility is unknown
        /// </summary>
        [Description("The profile visibility is unknown")]
        Unknown,

        /// <summary>
        /// Nobody can view the profile
        /// </summary>
        [Description("Nobody can view the profile")]
        Private,

        /// <summary>
        /// Only friends can view the profile
        /// </summary>
        [Description("Only friends can view the profile")]
        FriendsOnly,

        /// <summary>
        /// Everybody can view the profile
        /// </summary>
        [Description("Everybody can view the profile")]
        Public
    }

    /// <summary>
    /// The status of the user
    /// </summary>
    [Description("The status of the user")]
    public enum UserStatus
    {
        /// <summary>
        /// The user is currently offline
        /// </summary>
        [Description("The user is currently offline")]
        Offline,

        /// <summary>
        /// The user is currently online
        /// </summary>
        [Description("The user is currently online")]
        Online,

        /// <summary>
        /// The user is currently busy (when does this happen???)
        /// </summary>
        [Description("The user is currently busy (when does this happen???)")]
        Busy,

        /// <summary>
        /// The user is AFK
        /// </summary>
        [Description("The user is AFK")]
        Away,

        /// <summary>
        /// The user is AFK
        /// </summary>
        [Description("The user is AFK")]
        Snooze,

        /// <summary>
        /// Unknown status
        /// </summary>
        [Description("Unknown status")]
        Unknown,

        /// <summary>
        /// The user is playing a game
        /// </summary>
        [Description("The user is playing a game")]
        InGame
    }
}