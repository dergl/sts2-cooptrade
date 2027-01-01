using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// How a list of picked relics travels between players.
public static class RelicPickPackets
{
    public static void WritePicks(this PacketWriter writer, IReadOnlyList<RelicPick> picks)
    {
        writer.WriteInt(picks.Count);
        foreach (var pick in picks)
        {
            writer.WriteInt(pick.Index);
            writer.WriteString(pick.Id);
        }
    }

    public static List<RelicPick> ReadPicks(this PacketReader reader)
    {
        var picks = new List<RelicPick>();
        for (var left = reader.ReadInt(); left > 0; left--)
            picks.Add(new RelicPick(reader.ReadInt(), reader.ReadString()));
        return picks;
    }
}
