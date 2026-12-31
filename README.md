# CoopTrade

Slay the Spire 2 mod for trading with your co-op teammates. **In development.**

So far: a **Gold** button next to each teammate's panel sends them gold.

## Rules and exceptions

- **Part of the gold is lost on the way:** 20% by default. The host sets the percentage in the mod settings, and it applies to everyone.
- **The received amount is rounded down.** At 20%, sending 7 gold delivers 5. You can't send so little that nothing would arrive.
- **Gifted gold doesn't count as "gaining gold"**, so it can't be farmed by passing it back and forth. Dragon Fruit gives no max HP, Bowler Hat adds no bonus, and modded effects of the same kind don't trigger either.
- **Players who can't gain gold (Ectoplasm) can't receive any.**
- **If you spend the gold before the send goes through,** the send is cancelled.
- **In combat,** a send made during the enemy turn goes through when the next turn starts. A send still waiting when the fight ends is dropped, and you keep your gold.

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

## Test multiplayer alone

`.\mp-test.ps1` opens a host and a client window on one PC, using separate throwaway saves. Add `-AllMods` to include your other enabled Workshop mods.

## Release

Raise `version` in `CoopTrade.json`, commit, push, then run `.\release.ps1`.
