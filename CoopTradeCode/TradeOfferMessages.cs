using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// "Would you like this potion?" or "Shall we swap these relics?"
// An offer changes nothing by itself; accepting it starts a synced action.
public class TradeOffer : ICustomMessage
{
    public ulong to;
    public bool isPotion;
    public int slot;          // where the sender has it: potion slot, or position in the relic bar
    public string give = "";  // the potion or relic the sender gives
    public int takeSlot;      // relic swaps only: the relic the sender wants back
    public string take = "";
    public ulong from;        // filled in on arrival

    public RelicPick GiveRelic => new(slot, give);
    public RelicPick TakeRelic => new(takeSlot, take);

    // Clients only talk to the host, which passes this on.
    public bool ShouldBroadcast => true;

    public void HandleMessage(ulong senderId)
    {
        if (to != LocalContext.NetId) return;
        from = senderId;
        OfferPopups.Show(this);
    }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(to);
        writer.WriteBool(isPotion);
        writer.WriteInt(slot);
        writer.WriteString(give);
        writer.WriteInt(takeSlot);
        writer.WriteString(take);
    }

    public void Deserialize(PacketReader reader)
    {
        to = reader.ReadULong();
        isPotion = reader.ReadBool();
        slot = reader.ReadInt();
        give = reader.ReadString();
        takeSlot = reader.ReadInt();
        take = reader.ReadString();
    }
}

public class TradeDecline : ICustomMessage
{
    public ulong to;

    public bool ShouldBroadcast => true;

    public void HandleMessage(ulong senderId)
    {
        if (to == LocalContext.NetId)
            OfferPopups.Notice($"{OfferPopups.PlayerName(senderId)} declined your offer");
    }

    public void Serialize(PacketWriter writer) => writer.WriteULong(to);

    public void Deserialize(PacketReader reader) => to = reader.ReadULong();
}
