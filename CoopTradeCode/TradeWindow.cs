using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;

namespace CoopTrade.CoopTradeCode;

public static class TradeWindow
{
    private static Control? _window;

    public static void Open(Player recipient)
    {
        var me = LocalContext.GetMe(recipient.RunState);
        if (me == null || NRun.Instance == null) return;
        Close();

        var name = PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, recipient.NetId);

        var window = new Control { Name = "CoopTradeWindow" };
        window.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        // Darkens the game and keeps clicks from reaching it.
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        window.AddChild(shade);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        window.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(560, 0) };
        var style = new StyleBoxFlat { BgColor = new Color("1d2733"), BorderColor = new Color("c9a227") };
        style.SetBorderWidthAll(3);
        style.SetCornerRadiusAll(12);
        style.SetContentMarginAll(28);
        panel.AddThemeStyleboxOverride("panel", style);
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 18);
        panel.AddChild(box);

        box.AddChild(Text($"Send gold to {name}", 34));
        var balance = Text("", 22);
        box.AddChild(balance);

        var amountRow = new HBoxContainer();
        amountRow.AddThemeConstantOverride("separation", 16);
        var slider = new HSlider
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            Step = 1,
            Rounded = true
        };
        var input = new SpinBox
        {
            Step = 1,
            Rounded = true,
            UpdateOnTextChanged = true, // our buttons don't take focus, so typing must apply immediately
            CustomMinimumSize = new Vector2(140, 0)
        };
        slider.Share(input); // both now edit the same value and range
        amountRow.AddChild(slider);
        amountRow.AddChild(input);
        box.AddChild(amountRow);

        var quickRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        foreach (var quick in new[] { 10, 25, 50, 100 })
            quickRow.AddChild(MakeButton($"{quick}", () => slider.Value = quick));
        quickRow.AddChild(MakeButton("All", () => slider.Value = me.Gold));
        box.AddChild(quickRow);

        var preview = Text("", 24);
        box.AddChild(preview);

        var buttonRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttonRow.AddThemeConstantOverride("separation", 24);
        var send = MakeButton("Send", () =>
        {
            var loss = LossPercent();
            if (loss == null) return;
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new SendGoldAction(
                me, recipient.NetId, (int)slider.Value, loss.Value, CombatManager.Instance.IsInProgress));
            Close();
        });
        buttonRow.AddChild(send);
        buttonRow.AddChild(MakeButton("Cancel", Close));
        box.AddChild(buttonRow);

        void Refresh()
        {
            balance.Text = $"You have {me.Gold} gold";
            slider.MaxValue = me.Gold;

            var amount = (int)slider.Value;
            var loss = LossPercent();
            var canReceive = GoldTrade.CanReceive(recipient);
            preview.Text = !canReceive ? $"{name} can't gain gold"
                : loss == null ? "Waiting for the host..."
                : $"{name} gets {GoldTrade.Received(amount, loss.Value)} gold ({loss}% is lost)";
            send.Disabled = !canReceive || loss == null || GoldTrade.Received(amount, loss.Value) <= 0;
        }

        slider.ValueChanged += _ => Refresh();
        me.GoldChanged += Refresh;
        TradeRules.Changed += Refresh;
        window.TreeExiting += () =>
        {
            me.GoldChanged -= Refresh;
            TradeRules.Changed -= Refresh;
        };

        _window = window;
        NRun.Instance.GlobalUi.AddChild(window);

        // Ask again every time: the host may have changed the setting.
        TradeRules.HostLossPercent = null;
        if (!GoldTrade.IsHost) CustomMessageWrapper.Send(new TradeRulesRequest());

        Refresh();
        slider.Value = Math.Min(50, me.Gold);
    }

    public static void Close()
    {
        if (_window != null && GodotObject.IsInstanceValid(_window)) _window.QueueFree();
        _window = null;
    }

    private static int? LossPercent() =>
        GoldTrade.IsHost ? GoldTrade.ConfiguredLossPercent : TradeRules.HostLossPercent;

    private static Label Text(string text, int size)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static Button MakeButton(string text, Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(80, 48),
            FocusMode = Control.FocusModeEnum.None
        };
        button.AddThemeFontSizeOverride("font_size", 22);
        button.Pressed += onPressed;
        return button;
    }
}
