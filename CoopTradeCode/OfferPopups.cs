using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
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
        var panel = PopupView.Notice(text);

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

    // Puts the popups above whatever was opened after them.
    public static void Raise()
    {
        if (_stack != null && GodotObject.IsInstanceValid(_stack)) _stack.MoveToFront();
    }

    public static void Show(TradeOffer offer)
    {
        var run = RunManager.Instance.State;
        var me = LocalContext.GetMe(run);
        var from = run?.GetPlayer(offer.from);
        if (me == null || from == null || NRun.Instance == null) return;

        // The same offer made twice replaces the first popup.
        var key = $"{offer.from} {offer.isPotion} {offer.slot} {offer.give} " +
            $"{string.Join(",", offer.gives)} / {string.Join(",", offer.takes)}";
        if (Open.TryGetValue(key, out var old) && GodotObject.IsInstanceValid(old)) old.QueueFree();

        var name = PlayerName(offer.from);
        PopupView.Offer view = null!;

        void Accept()
        {
            if (Trade.Current is not { } rules) return;
            if (offer.isPotion)
            {
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new AcceptPotionAction(
                    me, offer.from, offer.slot, offer.give, rules.PotionPrice, CombatManager.Instance.IsInProgress));
            }
            else
            {
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new SwapRelicsAction(
                    me, offer.from, offer.gives, offer.takes, rules.RelicRarityMatching));
            }
            view.Root.QueueFree();
        }

        void Decline()
        {
            CustomMessageWrapper.Send(new TradeDecline { to = offer.from });
            view.Root.QueueFree();
        }

        view = new PopupView.Offer(offer.isPotion ? $"{name} offers a potion" : $"{name} wants to swap",
            Accept, Decline);
        Open[key] = view.Root;

        if (offer.isPotion)
        {
            if (Trade.OfferedPotion(from, offer.slot, offer.give) is { } offered) view.AddIcon(offered.Image);
        }
        else if (Trade.OfferedRelics(from, offer.gives) is { } theirs
            && Trade.OfferedRelics(me, offer.takes) is { } mine)
        {
            var size = theirs.Count + mine.Count > 4 ? 52 : 76;
            foreach (var relic in mine) view.AddIcon(relic.Icon, size);
            view.AddWord("for");
            foreach (var relic in theirs) view.AddIcon(relic.Icon, size);
        }

        void Refresh()
        {
            if (offer.isPotion)
            {
                var potion = Trade.OfferedPotion(from, offer.slot, offer.give);
                if (potion == null)
                {
                    view.Root.QueueFree(); // used or thrown away in the meantime
                    return;
                }
                var title = potion.Title.GetFormattedText();
                if (Trade.Current is { } rules)
                    view.Set($"{title} for {rules.PotionPrice} gold",
                        Trade.PotionProblem(me, potion, rules.PotionPrice));
                else
                    view.Set(title, "Waiting for the host...");
            }
            else
            {
                var theirs = Trade.OfferedRelics(from, offer.gives);
                var mine = Trade.OfferedRelics(me, offer.takes);
                if (theirs == null || mine == null)
                {
                    view.Root.QueueFree();
                    return;
                }
                var text = $"You give {Names(mine)} and get {Names(theirs)}";
                if (Trade.Current is { } rules)
                    view.Set(text, Trade.SwapProblem(from, offer.gives, me, offer.takes, rules.RelicRarityMatching));
                else
                    view.Set(text, "Waiting for the host...");
            }
        }

        // The potion price and the relic rules come from the host.
        if (!Trade.IsHost) CustomMessageWrapper.Send(new TradeRulesRequest());

        Ui.KeepRefreshed(view.Root, Refresh);
        Stack().AddChild(view.Root);
        Refresh();
    }

    private static string Names(IEnumerable<RelicModel> relics) =>
        string.Join(", ", relics.Select(r => r.Title.GetFormattedText()));

    private static VBoxContainer Stack()
    {
        if (_stack == null || !GodotObject.IsInstanceValid(_stack))
        {
            _stack = new VBoxContainer { Name = "CoopTradeOffers", MouseFilter = Control.MouseFilterEnum.Ignore };
            _stack.AddThemeConstantOverride("separation", 12);
            _stack.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            _stack.OffsetLeft = -480;
            _stack.OffsetRight = -20;
            _stack.OffsetTop = 200;
            NRun.Instance!.GlobalUi.AddChild(_stack);
        }
        _stack.MoveToFront(); // above an open trade window
        return _stack;
    }
}
