using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// Run when a teammate accepts an offered potion: it moves to them and they pay the price.
public class AcceptPotionAction(Player receiver, ulong giverId, int slot, string potionId, int price, bool inCombat)
    : GameAction
{
    public override ulong OwnerId => receiver.NetId;

    public override GameActionType ActionType =>
        inCombat ? GameActionType.CombatPlayPhaseOnly : GameActionType.NonCombat;

    protected override async Task ExecuteAction()
    {
        var giver = receiver.RunState.GetPlayer(giverId);
        var potion = giver == null ? null : Trade.OfferedPotion(giver, slot, potionId);

        // Don't check potion.IsQueued here: only the owner's game sets it, so the players would disagree.
        // If the owner is just using the potion, whichever action comes first wins and the other is cancelled.
        if (giver == null || giver == receiver || potion == null
            || Trade.PotionProblem(receiver, potion, price) != null)
        {
            Cancel();
            return;
        }

        var copy = potion.CanonicalInstance.ToMutable();
        if (price > 0) await PlayerCmd.LoseGold(price, receiver, GoldLossType.Spent);
        await PotionCmd.Discard(potion);
        await PotionCmd.TryToProcure(copy, receiver);

        if (LocalContext.IsMe(giver))
            OfferPopups.Notice($"{OfferPopups.PlayerName(receiver.NetId)} accepted your potion");
    }

    public override INetAction ToNetAction() => new NetAcceptPotionAction
    {
        giverId = giverId,
        slot = slot,
        potionId = potionId,
        price = price,
        inCombat = inCombat
    };

    public override string ToString() =>
        $"AcceptPotionAction {receiver.NetId} <- {giverId}: {potionId} in slot {slot} for {price} gold";
}

public struct NetAcceptPotionAction : INetAction
{
    public ulong giverId;
    public int slot;
    public string potionId;
    public int price;
    public bool inCombat;

    public GameAction ToGameAction(Player player)
    {
        // The host's price replaces whatever the receiver had.
        var hostPrice = Trade.IsHost ? Trade.Configured.PotionPrice : price;
        return new AcceptPotionAction(player, giverId, slot, potionId, hostPrice, inCombat);
    }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(giverId);
        writer.WriteInt(slot);
        writer.WriteString(potionId);
        writer.WriteInt(price);
        writer.WriteBool(inCombat);
    }

    public void Deserialize(PacketReader reader)
    {
        giverId = reader.ReadULong();
        slot = reader.ReadInt();
        potionId = reader.ReadString();
        price = reader.ReadInt();
        inCombat = reader.ReadBool();
    }
}
