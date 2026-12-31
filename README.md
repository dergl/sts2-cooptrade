# CoopTrade

Slay the Spire 2 mod for trading with your co-op teammates. **In development: it doesn't do anything yet.**

## Install

1. Subscribe to [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) on the Steam Workshop.
2. Download the zip from the [latest release](../../releases/latest).
3. Extract it into the game's `mods` folder, creating the folder if it's missing. To find the game: in Steam, right-click it → Manage → Browse local files.
4. Start the game.

Everyone in a lobby needs the same CoopTrade version and the same game version (currently v0.115.0).

## Build

Needs the .NET 9 SDK and MegaDot 4.5.1. Create `Directory.Build.props` (not in git) with your MegaDot path:

```xml
<Project>
  <PropertyGroup>
    <GodotPath>C:/path/to/MegaDot_v4.5.1-stable_mono_win64.exe</GodotPath>
  </PropertyGroup>
</Project>
```

Then run `dotnet publish`.

## Release

Raise `version` in `CoopTrade.json`, commit, push, then run `.\release.ps1`.
