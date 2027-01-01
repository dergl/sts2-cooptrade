using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace CoopTrade.CoopTradeCode;

// The host's settings, which apply to everyone.
public record struct Rules(int GoldLossPercent, int PotionPrice, int EnergyLossPercent, bool RelicRarityMatching);

// One particular relic of a player: its position in their relic bar, and its ID as a check.
public record struct RelicPick(int Index, string Id);

// The rules of each trade. The "Problem" methods return why a trade isn't possible, or null if it is.
// They are used both by the windows and when the trade runs, so they must only depend on synced state.
public static class Trade
{
    public static bool IsHost => RunManager.Instance.NetService.Type == NetGameType.Host;

    // Only meaningful on the host.
    public static Rules Configured => new(
        Math.Clamp((int)Math.Round(TradeConfig.GoldLossPercent), 0, 100),
        Math.Max(0, (int)Math.Round(TradeConfig.PotionGoldPrice)),
        Math.Clamp((int)Math.Round(TradeConfig.EnergyLossPercent), 0, 100),
        TradeConfig.RelicRarityMatching);

    // What a client was last told by the host.
    public static Rules? FromHost { get; set; }

    // Null on a client that is still waiting for the host's answer.
    public static Rules? Current => IsHost ? Configured : FromHost;

    // A downed player (a ghost, with Ghost Mode) can neither give nor get anything. Worded for the sender.
    private static string? DownProblem(Player sender, Player recipient) =>
        sender.Creature.IsDead ? "You are down"
        : recipient.Creature.IsDead ? "They are down"
        : null;

    // Gold

    public static int GoldReceived(int amount, int lossPercent) => amount * (100 - lossPercent) / 100;

    public static string? GoldProblem(Player sender, Player recipient, int amount, int lossPercent)
    {
        if (DownProblem(sender, recipient) is { } down) return down;
        // Ectoplasm and anything like it
        if (Hook.ModifyGoldGained(recipient.RunState, recipient.Creature.CombatState, 1m, recipient, out _) <= 0m)
            return "They can't gain gold";
        if (amount > sender.Gold) return "You don't have that much gold";
        if (GoldReceived(amount, lossPercent) <= 0) return "Nothing would arrive";
        return null;
    }

    // Potions

    // The potion an offer is about, or null if it has been used or thrown away since.
    public static PotionModel? OfferedPotion(Player owner, int slot, string potionId)
    {
        var potion = slot >= 0 && slot < owner.PotionSlots.Count ? owner.PotionSlots[slot] : null;
        return potion?.Id.Entry == potionId ? potion : null;
    }

    // Worded neutrally: both the giver and the receiver get to see these.
    public static string? PotionProblem(Player receiver, PotionModel potion, int price)
    {
        if (potion.Owner.Creature.IsDead || receiver.Creature.IsDead) return "Not while someone is down";
        // Sozu and anything like it
        if (!Hook.ShouldProcurePotion(receiver.RunState, receiver.Creature.CombatState, potion, receiver))
            return "Potions can't be received";
        if (!receiver.HasOpenPotionSlots) return "No free potion slot";
        if (price > receiver.Gold) return "Not enough gold to pay for it";
        return null;
    }

    // Energy

    public static int EnergyReceived(int amount, int lossPercent) => amount * (100 - lossPercent) / 100;

    // The least energy to send so that "received" arrives. Only valid below 100% loss.
    public static int EnergyNeeded(int received, int lossPercent) =>
        (received * 100 + 99 - lossPercent) / (100 - lossPercent);

    public static string? EnergyProblem(Player sender, Player recipient, int amount, int lossPercent)
    {
        var combat = recipient.Creature.CombatState;
        if (!CombatManager.Instance.IsInProgress || combat == null
            || sender.PlayerCombatState == null || recipient.PlayerCombatState == null)
            return "Only possible in combat";
        if (DownProblem(sender, recipient) is { } down) return down;
        // It would be wasted: energy is refilled at the start of the next turn.
        if (CombatManager.Instance.IsPlayerReadyToEndTurn(recipient)) return "They have ended their turn";
        var received = EnergyReceived(amount, lossPercent);
        if (received <= 0 || amount > sender.PlayerCombatState.Energy) return "You don't have enough energy";
        if (Hook.ModifyEnergyGain(combat, recipient, received, out _) <= 0m) return "They can't gain energy";
        return null;
    }

    // Relics

    // The relic an offer is about, or null if it is no longer where it was. A player can have two copies
    // of a relic, with different counters, so the name alone doesn't say which one is meant.
    public static RelicModel? OfferedRelic(Player owner, RelicPick pick)
    {
        var relic = pick.Index >= 0 && pick.Index < owner.Relics.Count ? owner.Relics[pick.Index] : null;
        return relic?.Id.Entry == pick.Id ? relic : null;
    }

    // All relics a side of a swap is about, or null if there are none, one is listed twice or one is gone.
    public static List<RelicModel>? OfferedRelics(Player owner, IReadOnlyList<RelicPick> picks)
    {
        if (picks.Count == 0 || picks.Select(p => p.Index).Distinct().Count() != picks.Count) return null;
        var relics = picks.Select(p => OfferedRelic(owner, p)).OfType<RelicModel>().ToList();
        return relics.Count == picks.Count ? relics : null;
    }

    // What a relic is worth when rarities have to match. 0 for those that are never swapped.
    public static int RelicValue(RelicModel relic) => relic switch
    {
        // The Fake Merchant's relics are event relics, but weak.
        FakeAnchor or FakeBloodVial or FakeHappyFlower or FakeLeesWaffle or FakeMango or FakeMerchantsRug
            or FakeOrichalcum or FakeSneckoEye or FakeStrikeDummy or FakeVenerableTeaSet => 1,
        _ => relic.Rarity switch
        {
            RelicRarity.Common => 1,
            RelicRarity.Uncommon or RelicRarity.Shop or RelicRarity.Event => 2,
            RelicRarity.Rare => 4,
            _ => 0
        }
    };

    public static string? RelicBlocked(RelicModel relic)
    {
        if (relic.IsUsedUp) return "Used up";
        if (relic.IsWax || relic.IsMelted) return "Wax and melted relics can't be swapped";
        if (relic.IsStackable) return "Stackable relics can't be swapped";
        // The game doesn't flag every relic that does something on pickup (Signet Ring, for one),
        // so also block any relic with its own pickup code.
        var onPickup = relic.GetType().GetMethod(nameof(RelicModel.AfterObtained), Type.EmptyTypes)!;
        if (relic.HasUponPickupEffect || onPickup.DeclaringType != typeof(RelicModel))
            return "Has a one-time effect";
        if (relic.SpawnsPets) return "Pet relics can't be swapped";
        // Starter and ancient relics. The game's own trading events also leave out event relics.
        if (RelicValue(relic) == 0) return "Starter and ancient relics can't be swapped";
        return null;
    }

    // With matching, both sides have to be worth the same. Without it, it is one relic for one.
    public static string? SwapProblem(Player proposer, IReadOnlyList<RelicPick> proposerPicks,
        Player acceptor, IReadOnlyList<RelicPick> acceptorPicks, bool matchRarity)
    {
        if (CombatManager.Instance.IsInProgress) return "Only possible outside combat";
        var theirs = OfferedRelics(proposer, proposerPicks);
        var mine = OfferedRelics(acceptor, acceptorPicks);
        if (theirs == null || mine == null) return "No longer available";
        if (theirs.Concat(mine).Select(RelicBlocked).FirstOrDefault(why => why != null) is { } blocked)
            return blocked;
        if (!matchRarity)
            return theirs.Count == 1 && mine.Count == 1 ? null : "Only one relic for one";
        var (given, taken) = (theirs.Sum(RelicValue), mine.Sum(RelicValue));
        return given == taken ? null : $"Points don't match: {given} for {taken}";
    }
}
