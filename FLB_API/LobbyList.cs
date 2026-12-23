using System.ComponentModel;
using System.Text.Json.Serialization;

using FLB_API.Discord.Commands;
using FLB_API.Managers;

namespace FLB_API
{
    /// <summary>
    /// A list of LabFusion lobbies with some additional data for the website to use
    /// </summary>
    [JsonSourceGenerationOptions(WriteIndented = true)]
    public class LobbyList
    {
        /// <summary>
        /// List of LabFusion lobbies
        /// </summary>
        [JsonPropertyName("lobbies")]
        public List<LobbyInfo> Lobbies { get; set; }

        /// <summary>
        /// The time in unix time seconds from which the lobbies are from
        /// </summary>
        /// <example>1795601068</example>
        [JsonPropertyName("date")]
        public long Date { get; set; }

        /// <summary>
        /// The current time in unix time seconds when the request was made, this is used to check if the client has
        /// desynchronized time with the server
        /// </summary>
        /// <example>1795601068</example>
        [JsonPropertyName("current_time")]
        public long CurrentTime { get; set; } = DateTimeOffset.Now.ToUnixTimeSeconds();

        /// <summary>
        /// The interval at which the lobbies are fetched
        /// </summary>
        /// <example>30</example>
        [JsonPropertyName("interval")]
        public int Interval { get; set; }

        /// <summary>
        /// The total number of lobbies available to fetch
        /// </summary>
        /// <example>1</example>
        [JsonPropertyName("results_total")]
        public int TotalResults { get; set; }

        /// <summary>
        /// The limit of the amount of lobbies that can be fetched in a single request. -1 means there is no limit
        /// </summary>
        /// <example>100</example>
        [JsonPropertyName("results_limit")]
        public int ResultsLimit { get; set; }

        /// <summary>
        /// The offset at which the lobbies are fetched
        /// </summary>
        /// <example>0</example>
        [JsonPropertyName("results_offset")]
        public int ResultsOffset { get; set; }

        /// <summary>
        /// The number of lobbies that have been fetched
        /// </summary>
        /// <example>1</example>
        [JsonPropertyName("results_count")]
        public int ResultsCount => Lobbies.Count;

        /// <summary>
        /// The list of Steam IDs of the friends that authenticated user has
        /// </summary>
        /// <example>76561198320980868</example>
        [JsonPropertyName("friends")]
        public string[] Friends { get; set; }

        /// <summary>
        /// A list of platforms that the lobbies are from, with some additional information about them
        /// </summary>
        [JsonPropertyName("platforms")]
        public Platform[] Platforms { get; set; }

        [JsonConstructor]
        public LobbyList(List<FusionAPI.Data.Containers.LobbyInfo> lobbies, DateTimeOffset date, int interval = 30, string[]? friends = null)
        {
            Lobbies = lobbies.ConvertAll(l => l.Convert());
            Date = date.ToUnixTimeSeconds();
            Interval = interval;
            Friends = friends ?? [];
        }

        public LobbyList(List<LobbyInfo> lobbies, DateTimeOffset date, int interval = 30, string[]? friends = null)
        {
            Lobbies = lobbies;
            Date = date.ToUnixTimeSeconds();
            Interval = interval;
            Friends = friends ?? [];
        }

        public LobbyList(LobbyList old)
        {
            Lobbies = old.Lobbies;
            Date = old.Date;
            Interval = old.Interval;
            Friends = old.Friends;
            ResultsLimit = old.ResultsLimit;
            ResultsOffset = old.ResultsOffset;
            TotalResults = old.TotalResults;
        }
    }

    public static class LobbyListHelper
    {
        public static List<LobbyInfo> Filter(this List<LobbyInfo> lobbies, int maxResults, int offset, Sort sort, SortDirection sortDirection)
        {
            List<LobbyInfo> copy = [.. lobbies];
            copy = sort switch
            {
                Sort.Name => [.. copy.SortBy(sortDirection, l => LobbiesCommandModule.RemoveUnityRichText(l.LobbyName))],
                Sort.PlayerCount => [.. copy.SortBy(sortDirection, l => l.PlayerCount)],
                Sort.Uptime => [.. copy.SortBy(sortDirection, l => l.LobbyUptime)],
                _ => copy
            };
            offset = Math.Max(0, offset);
            maxResults = Math.Max(-1, maxResults);
            if (maxResults == 0)
                maxResults = -1;
            if (Program.Settings != null && Program.Settings?.MaxResults != -1)
                maxResults = maxResults != -1 ? Math.Min(maxResults, Program.Settings!.MaxResults) : Program.Settings!.MaxResults;
            if (maxResults == 0)
                maxResults = -1;
            return copy.GetRange(offset, maxResults == -1 ? lobbies.Count - offset : Math.Min(maxResults, lobbies.Count - offset));
        }

        public static LobbyList Filter(this LobbyList list, int maxResults, int offset, Sort sort, SortDirection sortDirection, string[]? friends = null)
        {
            var lobbies = list.Lobbies.Filter(maxResults, offset, sort, sortDirection);
            return new LobbyList(lobbies, DateTimeOffset.FromUnixTimeSeconds(list.Date), list.Interval, friends ?? list.Friends)
            {
                ResultsLimit = Program.Settings?.MaxResults ?? -1,
                ResultsOffset = offset,
                TotalResults = list.Lobbies.Count,
                Platforms = [.. Program.Platforms]
            };
        }

        public static LobbyList Filter(this LobbyList list, List<LobbyInfo> lobbies, int maxResults, int offset, Sort sort, SortDirection sortDirection, string[]? friends = null)
        {
            var _lobbies = lobbies.Filter(maxResults, offset, sort, sortDirection);
            return new LobbyList(_lobbies, DateTimeOffset.FromUnixTimeSeconds(list.Date), list.Interval, friends ?? list.Friends)
            {
                ResultsLimit = Program.Settings?.MaxResults ?? -1,
                ResultsOffset = offset,
                TotalResults = lobbies.Count,
                Platforms = [.. Program.Platforms]
            };
        }

        private static IOrderedEnumerable<LobbyInfo> SortBy<T>(this List<LobbyInfo> lobbies, SortDirection direction, Func<LobbyInfo, T> keySelector)
            => direction == SortDirection.Ascending ? lobbies.OrderBy(keySelector) : lobbies.OrderByDescending(keySelector);
    }

    /// <summary>
    /// The type of sorting to apply
    /// </summary>
    [Description("The type of sorting to apply")]
    [DefaultValue(PlayerCount)]
    public enum Sort
    {
        /// <summary>
        /// Sorts the lobbies by their uptime
        /// </summary>
        [Description("Sorts the lobbies by their uptime")]
        Uptime,

        /// <summary>
        /// Sorts the lobbies by their player count
        /// </summary>
        [Description("Sorts the lobbies by their player count")]
        PlayerCount,

        /// <summary>
        /// Sorts the lobbies by their name in alphabetical order
        /// </summary>
        [Description("Sorts the lobbies by their name in alphabetical order")]
        Name
    }

    /// <summary>
    /// The direction to sort the lobbies in
    /// </summary>
    [Description("The direction to sort the lobbies in")]
    [DefaultValue(Descending)]
    public enum SortDirection
    {
        /// <summary>
        /// Sorts the lobbies in ascending order (least to most, oldest to newest, A to Z)
        /// </summary>
        [Description("Sorts the lobbies in ascending order (least to most, oldest to newest, A to Z)")]
        Ascending,

        /// <summary>
        /// Sorts the lobbies in descending order (most to least, newest to oldest, Z to A)
        /// </summary>
        [Description("Sorts the lobbies in descending order (most to least, newest to oldest, Z to A)")]
        Descending
    }
}