using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// Run when a teammate accepts a relic swap.
public class SwapRelicsAction(Player acceptor, ulong proposerId, IReadOnlyList<RelicPick> proposerPicks,
    IReadOnlyList<RelicPick> acceptorPicks, bool matchRarity) : GameAction
{
    public override ulong OwnerId => acceptor.NetId;

    public override GameActionType ActionType => GameActionType.NonCombat;

    protected override async Task ExecuteAction()
    {
        var proposer = acceptor.RunState.GetPlayer(proposerId);

        if (proposer == null || proposer == acceptor
            || Trade.SwapProblem(proposer, proposerPicks, acceptor, acceptorPicks, matchRarity) != null)
        {
            Cancel();
            return;
        }

        var theirs = Trade.OfferedRelics(proposer, proposerPicks)!;
        var mine = Trade.OfferedRelics(acceptor, acceptorPicks)!;

        // Copies keep each relic's saved state, such as counters.
        var forAcceptor = theirs.Select(Copy).ToList();
        var forProposer = mine.Select(Copy).ToList();
        await Exchange(proposer, theirs, forProposer, proposerPicks.Min(p => p.Index));
        await Exchange(acceptor, mine, forAcceptor, acceptorPicks.Min(p => p.Index));

        if (LocalContext.IsMe(proposer))
            OfferPopups.Notice($"{OfferPopups.PlayerName(acceptor.NetId)} accepted your relic swap");
    }

    private static RelicModel Copy(RelicModel relic) => RelicModel.FromSerializable(relic.ToSerializable());

    // The new relics take the place of the first one given away.
    private static async Task Exchange(Player owner, List<RelicModel> gone, List<RelicModel> received, int index)
    {
        foreach (var relic in gone) await RelicCmd.Remove(relic);
        foreach (var relic in received) await RelicCmd.Obtain(relic, owner, index++);
    }

    public override INetAction ToNetAction() => new NetSwapRelicsAction
    {
        proposerId = proposerId,
        proposerPicks = [..proposerPicks],
        acceptorPicks = [..acceptorPicks],
        matchRarity = matchRarity
    };

    public override string ToString() =>
        $"SwapRelicsAction {proposerId} {string.Join(", ", proposerPicks)} <-> " +
        $"{acceptor.NetId} {string.Join(", ", acceptorPicks)}";
}

public struct NetSwapRelicsAction : INetAction
{
    public ulong proposerId;
    public List<RelicPick> proposerPicks;
    public List<RelicPick> acceptorPicks;
    public bool matchRarity;

    public GameAction ToGameAction(Player player) =>
        new SwapRelicsAction(player, proposerId, proposerPicks, acceptorPicks, matchRarity);

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(proposerId);
        writer.WritePicks(proposerPicks);
        writer.WritePicks(acceptorPicks);
        writer.WriteBool(matchRarity);
    }

    public void Deserialize(PacketReader reader)
    {
        proposerId = reader.ReadULong();
        proposerPicks = reader.ReadPicks();
        acceptorPicks = reader.ReadPicks();
        matchRarity = reader.ReadBool();
    }
}
