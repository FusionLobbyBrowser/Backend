<div align="center">
<img align="center" src="Icon.png" width="128px" height="128px" />
<h1 align="center"> FLB | Backend</h1>

<a href="https://app.fossa.com/projects/git%2Bgithub.com%2FFusionLobbyBrowser%2FBackend?ref=badge_small">![FOSSA Status](https://app.fossa.com/api/projects/git%2Bgithub.com%2FFusionLobbyBrowser%2FBackend.svg?type=small)</a>
<a href="https://github.com/FusionLobbyBrowser/Backend/actions/workflows/deploy.yml">![GitHub Actions Workflow Status](https://img.shields.io/github/actions/workflow/status/FusionLobbyBrowser/Backend/deploy.yml)
</a>

</div>

An ASP.NET application that hosts the API used by the Fusion Lobby Browser (FLB) website to fetch the actual data regarding lobbies.

This repo consists of two projects:

- **FusionAPI** - a .NET libray that serves as a foundation and handles the fetching of lobbies from Steam and Epic Online Services (EOS)
- **FLB_API** - an ASP.NET application that exposes the lobbies to the Internet

## Build

The project has been tested and built to work on two platforms - Windows x64 and Linux arm64, other platforms may not work due to the EOS SDK. Support for other platforms may get implemented in the future.

Please be aware that this project uses `SixLabors.ImageSharp` which is licensed under the [Six Labors Split License, Version 1.0](https://github.com/SixLabors/ImageSharp/blob/main/LICENSE) and require a **Six Labors license key** to use which [you may request for here](https://licensing.sixlabors.com/). The library is required due to a bug in the ModIO API and the dependency may be not used in the future.

## Configuration Files

When running the app, several configuration files will be created.

### `settings.json`

The general and main one - `settings.json`, contains the necessary configuration for the app to function, such as:

- ModIO Authentication
- Steam Web API Key & SteamKit authentication
- IMAP Authentication (for SteamKit & ModIO)
- Discord Bot configuration

A more in-depth explanation of the configuration may be done later, for now refer to the setup screen.

**When opening the app for the first time, you will be guided through the setup. If you did not receive the screen, you can use the command line argument (See section below).**

### `blacklistedUsers.json`

This contains the list of players that are blacklisted from having their lobbies displayed. These players may still be displayed in the players list of other lobbies.

Example entry:

```json
{
    "username": "Daytrip",
    "reason": "Malicious Client Use",
    "games": [
        {
            "game": "BONELAB"
        }
        ],
        "platforms": [
            {
                "platformID": 76561198889496180,
                "platform": "Steam"
            }
        ]
    },
```

The app also fetches the bans from [Fusion-Lists](https://github.com/Lakatrazz/Fusion-Lists/blob/main/globalBans.json) so the structure is the same, which may be changed in the future.

### `blacklistedWords.json`

This contains the list of words that if matched with a lobby name, will prevent the lobby from being provided by the API. There are several match types:

- `Contains` - This checks if the lobby name has a provided match (may match within words, so for example if match is `test` and the checked word is `testing`, it will prevent the lobby from being displayed)
- `WholeWord` - This checks if the lobby name has a provided word (does not match within words, must be a full word not a part of it)
- `RegEx` - This checks if the lobby name matches a provided RegEx pattern.

Example entry:

```json
{ 
    "match": "tcc",
    "type": "contains"
},
```

### `Local/thumbnails.json`

This can be found in the `Local` subdirectory in the project. This file contains entries of all barcodes & titles corresponding to a file/thumbnail. Example entry:

```json
{
    "barcodes": [
        "SLZ.BONELAB.Core.Avatar.PeasantFemaleA",
        "c3534c5a-10bf-48e9-beca-4ca850656173",
        "c3534c5a-2236-4ce5-9385-34a850656173",
        "c3534c5a-87a3-48b2-87cd-f0a850656173",
        "c3534c5a-f12c-44ef-b953-b8a850656173",
        "c3534c5a-3763-4ddf-bd86-6ca850656173"
    ],
    "titles": [ "Peasant" ],
    "fileName": "Peasant.webp"
},
```

The file is checked every 15 minutes so changes won't immiediately be propagated

## Command line arguments

There are several arguments that you can provide when starting the app

- `--help` - Shows all of the available command line arguments
- `--version` - Displays the version of the app
- `--logLevel` - Set the log level for the application, this only affects the console output (Values: Debug, Info, Warning, Error)
- `--steamHandler` - Set the Steam handler to use for Steam authentication (SteamKit or Steamworks)
- `--config` - Path to the config file to use
- `--setup` - Start the setup process regardless of whether the configuration has already been set up
- `--no-discord` - Prevents the discord bot from being initialized

## Credits

[@HAHOOS](https://github.com/HAHOOS) - Currently maintaining the whole project and website!

[@Checkerb0ard](https://github.com/Checkerb0ard) - Helped with the implementation of EOS support!

## Licenses

[![FOSSA Status](https://app.fossa.com/api/projects/git%2Bgithub.com%2FFusionLobbyBrowser%2FBackend.svg?type=large&issueType=license)](https://app.fossa.com/projects/git%2Bgithub.com%2FFusionLobbyBrowser%2FBackend?ref=badge_large&issueType=license)
