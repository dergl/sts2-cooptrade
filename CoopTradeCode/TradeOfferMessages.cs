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
    public int slot;          // potions only: the sender's potion slot
    public string give = "";  // potions only: the potion
    public List<RelicPick> gives = []; // relic swaps only: the relics the sender gives
    public List<RelicPick> takes = []; // and those the sender wants back
    public ulong from;        // filled in on arrival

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
        writer.WritePicks(gives);
        writer.WritePicks(takes);
    }

    public void Deserialize(PacketReader reader)
    {
        to = reader.ReadULong();
        isPotion = reader.ReadBool();
        slot = reader.ReadInt();
        give = reader.ReadString();
        gives = reader.ReadPicks();
        takes = reader.ReadPicks();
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
