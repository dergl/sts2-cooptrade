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
public class SwapRelicsAction(Player acceptor, ulong proposerId, RelicPick proposerPick, RelicPick acceptorPick)
    : GameAction
{
    public override ulong OwnerId => acceptor.NetId;

    public override GameActionType ActionType => GameActionType.NonCombat;

    protected override async Task ExecuteAction()
    {
        var proposer = acceptor.RunState.GetPlayer(proposerId);

        if (proposer == null || proposer == acceptor
            || Trade.SwapProblem(proposer, proposerPick, acceptor, acceptorPick) != null)
        {
            Cancel();
            return;
        }

        var theirs = Trade.OfferedRelic(proposer, proposerPick)!;
        var mine = Trade.OfferedRelic(acceptor, acceptorPick)!;

        // Copies keep each relic's saved state, such as counters.
        var forAcceptor = RelicModel.FromSerializable(theirs.ToSerializable());
        var forProposer = RelicModel.FromSerializable(mine.ToSerializable());
        await RelicCmd.Replace(theirs, forProposer);
        await RelicCmd.Replace(mine, forAcceptor);

        if (LocalContext.IsMe(proposer))
            OfferPopups.Notice($"{OfferPopups.PlayerName(acceptor.NetId)} accepted your relic swap");
    }

    public override INetAction ToNetAction() => new NetSwapRelicsAction
    {
        proposerId = proposerId,
        proposerPick = proposerPick,
        acceptorPick = acceptorPick
    };

    public override string ToString() =>
        $"SwapRelicsAction {proposerId} {proposerPick} <-> {acceptor.NetId} {acceptorPick}";
}

public struct NetSwapRelicsAction : INetAction
{
    public ulong proposerId;
    public RelicPick proposerPick;
    public RelicPick acceptorPick;

    public GameAction ToGameAction(Player player) =>
        new SwapRelicsAction(player, proposerId, proposerPick, acceptorPick);

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(proposerId);
        writer.WriteInt(proposerPick.Index);
        writer.WriteString(proposerPick.Id);
        writer.WriteInt(acceptorPick.Index);
        writer.WriteString(acceptorPick.Id);
    }

    public void Deserialize(PacketReader reader)
    {
        proposerId = reader.ReadULong();
        proposerPick = new RelicPick(reader.ReadInt(), reader.ReadString());
        acceptorPick = new RelicPick(reader.ReadInt(), reader.ReadString());
    }
}
