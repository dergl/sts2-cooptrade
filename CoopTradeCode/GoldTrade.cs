using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace CoopTrade.CoopTradeCode;

public static class GoldTrade
{
    public static bool IsHost => RunManager.Instance.NetService.Type == NetGameType.Host;

    // Only meaningful on the host.
    public static int ConfiguredLossPercent => Math.Clamp((int)Math.Round(TradeConfig.GoldLossPercent), 0, 100);

    public static int Received(int amount, int lossPercent) => amount * (100 - lossPercent) / 100;

    // False for players who can't gain gold at all (Ectoplasm).
    public static bool CanReceive(Player player) =>
        Hook.ModifyGoldGained(player.RunState, player.Creature.CombatState, 1m, player, out _) > 0m;
}
