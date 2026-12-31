using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;

namespace CoopTrade.CoopTradeCode;

// Offers from teammates and short notices, stacked at the right edge. They don't block the game.
public static class OfferPopups
{
    private static VBoxContainer? _stack;
    private static readonly Dictionary<string, Control> Open = new();

    public static string PlayerName(ulong netId) =>
        PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, netId);

    public static void Notice(string text)
    {
        if (NRun.Instance == null) return;
        var panel = Ui.Panel(440, out var box);
        box.AddChild(Ui.Text(text, 20));

        var timer = new Godot.Timer { WaitTime = 4, OneShot = true, Autostart = true };
        timer.Timeout += panel.QueueFree;
        panel.AddChild(timer);
        Stack().AddChild(panel);
    }

    public static void Send(TradeOffer offer)
    {
        CustomMessageWrapper.Send(offer);
        Notice($"Offer sent to {PlayerName(offer.to)}");
    }

    public static void Show(TradeOffer offer)
    {
        var run = RunManager.Instance.State;
        var me = LocalContext.GetMe(run);
        var from = run?.GetPlayer(offer.from);
        if (me == null || from == null || NRun.Instance == null) return;

        // The same offer made twice replaces the first popup.
        var key = $"{offer.from} {offer.isPotion} {offer.slot} {offer.give} {offer.takeSlot} {offer.take}";
        if (Open.TryGetValue(key, out var old) && GodotObject.IsInstanceValid(old)) old.QueueFree();

        var panel = Ui.Panel(440, out var box);
        Open[key] = panel;

        var description = Ui.Text("", 22);
        var icons = Ui.Row();
        var reasonText = Ui.Text("", 18);
        var accept = Ui.Button("Accept", () =>
        {
            if (offer.isPotion)
            {
                if (Trade.Current is not { } rules) return;
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new AcceptPotionAction(
                    me, offer.from, offer.slot, offer.give, rules.PotionPrice, CombatManager.Instance.IsInProgress));
            }
            else
            {
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                    new SwapRelicsAction(me, offer.from, offer.GiveRelic, offer.TakeRelic));
            }
            panel.QueueFree();
        });
        var decline = Ui.Button("Decline", () =>
        {
            CustomMessageWrapper.Send(new TradeDecline { to = offer.from });
            panel.QueueFree();
        });

        var buttons = Ui.Row();
        buttons.AddChild(accept);
        buttons.AddChild(decline);
        box.AddChild(description);
        box.AddChild(icons);
        box.AddChild(reasonText);
        box.AddChild(buttons);

        var name = PlayerName(offer.from);
        if (offer.isPotion)
        {
            if (Trade.OfferedPotion(from, offer.slot, offer.give) is { } offered)
                icons.AddChild(Ui.Icon(offered.Image));
        }
        else if (Trade.OfferedRelic(from, offer.GiveRelic) is { } theirs
            && Trade.OfferedRelic(me, offer.TakeRelic) is { } mine)
        {
            icons.AddChild(Ui.Icon(mine.Icon));
            icons.AddChild(Ui.Text("for", 20));
            icons.AddChild(Ui.Icon(theirs.Icon));
        }

        void Refresh()
        {
            string? reason;
            if (offer.isPotion)
            {
                var potion = Trade.OfferedPotion(from, offer.slot, offer.give);
                if (potion == null)
                {
                    panel.QueueFree(); // used or thrown away in the meantime
                    return;
                }
                var rules = Trade.Current;
                description.Text = $"{name} offers you {potion.Title.GetFormattedText()}"
                    + (rules is { } r ? $" for {r.PotionPrice} gold" : "");
                reason = rules is { } p ? Trade.PotionProblem(me, potion, p.PotionPrice) : "Waiting for the host...";
            }
            else
            {
                var theirs = Trade.OfferedRelic(from, offer.GiveRelic);
                var mine = Trade.OfferedRelic(me, offer.TakeRelic);
                if (theirs == null || mine == null)
                {
                    panel.QueueFree();
                    return;
                }
                description.Text = $"{name} wants to swap relics.\nYou give: {mine.Title.GetFormattedText()}"
                    + $"\nYou get: {theirs.Title.GetFormattedText()}";
                reason = Trade.SwapProblem(from, offer.GiveRelic, me, offer.TakeRelic);
            }
            reasonText.Text = reason ?? "";
            accept.Disabled = reason != null;
        }

        // The potion price comes from the host.
        if (offer.isPotion && !Trade.IsHost) CustomMessageWrapper.Send(new TradeRulesRequest());

        Ui.KeepRefreshed(panel, Refresh);
        Stack().AddChild(panel);
        Refresh();
    }

    private static VBoxContainer Stack()
    {
        if (_stack == null || !GodotObject.IsInstanceValid(_stack))
        {
            _stack = new VBoxContainer { Name = "CoopTradeOffers", MouseFilter = Control.MouseFilterEnum.Ignore };
            _stack.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            _stack.OffsetLeft = -460;
            _stack.OffsetRight = -20;
            _stack.OffsetTop = 200;
            NRun.Instance!.GlobalUi.AddChild(_stack);
        }
        _stack.MoveToFront(); // above an open trade window
        return _stack;
    }
}
