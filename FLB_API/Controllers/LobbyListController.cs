using System.ComponentModel;
using System.Text.Json;

using FLB_API.Controllers.Steam;
using FLB_API.Discord.Commands;
using FLB_API.Swagger;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Swashbuckle.AspNetCore.Filters;

namespace FLB_API.Controllers
{
    [ApiController]
    [Route("lobby")]
    public class LobbyListController : ControllerBase
    {
        private const string ContentType = "application/json";

        /// <summary>
        /// Get LabFusion lobbies
        /// </summary>
        /// <param name="platform">The platform to fetch the lobbies from. Leave empty to combine from all</param>
        /// <param name="friendsOnly">
        /// Should friends only lobbies be considered. This will only additionally include lobbies hosted by the
        /// authorized user's friends
        /// </param>
        /// <param name="limit">The max amount of lobbies to return. Empty / -1 for all</param>
        /// <param name="offset">The offset to start the list of lobbies from</param>
        /// <param name="sort">By what should the lobbies be sorted</param>
        /// <param name="sortDirection">The direction to sort the lobbies in</param>
        /// <response code="200">
        /// Returns a list of lobbies with the requested filters taken into consideration
        /// </response>
        /// <response code="500">
        /// The server is not able to fetch the lobbies from the third party platform or is in the process of doing so
        /// </response>
        /// <returns>A list of lobbies with the requested filters taken into consideration</returns>
        [HttpGet("all", Name = "GetLobbies")]
        [Tags("Lobbies")]
        [AllowAnonymous]
        [EndpointSummary("Get LabFusion lobbies")]
        [ProducesResponseType<LobbyList>(200, "application/json")]
        [SwaggerResponseExample(500, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(500, contentType: "application/problem+json")]
        public async Task<IActionResult> GetLobbies(
            [FromQuery(Name = "platform")] string platform = "All",
            [FromQuery(Name = "includeFriendsOnly")] bool friendsOnly = true,
            [FromQuery(Name = "limit")] int limit = -1,
            [FromQuery(Name = "offset")] int offset = 0,
            [FromQuery(Name = "sort")] Sort sort = Sort.PlayerCount,
            [FromQuery(Name = "sortDirection")] SortDirection sortDirection = SortDirection.Descending)
        {
            var (list, error) = await Lobbies(platform, limit, offset, sort, sortDirection, friendsOnly);
            var json = JsonSerializer.Serialize(list, JsonSerializerOptions.Web);
            return error ?? Program.CreateResult(json, contentType: ContentType);
        }

        /// <summary>
        /// Get a specified LabFusion lobby
        /// </summary>
        /// <param name="search">The search query to use for finding the lobby</param>
        /// <param name="platform">The provider to fetch the lobbies from. Leave empty to combine from all</param>
        /// <param name="searchType">The type of search to perform</param>
        /// <param name="friendsOnly">
        /// Should friends only lobbies be considered. This will only additionally include lobbies hosted by the
        /// authorized user's friends
        /// </param>
        /// <response code="200">
        /// Returns the specified lobby if found
        /// </response>
        /// <response code="500">
        /// The server is not able to fetch the lobbies from the third party platform or is in the process of doing so
        /// </response>
        /// <returns>A result containing the specified lobby or an error</returns>
        [HttpGet("query/{search}", Name = "GetLobby")]
        [Tags("Lobbies")]
        [Authorize]
        [AllowAnonymous]
        [EndpointSummary("Get a specified LabFusion lobby")]
        [ProducesResponseType<LobbyInfo>(200, "application/json")]
        [ProducesResponseType<ProblemDetails>(500, contentType: "application/problem+json")]
        public async Task<IActionResult> GetLobby(
            [FromRoute(Name = "search")] string search,
            [FromQuery(Name = "platform")] string platform = "All",
            [FromQuery(Name = "searchType")] SearchType searchType = SearchType.Id,
            [FromQuery(Name = "includeFriendsOnly")] bool friendsOnly = true)
        {
            var (list, error) = await Lobbies(platform, friendsOnly: friendsOnly);
            if (error != null) return error;
            Program.Logger?.Information(list!.Lobbies.Count.ToString());

            LobbyInfo? info = null;
            if (searchType is SearchType.Code or SearchType.All)
                info = list!.Lobbies?.FirstOrDefault(l => l.LobbyCode == search);

            if (info == null && (searchType is SearchType.Id or SearchType.All))
                info = list!.Lobbies?.FirstOrDefault(l => l.LobbyID == search);

            if (info != null)
                return Program.CreateResult(JsonSerializer.Serialize(info, JsonSerializerOptions.Web), contentType: "application/json");

            return Problem("Lobby not found.", statusCode: 404, title: "Not Found");
        }

        private async Task<Tuple<LobbyList?, ActionResult?>> Lobbies(string platform, int maxResults = -1, int offset = 0, Sort sort = Sort.PlayerCount, SortDirection sortDirection = SortDirection.Descending, bool friendsOnly = true)
        {
            LobbyList? list = null;
            if (!string.Equals(platform, "All", StringComparison.OrdinalIgnoreCase))
            {
                var handler = Program.Platforms.FirstOrDefault(x => x.ID == platform);
                if (handler?.Client?.Handler.IsInitialized != true)
                    return Error(Problem($"Server is not connected to {platform}.", statusCode: 500, title: "Not Connected"));

                list = handler?.Lobbies;
            }
            else
            {
                if (Program.Platforms.All(x => x.Client?.Handler.IsInitialized != true))
                {
                    return Error(Problem($"Server is not connected to any of the available platforms ({string.Join(", ", Program.Platforms.Select(x => x.ID))}).",
                            statusCode: 500, title: "Not Connected"));
                }

                list = Program.Lobbies;
            }

            if (list == null)
                return Error(Problem("Did not fetch lobbies yet", statusCode: 500, title: "No Lobbies"));

            list.CurrentTime = DateTimeOffset.Now.ToUnixTimeSeconds();

            if (!friendsOnly)
                return List(list.Filter(maxResults, offset, sort, sortDirection, []));

            var self = User.GetSteamId();
            if (self == -1 || Program.FriendsOnlyLobbies == null)
                return List(list.Filter(maxResults, offset, sort, sortDirection, []));

            List<LobbyInfo> copy = [.. Program.FriendsOnlyLobbies.Lobbies];

            string[] friends = [];
            try
            {
                friends = await FriendsController.GetFriendIDs((ulong)self);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                Program.Logger?.Error(ex, "User has friends list private! Cannot fetch friends only lobbies");
            }

            if (!(friends?.Length > 0))
                return List(list.Filter(maxResults, offset, sort, sortDirection, friends));

            copy =
            [
                .. copy.Where(l => friends.Any(x => x == l.LobbyID)),
                .. list.Lobbies
            ];
            return List(list.Filter(copy, maxResults, offset, sort, sortDirection, friends));
        }

        private static Tuple<LobbyList?, ActionResult?> List(LobbyList list)
            => new Tuple<LobbyList?, ActionResult?>(list, null);

        private static Tuple<LobbyList?, ActionResult?> Error(ObjectResult err)
            => new Tuple<LobbyList?, ActionResult?>(null, err);

        /// <summary>
        /// What to check for when searching for a lobby
        /// </summary>
        [Description("What to check for when searching for a lobby")]
        [DefaultValue(All)]
        public enum SearchType
        {
            /// <summary>
            /// Searches for a lobby by both the ID and the code
            /// </summary>
            [Description("Searches for a lobby by both the ID and the code")]
            All,

            /// <summary>
            /// Searches for a lobby only by the ID
            /// </summary>
            [Description("Searches for a lobby only by the ID")]
            Id,

            /// <summary>
            /// Searches for a lobby only by the code
            /// </summary>
            [Description("Searches for a lobby only by the code")]
            Code
        }
    }
}