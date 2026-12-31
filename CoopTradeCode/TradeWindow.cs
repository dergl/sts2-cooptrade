using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace CoopTrade.CoopTradeCode;

// One window per teammate: send gold or energy, offer a potion, or go on to relic swaps.
public static class TradeWindow
{
    public static void Open(Player recipient)
    {
        var me = LocalContext.GetMe(recipient.RunState);
        if (me == null || NRun.Instance == null) return;

        var name = OfferPopups.PlayerName(recipient.NetId);
        var window = Ui.Modal(600, out var box);
        box.AddChild(Ui.Text($"Trade with {name}", 34));

        // Gold
        box.AddChild(new HSeparator());
        var balance = Ui.Text("", 22);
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

        var quickRow = Ui.Row();
        foreach (var quick in new[] { 10, 25, 50, 100 })
            quickRow.AddChild(Ui.Button($"{quick}", () => slider.Value = quick));
        quickRow.AddChild(Ui.Button("All", () => slider.Value = me.Gold));
        box.AddChild(quickRow);

        var goldPreview = Ui.Text("", 22);
        box.AddChild(goldPreview);
        var sendGold = Ui.Button("Send gold", () =>
        {
            if (Trade.Current is not { } rules) return;
            Send(new SendGoldAction(me, recipient.NetId, (int)slider.Value, rules.GoldLossPercent,
                CombatManager.Instance.IsInProgress));
        });
        sendGold.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        box.AddChild(sendGold);

        // Potions
        box.AddChild(new HSeparator());
        var potionText = Ui.Text("", 22);
        box.AddChild(potionText);
        var potionList = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
        box.AddChild(potionList);
        var potionButtons = new List<(Button Button, int Slot)>();
        string? shownPotions = null;

        // Energy
        var energySection = new VBoxContainer();
        energySection.AddThemeConstantOverride("separation", 10);
        energySection.AddChild(new HSeparator());
        var energyText = Ui.Text("", 22);
        energySection.AddChild(energyText);
        var energyRow = Ui.Row();
        energySection.AddChild(energyRow);
        box.AddChild(energySection);
        var energyButtons = new List<(Button Button, int Amount)>();
        (int Energy, int Loss)? shownEnergy = null;

        // Relics, and closing
        box.AddChild(new HSeparator());
        var bottomRow = Ui.Row();
        var swap = Ui.Button("Swap relics...", () => RelicSwapWindow.Open(recipient));
        bottomRow.AddChild(swap);
        bottomRow.AddChild(Ui.Button("Close", Ui.CloseModal));
        box.AddChild(bottomRow);

        // One button per potion I'm carrying, rebuilt only when that changes.
        void RebuildPotions()
        {
            var carried = string.Join(",", me.PotionSlots.Select(p => p?.Id.Entry ?? "-"));
            if (carried == shownPotions) return;
            shownPotions = carried;

            foreach (var (button, _) in potionButtons) button.QueueFree();
            potionButtons.Clear();

            for (var i = 0; i < me.PotionSlots.Count; i++)
            {
                if (me.PotionSlots[i] is not { } potion) continue;
                var slot = i;
                var id = potion.Id.Entry;
                var button = Ui.Button($"Offer {potion.Title.GetFormattedText()}", () =>
                {
                    OfferPopups.Send(new TradeOffer { to = recipient.NetId, isPotion = true, slot = slot, give = id });
                    Ui.CloseModal();
                });
                button.Icon = potion.Image;
                button.ExpandIcon = true;
                button.CustomMinimumSize = new Vector2(270, 56);
                potionList.AddChild(button);
                potionButtons.Add((button, slot));
            }
        }

        // One button per amount that can arrive, so no energy is wasted on rounding.
        void RebuildEnergy(int energy, int loss)
        {
            if (shownEnergy == (energy, loss)) return;
            shownEnergy = (energy, loss);

            foreach (var (button, _) in energyButtons) button.QueueFree();
            energyButtons.Clear();

            for (var received = 1; received <= Trade.EnergyReceived(energy, loss); received++)
            {
                var amount = Trade.EnergyNeeded(received, loss);
                var button = Ui.Button($"Send {amount}, they get {received}", () =>
                {
                    if (Trade.Current is not { } rules) return;
                    Send(new SendEnergyAction(me, recipient.NetId, amount, rules.EnergyLossPercent));
                });
                energyRow.AddChild(button);
                energyButtons.Add((button, amount));
            }
        }

        void Refresh()
        {
            var rules = Trade.Current;
            var inCombat = CombatManager.Instance.IsInProgress;

            balance.Text = $"Gold (you have {me.Gold})";
            slider.MaxValue = me.Gold;
            var amount = (int)slider.Value;
            var goldProblem = rules is { } g
                ? Trade.GoldProblem(me, recipient, amount, g.GoldLossPercent)
                : "Waiting for the host...";
            goldPreview.Text = goldProblem
                ?? $"{name} gets {Trade.GoldReceived(amount, rules!.Value.GoldLossPercent)} gold ({rules.Value.GoldLossPercent}% is lost)";
            sendGold.Disabled = goldProblem != null;

            RebuildPotions();
            string? potionProblem = null;
            foreach (var (button, slot) in potionButtons)
            {
                if (me.PotionSlots[slot] is not { } potion) continue;
                var problem = rules is { } p
                    ? Trade.PotionProblem(recipient, potion, p.PotionPrice)
                    : "Waiting for the host...";
                button.Disabled = problem != null || potion.IsQueued;
                potionProblem ??= problem;
            }
            potionText.Text = potionButtons.Count == 0 ? "Potions (you have none)"
                : potionProblem ?? $"Potions (they pay {rules?.PotionPrice} gold if they accept)";

            swap.Disabled = inCombat;

            energySection.Visible = inCombat;
            if (!inCombat) return;
            if (rules is not { } e)
            {
                energyText.Text = "Waiting for the host...";
                return;
            }

            var energy = me.PlayerCombatState?.Energy ?? 0;
            var loss = e.EnergyLossPercent;
            RebuildEnergy(energy, loss);

            string? energyProblem = null;
            foreach (var (button, needed) in energyButtons)
            {
                var problem = Trade.EnergyProblem(me, recipient, needed, loss);
                button.Disabled = problem != null;
                energyProblem ??= problem;
            }
            energyText.Text = energyButtons.Count > 0
                ? energyProblem ?? $"Energy (you have {energy}, {loss}% is lost)"
                : loss >= 100 ? "Energy can't be sent"
                : $"Energy (you need at least {Trade.EnergyNeeded(1, loss)} to send any)";
        }

        slider.ValueChanged += _ => Refresh();
        Ui.KeepRefreshed(window, Refresh);
        Ui.Show(window);

        // Ask again every time: the host may have changed the settings.
        Trade.FromHost = null;
        if (!Trade.IsHost) CustomMessageWrapper.Send(new TradeRulesRequest());

        Refresh();
        slider.Value = Math.Min(50, me.Gold);
    }

    private static void Send(GameAction action)
    {
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
        Ui.CloseModal();
    }
}
