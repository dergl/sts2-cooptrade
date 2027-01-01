# CoopTrade

Slay the Spire 2 mod for trading with your co-op teammates. **In development.**

A **Trade** button next to each teammate's health bar lets you send them gold or energy, offer them a potion, or propose a relic swap.

## Install

Everyone in the lobby has to do this.

1. **Match the game version.** CoopTrade needs v0.115.0 or newer, and everyone needs the same version. If yours is older, try the beta: in Steam, right-click the game → Properties → Betas → choose `public-beta`.
2. **Subscribe** to [CoopTrade on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867542512) and to [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127), which CoopTrade needs.
3. **Start the game.** The first time you use mods, it asks "Load Mods?". Press **Load Mods**; the game closes, then start it again.

CoopTrade is now listed under Settings → Mod Settings. In a multiplayer run, a **Trade** button appears next to each teammate's health bar.

Steam installs updates for you. If you installed CoopTrade by hand before, delete its folder in `mods` first: two copies cause an error.

**Your progress:** modded games use separate save files. When you first play with mods, the game copies your progress over. From then on, modded and unmodded progress are separate.

### Manual install (without the CoopTrade Workshop item)

Use this instead of subscribing to CoopTrade. You still need BaseLib and the right game version.

1. **Download** `CoopTrade-….zip` from the [latest release](../../releases/latest). Take that file, not "Source code".
2. **Find the game folder:** in Steam, right-click the game → Manage → Browse local files. Create a folder called `mods` there if there isn't one.
3. **Extract** the zip into `mods`.

To update, delete the old CoopTrade folder in `mods` and extract the new zip.

## Rules and exceptions

The host sets all percentages, prices and the relic rule in the mod settings, and they apply to everyone.

Gold and energy arrive right away. **Potions and relic swaps need the other player to accept** a popup at the right edge of the screen.

**A player who is down** can't send or receive anything until they are back.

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
- You can't send energy to a teammate who **has ended their turn or can't gain energy**.

### Relic swaps

- Your relics for theirs, **only outside combat**.
- **Rarity matching** is on by default. Relics are worth points, and both sides must be equal:

  | Rarity | Points |
  |---|---|
  | Common, and the Fake Merchant's relics | 1 |
  | Uncommon, shop, other events | 2 |
  | Rare | 4 |

  So a rare goes for a rare, 2 uncommons or 4 commons (or 1 uncommon and 2 commons). An uncommon goes for an uncommon or 2 commons.
- With rarity matching off, it is one relic for one, of any rarity.
- Swapped relics keep their counters.
- **These relics can't be swapped:**
  - relics that do something once when picked up (such as max HP or gold)
  - starter, ancient and pet relics
  - wax, melted and used-up relics, and the Circlet
- You can receive a relic you already have. You then own two copies.

### Cancelled trades

A trade that's no longer possible when it goes through is cancelled, and nothing is taken. That happens if the gold, energy, potion or relic is gone by then.

In combat, a trade made during the enemy turn goes through when the next turn starts. One still waiting when the fight ends is dropped.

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

`.\mp-test.ps1` builds CoopTrade, opens a host and a client window on one PC using separate throwaway saves, and removes the build from `mods` afterwards. Add `-AllMods` to include your other enabled Workshop mods.

## Release

Raise `version` in `CoopTrade.json`, commit, push, then run `.\release.ps1`.
