using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// Runs on every player's machine, in the same order, so it must only depend on synced state.
public class SendGoldAction(Player sender, ulong recipientId, int amount, int lossPercent, bool inCombat) : GameAction
{
    public override ulong OwnerId => sender.NetId;

    public override GameActionType ActionType =>
        inCombat ? GameActionType.CombatPlayPhaseOnly : GameActionType.NonCombat;

    protected override async Task ExecuteAction()
    {
        var recipient = sender.RunState.GetPlayer(recipientId);
        var received = GoldTrade.Received(amount, lossPercent);

        // Gold may have been spent between clicking "Send" and now.
        if (recipient == null || recipient == sender || amount <= 0 || amount > sender.Gold
            || received <= 0 || !GoldTrade.CanReceive(recipient))
        {
            Cancel();
            return;
        }

        await PlayerCmd.LoseGold(amount, sender);

        // Added directly instead of through PlayerCmd.GainGold, so gifts don't trigger relics like
        // Dragon Fruit or Bowler Hat, which could be farmed by passing gold back and forth.
        var history = recipient.RunState.CurrentMapPointHistoryEntry?.GetEntry(recipient.NetId);
        if (history != null) history.GoldGained += received;
        recipient.Gold += received;
    }

    public override INetAction ToNetAction() => new NetSendGoldAction
    {
        recipientId = recipientId,
        amount = amount,
        lossPercent = lossPercent,
        inCombat = inCombat
    };

    public override string ToString() =>
        $"SendGoldAction {sender.NetId} -> {recipientId}: {amount} gold, {lossPercent}% lost";
}

public struct NetSendGoldAction : INetAction
{
    public ulong recipientId;
    public int amount;
    public int lossPercent;
    public bool inCombat;

    public GameAction ToGameAction(Player player)
    {
        // The host rebuilds each client's request here before passing it on to everyone,
        // so this replaces whatever penalty the sender had with the host's.
        var loss = GoldTrade.IsHost ? GoldTrade.ConfiguredLossPercent : lossPercent;
        return new SendGoldAction(player, recipientId, amount, loss, inCombat);
    }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(recipientId);
        writer.WriteInt(amount);
        writer.WriteInt(lossPercent);
        writer.WriteBool(inCombat);
    }

    public void Deserialize(PacketReader reader)
    {
        recipientId = reader.ReadULong();
        amount = reader.ReadInt();
        lossPercent = reader.ReadInt();
        inCombat = reader.ReadBool();
    }
}
