using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace CoopTrade.CoopTradeCode;

// Adds a "Trade" button to each teammate's panel, just past the end of the health bar.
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
            Text = "Trade",
            Size = new Vector2(56, 26),
            FocusMode = Control.FocusModeEnum.None
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.Pressed += () => TradeWindow.Open(__instance.Player);
        __instance.AddChild(button);

        // The health bar grows with max HP, so follow its right end.
        var healthBar = __instance._healthBar.HpBarContainer;

        void Place()
        {
            var end = healthBar.GetGlobalTransform() * new Vector2(healthBar.Size.X, healthBar.Size.Y / 2);
            var local = __instance.GetGlobalTransform().AffineInverse() * end;
            button.Position = local + new Vector2(10, -button.Size.Y / 2);
        }

        healthBar.ItemRectChanged += Place;
        Callable.From(Place).CallDeferred(); // the layout isn't final yet during _Ready
    }
}
