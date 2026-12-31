using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace CoopTrade.CoopTradeCode;

// Fills the trade window (TradeView) with the game's state and carries out what the player picks there.
public static class TradeWindow
{
    private static Control? _open;

    public static void Close()
    {
        if (_open != null && GodotObject.IsInstanceValid(_open)) _open.QueueFree();
        _open = null;
    }

    public static void Open(Player other)
    {
        var me = LocalContext.GetMe(other.RunState);
        if (me == null || NRun.Instance == null) return;
        Close();

        var name = OfferPopups.PlayerName(other.NetId);
        TradeView view = null!;
        var potionSlots = new List<int>(); // the slot behind each potion shown
        var energyAmounts = new List<int>(); // what each energy choice sends

        void Refresh()
        {
            var inCombat = CombatManager.Instance.IsInProgress;
            view.SetTabEnabled(TradeTab.Energy, inCombat, "Only in combat");
            view.SetTabEnabled(TradeTab.Relics, !inCombat, "Only outside combat");
            view.SetGoldMax(me.Gold);
            ShowPotions();
            view.SetRelics(RelicItems(me), RelicItems(other));

            var confirm = view.Tab is TradeTab.Gold or TradeTab.Energy ? "Send" : "Offer";
            if (Trade.Current is not { } rules)
            {
                view.SetOutcome("Waiting for the host...", "", false);
                view.SetConfirm(confirm, false);
                return;
            }

            var possible = view.Tab switch
            {
                TradeTab.Gold => ShowGold(rules.GoldLossPercent),
                TradeTab.Potions => ShowPotionOutcome(rules.PotionPrice),
                TradeTab.Energy => ShowEnergy(rules.EnergyLossPercent),
                _ => ShowRelicOutcome()
            };
            view.SetConfirm(confirm, possible);
        }

        void ShowPotions()
        {
            var items = new List<TradeItem>();
            potionSlots.Clear();
            for (var i = 0; i < me.PotionSlots.Count; i++)
            {
                if (me.PotionSlots[i] is not { } potion) continue;
                potionSlots.Add(i);
                items.Add(new TradeItem(potion.Image, potion.Title.GetFormattedText(),
                    potion.IsQueued ? "Being used" : null));
            }
            view.SetPotions(items);
            if (view.SelectedPotion < 0) view.SelectPotion(0);
        }

        // Each of these describes the current tab and returns whether the trade can be made.

        bool ShowGold(int loss)
        {
            var amount = view.GoldAmount;
            var problem = Trade.GoldProblem(me, other, amount, loss);
            view.SetHeader($"You have {me.Gold} gold");
            view.SetOutcome(problem ?? $"{name} gets {Trade.GoldReceived(amount, loss)} gold",
                $"{loss}% is lost on the way", problem != null);
            return problem == null;
        }

        bool ShowPotionOutcome(int price)
        {
            view.SetHeader(potionSlots.Count == 0 ? "You have no potions" : "Choose a potion to offer");
            if (view.SelectedPotion < 0 || me.PotionSlots[potionSlots[view.SelectedPotion]] is not { } potion)
            {
                view.SetOutcome("", "", false);
                return false;
            }
            var problem = Trade.PotionProblem(other, potion, price);
            view.SetOutcome(problem ?? potion.Title.GetFormattedText(),
                $"{name} pays {price} gold if they accept", problem != null);
            return problem == null;
        }

        bool ShowEnergy(int loss)
        {
            var energy = me.PlayerCombatState?.Energy ?? 0;
            var labels = new List<string>();
            energyAmounts.Clear();
            // One choice per amount that can arrive, so no energy is wasted on rounding.
            for (var received = 1; received <= Trade.EnergyReceived(energy, loss); received++)
            {
                var needed = Trade.EnergyNeeded(received, loss);
                energyAmounts.Add(needed);
                labels.Add($"Send {needed}, they get {received}");
            }
            view.SetEnergyChoices(labels);
            view.SetHeader($"You have {energy} energy");
            var note = $"{loss}% is lost on the way";

            if (energyAmounts.Count == 0)
            {
                view.SetOutcome(loss >= 100 ? "Energy can't be sent"
                    : $"You need at least {Trade.EnergyNeeded(1, loss)} energy", note, true);
                return false;
            }
            var amount = energyAmounts[view.SelectedEnergy];
            var problem = Trade.EnergyProblem(me, other, amount, loss);
            view.SetOutcome(problem ?? $"{name} gets {Trade.EnergyReceived(amount, loss)} energy",
                note, problem != null);
            return problem == null;
        }

        bool ShowRelicOutcome()
        {
            view.SetHeader("One of yours for one of theirs");
            if (view.SelectedGive < 0 || view.SelectedTake < 0)
            {
                view.SetOutcome("", "Pick one relic in each group", false);
                return false;
            }
            var give = Pick(me, view.SelectedGive);
            var take = Pick(other, view.SelectedTake);
            var problem = Trade.SwapProblem(me, give, other, take);
            view.SetOutcome(problem ?? $"{Title(me, give)} for {Title(other, take)}",
                $"{name} has to accept", problem != null);
            return problem == null;
        }

        // Everything is checked again when the trade runs, so this doesn't need to.
        void Confirm()
        {
            if (Trade.Current is not { } rules) return;
            switch (view.Tab)
            {
                case TradeTab.Gold:
                    Enqueue(new SendGoldAction(me, other.NetId, view.GoldAmount, rules.GoldLossPercent,
                        CombatManager.Instance.IsInProgress));
                    break;
                case TradeTab.Energy when view.SelectedEnergy < energyAmounts.Count:
                    Enqueue(new SendEnergyAction(me, other.NetId, energyAmounts[view.SelectedEnergy],
                        rules.EnergyLossPercent));
                    break;
                case TradeTab.Potions when view.SelectedPotion >= 0:
                    var slot = potionSlots[view.SelectedPotion];
                    if (me.PotionSlots[slot] is not { } potion) return;
                    OfferPopups.Send(new TradeOffer
                        { to = other.NetId, isPotion = true, slot = slot, give = potion.Id.Entry });
                    break;
                case TradeTab.Relics when view.SelectedGive >= 0 && view.SelectedTake >= 0:
                    var give = Pick(me, view.SelectedGive);
                    var take = Pick(other, view.SelectedTake);
                    OfferPopups.Send(new TradeOffer
                        { to = other.NetId, slot = give.Index, give = give.Id, takeSlot = take.Index, take = take.Id });
                    break;
                default:
                    return;
            }
            Close();
        }

        var energyIcon = Ui.EnergyIcon(me.Character.Id.Entry.ToLowerInvariant());
        view = new TradeView($"Trade with {name}", energyIcon, Confirm, Close);
        view.Changed += Refresh;
        _open = view.Root;
        NRun.Instance.GlobalUi.AddChild(view.Root);
        OfferPopups.Raise(); // open offers stay clickable
        Ui.KeepRefreshed(view.Root, Refresh);

        // Ask again every time: the host may have changed the settings.
        Trade.FromHost = null;
        if (!Trade.IsHost) CustomMessageWrapper.Send(new TradeRulesRequest());

        Refresh();
        view.GoldAmount = Math.Min(50, me.Gold);
    }

    private static List<TradeItem> RelicItems(Player owner) => owner.Relics
        .Select(r => new TradeItem(r.Icon, r.Title.GetFormattedText(), Trade.RelicBlocked(r)))
        .ToList();

    // The relics are shown in the order of the relic bar, so the position picked is the position there.
    private static RelicPick Pick(Player owner, int index) => new(index, owner.Relics[index].Id.Entry);

    private static string Title(Player owner, RelicPick pick) =>
        Trade.OfferedRelic(owner, pick)!.Title.GetFormattedText();

    private static void Enqueue(GameAction action) =>
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
}
