using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// A client asks the host which rules apply, so the windows can show them.
public class TradeRulesRequest : ICustomMessage
{
    public bool ShouldBroadcast => false;

    public void HandleMessage(ulong senderId)
    {
        if (Trade.IsHost) CustomMessageWrapper.Send(new TradeRulesReply { rules = Trade.Configured });
    }

    public void Serialize(PacketWriter writer) { }

    public void Deserialize(PacketReader reader) { }
}

// The host's answer.
public class TradeRulesReply : ICustomMessage
{
    public Rules rules;

    public bool ShouldBroadcast => false;

    public void HandleMessage(ulong senderId) => Trade.FromHost = rules;

    public void Serialize(PacketWriter writer)
    {
        writer.WriteInt(rules.GoldLossPercent);
        writer.WriteInt(rules.PotionPrice);
        writer.WriteInt(rules.EnergyLossPercent);
        writer.WriteBool(rules.RelicRarityMatching);
    }

    public void Deserialize(PacketReader reader) =>
        rules = new Rules(reader.ReadInt(), reader.ReadInt(), reader.ReadInt(), reader.ReadBool());
}
