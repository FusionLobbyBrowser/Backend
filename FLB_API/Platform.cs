using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;

using FLB_API.Discord.Commands;
using FLB_API.Managers;

using FusionAPI;
using FusionAPI.Data.Containers;

using ILogger = FusionAPI.Data.Interfaces.ILogger;

namespace FLB_API
{
    public class Platform
    {
        public PlatformType Type { get; set; }

        public ILogger? Logger { get; set; }

        public Fusion? Client { get; set; }

        public bool? AutoReInit { get; set; }

        private Dictionary<string, string>? _metadata;

        public LobbyList? Lobbies { get; set; }

        public Platform(Fusion client, ILogger? logger, PlatformType type, bool autoReInit = true)
        {
            Client = client;
            Logger = logger;
            Type = type;
            AutoReInit = autoReInit;
        }

        public Platform(Fusion client, PlatformType type, ILogger.LogLevel level = ILogger.LogLevel.Info, bool autoReInit = true)
        {
            Client = client;
            Logger = new Logger(level, Enum.GetName(type) ?? "N/A");
            Type = type;
            AutoReInit = autoReInit;
        }

        public async Task Init(Dictionary<string, string>? metadata = null)
        {
            _metadata = metadata;

            if (Client != null)
                await Client.Initialize(Logger, metadata);
        }

        public static async Task<Platform> CreateAndInit(Fusion client, PlatformType type, ILogger.LogLevel level = ILogger.LogLevel.Info, bool autoReInit = true, Dictionary<string, string>? metadata = null)
        {
            var platform = new Platform(client, type, level, autoReInit);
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

    /// <summary>
    /// The platform to fetch the lobbies from
    /// </summary>
    [Description("The platform to fetch the lobbies from")]
    [DefaultValue(All)]
    public enum PlatformType
    {
        /// <summary>
        /// Fetch lobbies from all platforms (Steam and Epic)
        /// </summary>
        [Description("Fetch lobbies from all platforms (Steam and Epic)")]
        All,

        /// <summary>
        /// Fetch lobbies from only Steam
        /// </summary>
        [Description("Fetch lobbies from only Steam")]
        Steam,

        /// <summary>
        /// Fetch lobbies from only Epic Games
        /// </summary>
        [Description("Fetch lobbies from only Epic Games")]
        Epic
    }
}