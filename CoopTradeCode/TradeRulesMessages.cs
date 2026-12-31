using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// A client asks the host which penalty applies, so the trade window can show it.
public class TradeRulesRequest : ICustomMessage
{
    public bool ShouldBroadcast => false;

    public void HandleMessage(ulong senderId)
    {
        if (GoldTrade.IsHost)
            CustomMessageWrapper.Send(new TradeRules { lossPercent = GoldTrade.ConfiguredLossPercent });
    }

    public void Serialize(PacketWriter writer) { }

    public void Deserialize(PacketReader reader) { }
}

// The host's answer.
public class TradeRules : ICustomMessage
{
    public static int? HostLossPercent { get; set; }
    public static event Action? Changed;

    public int lossPercent;

    public bool ShouldBroadcast => false;

    public void HandleMessage(ulong senderId)
    {
        HostLossPercent = lossPercent;
        Changed?.Invoke();
    }

    public void Serialize(PacketWriter writer) => writer.WriteInt(lossPercent);

    public void Deserialize(PacketReader reader) => lossPercent = reader.ReadInt();
}
