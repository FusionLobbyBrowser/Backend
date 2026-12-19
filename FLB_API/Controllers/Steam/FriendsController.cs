using System.Text.Json;

using FLB_API.Swagger;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Steam.Models.SteamCommunity;

using SteamWebAPI2.Interfaces;
using SteamWebAPI2.Utilities;

using Swashbuckle.AspNetCore.Filters;

namespace FLB_API.Controllers.Steam
{
    [ApiController]
    [Route("steam/friends")]
    public class FriendsController : ControllerBase
    {
        private const float CacheTime = 60 * 0.5f;

        private static Dictionary<ulong, FriendsCache> Cache { get; } = [];

        [Authorize]
        [HttpGet(Name = "GetSteamFriends")]
        [Tags("Steam")]
        [EndpointSummary("Get the Steam friends of the currently authenticated user")]
        [ProducesResponseType<List<SteamUser>>(200, "application/json", Description = "Returns the friends list of the specified user")]
        [ProducesResponseType<ProblemDetails>(400, contentType: "application/problem+json", Description = "Steam API returned no friends for such ID")]
        [SwaggerResponseExample(400, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(401, contentType: "application/problem+json", Description = "The user is not signed in or has their friends list private")]
        [SwaggerResponseExample(401, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(500, contentType: "application/problem+json", Description = "Backend is not properly set up for using Steam API")]
        [SwaggerResponseExample(500, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(501, contentType: "application/problem+json", Description = "Feature is disabled")]
        [SwaggerResponseExample(501, typeof(ProblemDetailsExamples))]
        public async Task<IActionResult> Get()
        {
            if (Program.Settings?.Steam?.WebApi?.Enabled == false)
                return Problem("The server does not support fetching Steam profiles as the functionality has been disabled by the person hosting", statusCode: 501, title: "Feature Disabled");

            if (Program.Settings?.Steam?.WebApi?.IsValid() != true)
                return Problem("Backend is not properly set up for using Steam Web API!", statusCode: 500, title: "Not Set Up");

            var id = User.GetSteamId();
            if (User.GetSteamId() == -1)
                return Problem("You must be signed in to check the Steam friends!", statusCode: 401, title: "Not Signed In");

            FriendsCache? friends;
            try
            {
                friends = await GetFriends((ulong)id);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return Problem("The user has the friends list private!", statusCode: 401, title: "Private Friends List");
            }

            if (friends?.Friends == null || friends?.FriendsJson == null)
                return Problem("Steam API returned no friends for such ID!", statusCode: 400, title: "No Friends");

            return Program.CreateResult(friends.FriendsJson, contentType: "application.json");
        }

        public static async Task<FriendsCache?> GetFriends(ulong id)
        {
            var cache = Cache.FirstOrDefault(x => x.Key == id);
            if (cache.Value?.Friends != null)
            {
                if ((DateTimeOffset.Now - cache.Value.Start).TotalSeconds > CacheTime)
                    Cache.Remove(cache.Key);
                else
                    return cache.Value;
            }

            var factory = new SteamWebInterfaceFactory(Program.Settings!.Steam!.WebApi!.WebToken);
            var user = factory.CreateSteamWebInterface<SteamWebAPI2.Interfaces.SteamUser>(ProfileController.HttpClient);

            var summaries = await user.GetFriendsListAsync(id);
            var friends = await user.GetPlayerSummariesAsync(summaries.Data.ToList().ConvertAll(x => x.SteamId));
            if (friends?.Data == null)
                return null;

            var cached = new FriendsCache([.. friends.Data]);
            Cache.TryAdd(id, cached);
            return cached;
        }

        public static async Task<string[]> GetFriendIDs(ulong id)
        {
            var cache = Cache.FirstOrDefault(x => x.Key == id);
            if (cache.Value?.Friends != null && !((DateTimeOffset.Now - cache.Value.Start).TotalSeconds > CacheTime))
                return cache.Value.Friends?.Select(x => x.SteamId)?.ToArray() ?? [];

            var factory = new SteamWebInterfaceFactory(Program.Settings!.Steam!.WebApi!.WebToken);
            var user = factory.CreateSteamWebInterface<SteamWebAPI2.Interfaces.SteamUser>(ProfileController.HttpClient);

            var list = await user.GetFriendsListAsync(id);
            return list?.Data?.Select(x => x.SteamId.ToString())?.ToArray() ?? [];
        }
    }

    public class FriendsCache
    {
        public string? FriendsJson { get; private set; }

        public List<SteamUser>? Friends
        {
            get;
            set
            {
                field = value;
                FriendsJson = JsonSerializer.Serialize(value, JsonSerializerOptions.Web);
            }
        }

        public FriendsCache(List<PlayerSummaryModel> friends)
        {
            Friends = friends?.ConvertAll(x => new SteamUser(x));
            Start = DateTimeOffset.Now;
        }

        public DateTimeOffset Start { get; }
    }
}