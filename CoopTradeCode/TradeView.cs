using Godot;

namespace CoopTrade.CoopTradeCode;

public enum TradeTab { Gold, Potions, Energy, Relics }

// A potion or relic to pick. "Why" says why it can't be picked.
// "Badge" is a short text in the corner.
public record struct TradeItem(Texture2D Icon, string Name, string? Why = null, string? Badge = null);

// What the trade window looks like. TradeWindow fills it with the game's state and acts on the buttons.
public class TradeView
{
    private const int Width = 780;
    private const int Height = 820;

    public Control Root { get; } = new();
    public TradeTab Tab { get; private set; }
    public event Action? Changed; // the player did something: the texts need updating

    private readonly Dictionary<TradeTab, Button> _tabs = new();
    private readonly Dictionary<TradeTab, VBoxContainer> _pages = new();
    private readonly Ui.Ribbon _confirm;

    private readonly HSlider _slider;
    private readonly LineEdit _amount;
    private readonly ItemGrid _potions;
    private readonly ItemGrid _give;
    private readonly ItemGrid _take;
    private readonly HFlowContainer _energyChoices;
    private readonly TextureRect _energyIcon;

    private readonly Label _header;
    private readonly Label _outcome;
    private readonly Label _note;

    private string _energyKey = "";
    public int SelectedEnergy { get; private set; }

    public TradeView(string title, Texture2D energyIcon, Action confirm, Action close)
    {
        Ui.Fill(Root);
        Root.Theme = TooltipTheme();

        // Darkens the game and keeps clicks from reaching it.
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.7f) };
        Ui.Fill(shade);
        Root.AddChild(shade);

        var center = new CenterContainer();
        Ui.Fill(center);
        Root.AddChild(center);

        var window = new Control { CustomMinimumSize = new Vector2(Width, Height) };
        center.AddChild(window);

        var slab = Ui.Slab();
        Ui.Fill(slab);
        window.AddChild(slab);

        var layout = Ui.Column(14);
        Ui.Fill(layout);
        layout.OffsetLeft = 62;
        layout.OffsetRight = -62;
        layout.OffsetTop = 40;
        layout.OffsetBottom = -38;
        window.AddChild(layout);

        layout.AddChild(Ui.Heading(title, 40));

        // Tabs
        var tabRow = Ui.Row(6);
        foreach (var tab in Enum.GetValues<TradeTab>())
        {
            var button = Ui.Plate($"{tab}", new Vector2(159, 58), () => Show(tab), 27);
            button.ToggleMode = true;
            tabRow.AddChild(button);
            _tabs[tab] = button;
        }
        layout.AddChild(tabRow);

        // What you have, the page of the current tab, and what will happen
        _header = Ui.Text("", 26, Ui.Dim);
        layout.AddChild(_header);

        var pageArea = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        layout.AddChild(pageArea);
        foreach (var tab in Enum.GetValues<TradeTab>())
        {
            var page = Ui.Column(16);
            page.Alignment = BoxContainer.AlignmentMode.Center;
            Ui.Fill(page);
            pageArea.AddChild(page);
            _pages[tab] = page;
        }

        _outcome = Ui.Text("", 34, Ui.Cream, Ui.BoldFont);
        _outcome.CustomMinimumSize = new Vector2(0, 44);
        layout.AddChild(_outcome);
        _note = Ui.Text("", 22, Ui.Dim);
        _note.CustomMinimumSize = new Vector2(0, 30);
        layout.AddChild(_note);

        var footer = Ui.Row(0);
        footer.AddChild(new Ui.Ribbon("Close", false, new Vector2(200, 82), close).Node);
        footer.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _confirm = new Ui.Ribbon("", true, new Vector2(230, 82), confirm);
        footer.AddChild(_confirm.Node);
        layout.AddChild(footer);

        // Gold page
        var amountRow = Ui.Row(14);
        amountRow.AddChild(Ui.Plate("-", new Vector2(58, 54), () => _slider!.Value -= 1, 34));
        amountRow.AddChild(Ui.Icon(Ui.GoldIcon, 60));
        _amount = AmountField();
        amountRow.AddChild(_amount);
        amountRow.AddChild(Ui.Plate("+", new Vector2(58, 54), () => _slider!.Value += 1, 34));
        _pages[TradeTab.Gold].AddChild(amountRow);

        _slider = Slider();
        _pages[TradeTab.Gold].AddChild(_slider);

        var quickRow = Ui.Row(10);
        foreach (var quick in new[] { 10, 25, 50, 100 })
            quickRow.AddChild(Ui.Plate($"{quick}", new Vector2(100, 50), () => _slider.Value = quick));
        quickRow.AddChild(Ui.Plate("All", new Vector2(100, 50), () => _slider.Value = _slider.MaxValue));
        _pages[TradeTab.Gold].AddChild(quickRow);

        _slider.ValueChanged += _ =>
        {
            ShowAmount();
            Changed?.Invoke();
        };
        _amount.TextChanged += text =>
        {
            // An empty box is left alone, so that a new number can be typed into it.
            if (text.Length == 0) return;
            if (int.TryParse(text, out var typed)) _slider.Value = typed;
            ShowAmount(); // the slider limits the value: show what it settled on
        };

        // Potion page
        _potions = new ItemGrid(116, false, () => Changed?.Invoke());
        _pages[TradeTab.Potions].AddChild(_potions.Node);

        // Energy page
        _energyIcon = Ui.Icon(energyIcon, 130);
        _energyIcon.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _pages[TradeTab.Energy].AddChild(_energyIcon);
        _energyChoices = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
        _energyChoices.AddThemeConstantOverride("h_separation", 12);
        _energyChoices.AddThemeConstantOverride("v_separation", 12);
        _pages[TradeTab.Energy].AddChild(_energyChoices);

        // Relic page
        var relicPage = _pages[TradeTab.Relics];
        relicPage.AddThemeConstantOverride("separation", 6);
        _give = new ItemGrid(72, true, () => Changed?.Invoke());
        _take = new ItemGrid(72, true, () => Changed?.Invoke());
        relicPage.AddChild(Ui.Text("You give", 24, Ui.Gold, Ui.BoldFont));
        relicPage.AddChild(_give.Node);
        relicPage.AddChild(Ui.Text("You get", 24, Ui.Gold, Ui.BoldFont));
        relicPage.AddChild(_take.Node);

        Show(TradeTab.Gold);
    }

    public int GoldAmount
    {
        get => (int)_slider.Value;
        set
        {
            _slider.Value = value;
            ShowAmount(); // a slider that isn't on screen yet doesn't report the change
        }
    }

    public void SetGoldMax(int max)
    {
        var before = _slider.Value;
        _slider.MaxValue = max;
        if (_slider.Value != before) ShowAmount();
    }

    private void ShowAmount()
    {
        var value = (int)_slider.Value;
        if (int.TryParse(_amount.Text, out var shown) && shown == value) return;
        _amount.Text = $"{value}";
        _amount.CaretColumn = _amount.Text.Length;
    }

    public int SelectedPotion => _potions.Selected;
    public List<int> SelectedGives => _give.Picked;
    public List<int> SelectedTakes => _take.Picked;

    public void SetPotions(IReadOnlyList<TradeItem> potions) => _potions.Set(potions);

    // "several" allows picking more than one relic on each side.
    public void SetRelics(IReadOnlyList<TradeItem> mine, IReadOnlyList<TradeItem> theirs, bool several)
    {
        _give.Set(mine, several);
        _take.Set(theirs, several);
    }

    public void SetEnergyChoices(IReadOnlyList<string> labels)
    {
        var key = string.Join("|", labels);
        if (key == _energyKey) return;
        _energyKey = key;

        foreach (var child in _energyChoices.GetChildren())
        {
            _energyChoices.RemoveChild(child);
            child.QueueFree();
        }

        SelectedEnergy = Math.Clamp(SelectedEnergy, 0, Math.Max(0, labels.Count - 1));
        var group = new ButtonGroup();
        for (var i = 0; i < labels.Count; i++)
        {
            var index = i;
            var button = Ui.Plate(labels[i], new Vector2(250, 62), () =>
            {
                SelectedEnergy = index;
                Changed?.Invoke();
            }, 26);
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.ButtonPressed = index == SelectedEnergy;
            _energyChoices.AddChild(button);
        }
    }

    public void SetHeader(string text) => _header.Text = text;

    // "outcome" says what will happen, or why it can't.
    public void SetOutcome(string outcome, string note, bool problem)
    {
        _outcome.Text = outcome;
        _outcome.AddThemeColorOverride("font_color", problem ? Ui.Red : Ui.Cream);
        _outcome.AddThemeFontSizeOverride("font_size", problem ? 28 : 34);
        _note.Text = note;
    }

    public void SetConfirm(string text, bool enabled)
    {
        _confirm.Text = text;
        _confirm.Disabled = !enabled;
    }

    public void SetTabEnabled(TradeTab tab, bool enabled, string why)
    {
        var button = _tabs[tab];
        if (button.Disabled == !enabled) return;
        button.Disabled = !enabled;
        button.TooltipText = enabled ? "" : why;
        button.Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.4f);
        Show(!enabled && Tab == tab ? TradeTab.Gold : Tab);
    }

    public void Show(TradeTab tab)
    {
        Tab = tab;
        foreach (var (key, page) in _pages) page.Visible = key == tab;
        foreach (var (key, button) in _tabs) button.ButtonPressed = key == tab;
        Changed?.Invoke();
    }

    private static LineEdit AmountField()
    {
        var field = new LineEdit
        {
            Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(170, 72),
            ContextMenuEnabled = false,
            SelectAllOnFocus = true,
            MaxLength = 6
        };
        var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.35f), BorderColor = new Color(0, 0, 0, 0) };
        box.SetBorderWidthAll(3);
        box.SetCornerRadiusAll(10);
        var focused = (StyleBoxFlat)box.Duplicate();
        focused.BorderColor = Ui.Gold;
        field.AddThemeStyleboxOverride("normal", box);
        field.AddThemeStyleboxOverride("focus", focused);
        field.AddThemeFontOverride("font", Ui.TitleFont);
        field.AddThemeFontSizeOverride("font_size", 44);
        field.AddThemeColorOverride("font_color", Ui.Gold);
        return field;
    }

    private static HSlider Slider()
    {
        var slider = new HSlider
        {
            Step = 1,
            Rounded = true,
            CustomMinimumSize = new Vector2(540, 56),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            FocusMode = Control.FocusModeEnum.None
        };

        StyleBoxTexture Bar(string picture, int margin, Color tint)
        {
            var box = new StyleBoxTexture { Texture = GD.Load<Texture2D>(picture), ModulateColor = tint };
            box.TextureMarginLeft = box.TextureMarginRight = margin;
            box.ContentMarginTop = box.ContentMarginBottom = 8;
            return box;
        }

        var fill = Bar("res://images/ui/combat/health_bar.png", 6, Ui.Gold);
        slider.AddThemeStyleboxOverride("slider", Bar("res://images/ui/combat/health_bar_bg.png", 9, new Color(0, 0, 0, 0.55f)));
        slider.AddThemeStyleboxOverride("grabber_area", fill);
        slider.AddThemeStyleboxOverride("grabber_area_highlight", fill);

        var handle = GD.Load<Texture2D>("res://images/packed/common_ui/scrollbar_train_large.png").GetImage();
        if (handle.IsCompressed()) handle.Decompress();
        handle.Resize(36, 53);
        var grabber = ImageTexture.CreateFromImage(handle);
        foreach (var icon in new[] { "grabber", "grabber_highlight", "grabber_disabled" })
            slider.AddThemeIconOverride(icon, grabber);
        return slider;
    }

    private static Theme TooltipTheme()
    {
        var theme = new Theme();
        theme.SetStylebox("panel", "TooltipPanel", Ui.Frame());
        theme.SetFont("font", "TooltipLabel", Ui.BodyFont);
        theme.SetFontSize("font_size", "TooltipLabel", 22);
        theme.SetColor("font_color", "TooltipLabel", Ui.Cream);
        return theme;
    }

    // A grid of potions or relics to pick from: one of them, or any number.
    private class ItemGrid
    {
        public Control Node { get; }
        public List<int> Picked => _tiles.GetChildren().Cast<Button>()
            .Select((tile, index) => (tile, index))
            .Where(t => t.tile.ButtonPressed)
            .Select(t => t.index)
            .ToList();
        public int Selected => Picked is [var first, ..] ? first : -1;

        private readonly HFlowContainer _tiles = new()
        {
            Alignment = FlowContainer.AlignmentMode.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        private readonly int _size;
        private readonly Action _picked;
        private string _key = "";

        public ItemGrid(int size, bool scrolls, Action picked)
        {
            _size = size;
            _picked = picked;
            _tiles.AddThemeConstantOverride("h_separation", 8);
            _tiles.AddThemeConstantOverride("v_separation", 8);

            if (!scrolls)
            {
                Node = _tiles;
                return;
            }
            var scroll = new ScrollContainer
            {
                CustomMinimumSize = new Vector2(0, size * 2 + 8),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            scroll.AddChild(_tiles);
            Node = scroll;
        }

        // Rebuilds only when something changed, so that the choice and the mouse-over survive refreshes.
        public void Set(IReadOnlyList<TradeItem> items, bool several = false)
        {
            var key = $"{several}|" + string.Join("|", items.Select(i => $"{i.Name}:{i.Why}"));
            if (key == _key) return;
            _key = key;

            foreach (var child in _tiles.GetChildren())
            {
                _tiles.RemoveChild(child);
                child.QueueFree();
            }

            var group = several ? null : new ButtonGroup();
            foreach (var item in items)
            {
                var tile = Ui.Tile(item.Icon, _size, _picked);
                tile.ButtonGroup = group;
                if (item.Badge != null) tile.AddChild(Badge(item.Badge));
                tile.TooltipText = item.Why == null ? item.Name : $"{item.Name}\n{item.Why}";
                if (item.Why != null)
                {
                    tile.Disabled = true;
                    tile.Modulate = new Color(1, 1, 1, 0.3f);
                }
                _tiles.AddChild(tile);
            }
        }

        public void Select(int index)
        {
            if (index < 0 || index >= _tiles.GetChildCount()) return;
            var tile = (Button)_tiles.GetChild(index);
            if (tile.Disabled) return;
            tile.ButtonPressed = true;
        }

        private static Label Badge(string text)
        {
            var label = Ui.Text(text, 22, Ui.Gold, Ui.BoldFont);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.VerticalAlignment = VerticalAlignment.Bottom;
            Ui.Outline(label, new Color(0, 0, 0, 0.9f), 8);
            Ui.Fill(label);
            label.OffsetRight = -6;
            return label;
        }
    }

    public void SelectPotion(int index) => _potions.Select(index);

    public void SelectRelics(int give, int take)
    {
        _give.Select(give);
        _take.Select(take);
    }
}
