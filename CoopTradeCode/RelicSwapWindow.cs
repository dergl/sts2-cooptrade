using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;

namespace CoopTrade.CoopTradeCode;

// Pick one of your relics and one of theirs, then offer the swap.
public static class RelicSwapWindow
{
    public static void Open(Player other)
    {
        var me = LocalContext.GetMe(other.RunState);
        if (me == null) return;

        var name = OfferPopups.PlayerName(other.NetId);
        var window = Ui.Modal(780, out var box);
        box.AddChild(Ui.Text($"Swap relics with {name}", 34));

        RelicPick? give = null;
        RelicPick? take = null;
        var preview = Ui.Text("", 22);
        var offer = Ui.Button("Offer swap", () =>
        {
            OfferPopups.Send(new TradeOffer
            {
                to = other.NetId,
                slot = give!.Value.Index,
                give = give.Value.Id,
                takeSlot = take!.Value.Index,
                take = take.Value.Id
            });
            Ui.CloseModal();
        });

        void Refresh()
        {
            var problem = give is { } mine && take is { } theirs
                ? Trade.SwapProblem(me, mine, other, theirs)
                : "Pick one of your relics and one of theirs";
            preview.Text = problem
                ?? $"Your {Trade.OfferedRelic(me, give!.Value)!.Title.GetFormattedText()} for their "
                + Trade.OfferedRelic(other, take!.Value)!.Title.GetFormattedText();
            offer.Disabled = problem != null;
        }

        box.AddChild(Ui.Text("You give", 24));
        box.AddChild(Picker(me, pick => { give = pick; Refresh(); }));
        box.AddChild(Ui.Text("You get", 24));
        box.AddChild(Picker(other, pick => { take = pick; Refresh(); }));
        box.AddChild(preview);

        var buttons = Ui.Row();
        buttons.AddChild(offer);
        buttons.AddChild(Ui.Button("Back", () => TradeWindow.Open(other)));
        buttons.AddChild(Ui.Button("Close", Ui.CloseModal));
        box.AddChild(buttons);

        Ui.KeepRefreshed(window, Refresh);
        Ui.Show(window);
        Refresh();
    }

    // A player's relics as icons. Hovering shows the name, and why a greyed one can't be swapped.
    private static ScrollContainer Picker(Player owner, Action<RelicPick> picked)
    {
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 156),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var icons = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var group = new ButtonGroup();

        for (var i = 0; i < owner.Relics.Count; i++)
        {
            var relic = owner.Relics[i];
            var blocked = Trade.RelicBlocked(relic);
            var pick = new RelicPick(i, relic.Id.Entry);
            var button = new Button
            {
                Icon = relic.Icon,
                ExpandIcon = true,
                ToggleMode = true,
                ButtonGroup = group,
                CustomMinimumSize = new Vector2(72, 72),
                Disabled = blocked != null,
                TooltipText = relic.Title.GetFormattedText() + (blocked == null ? "" : $"\n{blocked}"),
                FocusMode = Control.FocusModeEnum.None
            };
            button.Pressed += () => picked(pick);
            icons.AddChild(button);
        }

        scroll.AddChild(icons);
        return scroll;
    }
}
