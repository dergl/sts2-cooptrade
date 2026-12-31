using Godot;
using MegaCrit.Sts2.Core.Nodes;

namespace CoopTrade.CoopTradeCode;

// Building blocks shared by the windows and popups. Plain looks for now.
public static class Ui
{
    private static Control? _modal;

    // A window in the middle of a darkened screen. Fill "box", then pass the result to Show.
    public static Control Modal(int width, out VBoxContainer box)
    {
        var window = new Control();
        window.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        // Darkens the game and keeps clicks from reaching it.
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        window.AddChild(shade);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        window.AddChild(center);

        center.AddChild(Panel(width, out box));
        return window;
    }

    // Only one modal window at a time.
    public static void Show(Control modal)
    {
        CloseModal();
        _modal = modal;
        NRun.Instance?.GlobalUi.AddChild(modal);
    }

    public static void CloseModal()
    {
        if (_modal != null && GodotObject.IsInstanceValid(_modal)) _modal.QueueFree();
        _modal = null;
    }

    public static PanelContainer Panel(int width, out VBoxContainer box)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        var style = new StyleBoxFlat { BgColor = new Color("1d2733"), BorderColor = new Color("c9a227") };
        style.SetBorderWidthAll(3);
        style.SetCornerRadiusAll(12);
        style.SetContentMarginAll(20);
        panel.AddThemeStyleboxOverride("panel", style);

        box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        panel.AddChild(box);
        return panel;
    }

    public static HBoxContainer Row()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 12);
        return row;
    }

    public static Label Text(string text, int size)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    public static Button Button(string text, Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(80, 44),
            FocusMode = Control.FocusModeEnum.None
        };
        button.AddThemeFontSizeOverride("font_size", 22);
        button.Pressed += onPressed;
        return button;
    }

    public static TextureRect Icon(Texture2D texture) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(64, 64),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
    };

    // Calls "refresh" a few times a second for as long as the node exists. Gold, potions, relics and
    // the other player's state can all change while a window is open.
    public static void KeepRefreshed(Node node, Action refresh)
    {
        var timer = new Godot.Timer { WaitTime = 0.2, Autostart = true };
        timer.Timeout += refresh;
        node.AddChild(timer);
    }
}
