using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace CoopTrade.CoopTradeCode;

// Adds a "Gold" button next to each teammate's panel.
[HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
public static class TradeButtonPatch
{
    private static void Postfix(NMultiplayerPlayerState __instance)
    {
        if (LocalContext.IsMe(__instance.Player)) return;

        // Added as the last child so it sits above the panel's own click area.
        var button = new Button
        {
            Name = "CoopTradeButton",
            Text = "Gold",
            Position = new Vector2(262, 14),
            Size = new Vector2(64, 36),
            FocusMode = Control.FocusModeEnum.None
        };
        button.Pressed += () => TradeWindow.Open(__instance.Player);
        __instance.AddChild(button);
    }
}
