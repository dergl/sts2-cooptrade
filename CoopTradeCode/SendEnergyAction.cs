using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace CoopTrade.CoopTradeCode;

// Gives some of the sender's unused energy to a teammate. Part of it is lost on the way.
public class SendEnergyAction(Player sender, ulong recipientId, int amount, int lossPercent) : GameAction
{
    public override ulong OwnerId => sender.NetId;

    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        var recipient = sender.RunState.GetPlayer(recipientId);

        // Checked again here: energy may have been used, or the teammate may have ended their turn.
        if (recipient == null || recipient == sender
            || Trade.EnergyProblem(sender, recipient, amount, lossPercent) != null)
        {
            Cancel();
            return;
        }

        await PlayerCmd.LoseEnergy(amount, sender);
        await PlayerCmd.GainEnergy(Trade.EnergyReceived(amount, lossPercent), recipient);
    }

    public override INetAction ToNetAction() => new NetSendEnergyAction
    {
        recipientId = recipientId,
        amount = amount,
        lossPercent = lossPercent
    };

    public override string ToString() =>
        $"SendEnergyAction {sender.NetId} -> {recipientId}: {amount} energy, {lossPercent}% lost";
}

public struct NetSendEnergyAction : INetAction
{
    public ulong recipientId;
    public int amount;
    public int lossPercent;

    public GameAction ToGameAction(Player player)
    {
        // The host's penalty replaces whatever the sender had.
        var loss = Trade.IsHost ? Trade.Configured.EnergyLossPercent : lossPercent;
        return new SendEnergyAction(player, recipientId, amount, loss);
    }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(recipientId);
        writer.WriteInt(amount);
        writer.WriteInt(lossPercent);
    }

    public void Deserialize(PacketReader reader)
    {
        recipientId = reader.ReadULong();
        amount = reader.ReadInt();
        lossPercent = reader.ReadInt();
    }
}
