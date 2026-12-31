# CoopTrade

Slay the Spire 2 mod for trading with your co-op teammates. **In development.**

A **Trade** button next to each teammate's health bar lets you send them gold or energy, offer them a potion, or propose a relic swap.

## Rules and exceptions

The host sets all percentages and prices in the mod settings, and they apply to everyone.

Gold and energy arrive right away. **Potions and relic swaps need the other player to accept** a popup at the right edge of the screen.

### Gold

- **Part of the gold is lost on the way:** 20% by default.
- **The received amount is rounded down.** At 20%, sending 7 gold delivers 5. You can't send so little that nothing would arrive.
- **Gifted gold doesn't count as "gaining gold"**, so it can't be farmed by passing it back and forth. Dragon Fruit gives no max HP, Bowler Hat adds no bonus, and modded effects of the same kind don't trigger either.
- **Players who can't gain gold (Ectoplasm) can't receive any.**

### Potions

- **The receiver pays gold** when accepting: 20 by default.
- The receiver needs **a free potion slot** and enough gold.
- **Players who can't get potions (Sozu) can't receive any.**
- The offer disappears if the potion is used or thrown away first.

### Energy

- **Only in combat.**
- **Part of the energy is lost on the way:** 50% by default, so sending 2 delivers 1.
- **The received amount is rounded down**, so at 50% you need at least 2 to send any.
- You can't send energy to a teammate who **is down, has ended their turn, or can't gain energy**.

### Relic swaps

- One of your relics for one of theirs, **only outside combat**.
- Swapped relics keep their counters.
- **These relics can't be swapped:**
  - relics that do something once when picked up (such as max HP or gold)
  - starter, event, ancient and pet relics
  - wax, melted, used-up and stackable relics
- You can receive a relic you already have. You then own two copies.

### Cancelled trades

A trade that's no longer possible when it goes through is cancelled, and nothing is taken. That happens if the gold, energy, potion or relic is gone by then.

In combat, a trade made during the enemy turn goes through when the next turn starts. One still waiting when the fight ends is dropped.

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
