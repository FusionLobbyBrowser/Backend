using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Serialization;

using FLB_API.Discord.Commands;
using FLB_API.Managers;

using FusionAPI;
using FusionAPI.Data.Containers;

using ILogger = FusionAPI.Data.Interfaces.ILogger;

namespace FLB_API
{
    /// <summary>
    /// A platform that can be used to fetch lobbies from.
    /// </summary>
    public class Platform
    {
        /// <summary>
        /// The ID of the platform. This is used in the 'lobbyPlatform' field in LobbyInfo.
        /// </summary>
        /// <example>Steam</example>
        [JsonPropertyName("id")]
        public string ID { get; set; }

        /// <summary>
        /// The last time lobbies were successfully fetched from the platform. -1 if the platform has not been
        /// initialized yet.
        /// </summary>
        /// <example>1798010600</example>
        [JsonPropertyName("lastFetch")]
        public long LastFetch => Lobbies?.Date != null ? Lobbies.Date : -1;

        /// <summary>
        /// Whether the platform is initialized, it may deinitialize if an error occurs.
        /// </summary>
        /// <example>true</example>
        [JsonPropertyName("isInitialized")]
        public bool IsInitialized => Client?.Handler?.IsInitialized == true;

        [JsonIgnore]
        public ILogger? Logger { get; set; }

        [JsonIgnore]
        public Fusion? Client { get; set; }

        [JsonIgnore]
        public bool? AutoReInit { get; set; }

        [JsonIgnore]
        private Dictionary<string, string>? _metadata;

        [JsonIgnore]
        public LobbyList? Lobbies { get; set; }

        [JsonConstructor]
        public Platform()
        {
        }

        public Platform(Fusion client, ILogger? logger, string id, bool autoReInit = true)
        {
            Client = client;
            Logger = logger;
            ID = id;
            AutoReInit = autoReInit;
        }

        public Platform(Fusion client, string id, ILogger.LogLevel level = ILogger.LogLevel.Info, bool autoReInit = true)
        {
            Client = client;
            Logger = new Logger(level, id);
            ID = id;
            AutoReInit = autoReInit;
        }

        public async Task Init(Dictionary<string, string>? metadata = null)
        {
            _metadata = metadata;

            if (Client != null)
                await Client.Initialize(Logger, metadata);
        }

        public static async Task<Platform> CreateAndInit(Fusion client, string id, ILogger.LogLevel level = ILogger.LogLevel.Info, bool autoReInit = true, Dictionary<string, string>? metadata = null)
        {
            var platform = new Platform(client, id, level, autoReInit);
            await platform.Init(metadata);
            return platform;
        }

        public async Task<LobbyInfo[]> FetchLobbies()
            => await FetchLobbies(null);

        internal async Task<LobbyInfo[]> FetchLobbies(Stopwatch? stopwatch)
        {
            stopwatch ??= Stopwatch.StartNew();
            if (Client?.Handler?.IsInitialized == true)
            {
                Lobbies = await Program.CreateResponse(await Internal_FetchLobbies() ?? [],
                    Client.Handler.LastFetch, Program.Settings?.Interval ?? 30);
                var friendsOnly = (Client.Handler.SupportsFriendsOnly ? await Internal_FetchLobbies(true) : []) ?? [];
                stopwatch.Stop();
                Logger?.Info("Total time it took to fetch the public and friends-only lobbies: {0}ms", stopwatch.ElapsedMilliseconds);
                return friendsOnly;
            }
            else
            {
                if (AutoReInit != true || Client?.Handler == null)
                {
                    Logger?.Warning("Client is not initialized, skipping lobby fetch");
                }
                else if (Client?.Handler != null)
                {
                    Logger?.Warning("Client is not initialized, attempting to re-initialize...");
                    await Client.Handler.DeInit();
                    await Client.Initialize(Logger, _metadata);
                    if (Client?.Handler?.IsInitialized == true)
                    {
                        Logger?.Info("Client re-initialized successfully.");
                        return await FetchLobbies(stopwatch);
                    }
                    else
                    {
                        Logger?.Error("Failed to re-initialize client, skipping lobby fetch");
                        return [];
                    }
                }
            }

            return [];
        }

        internal async Task<LobbyInfo[]> Internal_FetchLobbies(bool friendsOnly = false)
        {
            if (Client == null)
                return [];

            var stopwatch = Stopwatch.StartNew();
            Logger?.Info($"Fetching lobbies... {(friendsOnly ? "(Friends Only)" : "(Public)")}");
            FusionAPI.Data.Containers.LobbyInfo[] lobbies;
            try
            {
                if (!friendsOnly)
                    lobbies = await Client.GetLobbies();
                else
                    lobbies = await Client.GetLobbies(publicLobbies: false, friendsOnlyLobbies: true);
            }
            catch (Exception e)
            {
                Logger?.Error($"Failed to fetch lobbies {(friendsOnly ? "(Friends Only)" : "(Public)")}", e);
                return [];
            }

            var filtered = (await lobbies.Select(x => x.Convert()).Where(async x =>
            {
                var isAllowed = await (Program.Blacklist?.IsAllowed(x) ?? Task.FromResult(true));
                if (!isAllowed)
                    Logger?.Debug($" -> Filtered out lobby {LobbiesCommandModule.RemoveUnityRichText(x.LobbyName)} ({x.LobbyID}) due to blacklist");
                return Program.Blacklist == null || isAllowed;
            })).ToArray();
            stopwatch.Stop();
            Logger?.Info($"Successfully fetched lobbies ({stopwatch.ElapsedMilliseconds}ms) ({filtered.Length} -> {lobbies.Length - filtered.Length} filtered out)... {(friendsOnly ? "(Friends Only)" : "(Public)")}");

            return [.. filtered];
        }
    }
}