using Godot;

namespace CoopTrade.CoopTradeCode;

// The look shared by the trade window and the popups, built from the game's own artwork and fonts.
// This file and the views only know about Godot, so they can be rendered outside the game.
public static class Ui
{
    public static readonly Color Cream = new("fff6e2");
    public static readonly Color Gold = new("efc851");
    public static readonly Color Red = new("ff7066");
    public static readonly Color Dim = new("fff6e2a0");

    // Set by the mod to the game's sound player.
    public static Action<string> PlaySound = _ => { };
    private const string HoverSound = "event:/sfx/ui/clicks/ui_hover";
    private const string ClickSound = "event:/sfx/ui/clicks/ui_click";

    private const string Atlas = "res://images/atlases/ui_atlas.sprites/";

    public static Font TitleFont => GD.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
    public static Font BoldFont => GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres");
    public static Font BodyFont => GD.Load<Font>("res://themes/kreon_regular_glyph_space_one.tres");

    public static Texture2D GoldIcon => GD.Load<Texture2D>(Atlas + "top_bar/top_bar_gold.tres");

    public static Texture2D EnergyIcon(string character)
    {
        var path = $"{Atlas}card/energy_{character}.tres";
        return GD.Load<Texture2D>(ResourceLoader.Exists(path) ? path : Atlas + "card/energy_colorless.tres");
    }

    // Text

    public static Label Text(string text, int size, Color? color = null, Font? font = null)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeFontOverride("font", font ?? BodyFont);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Cream);
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.35f));
        label.AddThemeConstantOverride("shadow_offset_x", 3);
        label.AddThemeConstantOverride("shadow_offset_y", 2);
        return label;
    }

    // A heading in the style of the game's popup titles.
    public static Label Heading(string text, int size)
    {
        var label = Text(text, size, Gold, TitleFont);
        Outline(label, new Color(0.33f, 0.25f, 0f), 12);
        return label;
    }

    public static void Outline(Label label, Color color, int size)
    {
        label.AddThemeColorOverride("font_outline_color", color);
        label.AddThemeConstantOverride("outline_size", size);
    }

    // Layout

    public static HBoxContainer Row(int separation = 12)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }

    public static VBoxContainer Column(int separation = 10)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", separation);
        return column;
    }

    public static TextureRect Icon(Texture2D? texture, int size) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };

    // A picture stretched over its whole parent.
    public static TextureRect Picture(string path, Material? material = null)
    {
        var picture = new TextureRect
        {
            Texture = GD.Load<Texture2D>(path),
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        Fill(picture);
        return picture;
    }

    public static void Fill(Control control) => control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

    // Surfaces

    // The game recolors its artwork with this shader.
    public static ShaderMaterial Recolor(float h, float s, float v)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/hsv.gdshader") };
        material.SetShaderParameter("h", h);
        material.SetShaderParameter("s", s);
        material.SetShaderParameter("v", v);
        return material;
    }

    // The stone slab behind the game's yes/no popups.
    public static TextureRect Slab() =>
        Picture(Atlas + "popup_vertical.tres", Recolor(0.505f, 1f, 0.75f));

    // The dark frame of the game's tooltips.
    public static StyleBoxTexture Frame()
    {
        var box = new StyleBoxTexture { Texture = GD.Load<Texture2D>("res://images/ui/hover_tip.png") };
        box.TextureMarginLeft = 55;
        box.TextureMarginTop = 43;
        box.TextureMarginRight = 91;
        box.TextureMarginBottom = 32;
        box.ContentMarginLeft = 26;
        box.ContentMarginTop = 20;
        box.ContentMarginRight = 40;
        box.ContentMarginBottom = 30;
        return box;
    }

    // Buttons

    // A button without looks of its own, which clicks and grows like the game's buttons.
    public static Button Bare(Vector2 size, Action onPressed)
    {
        var button = new Button
        {
            CustomMinimumSize = size,
            FocusMode = Control.FocusModeEnum.None,
            PivotOffset = size / 2
        };
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        button.Pressed += () =>
        {
            PlaySound(ClickSound);
            onPressed();
        };
        button.MouseEntered += () =>
        {
            if (button.Disabled) return;
            PlaySound(HoverSound);
            button.Scale = Vector2.One * 1.04f;
        };
        button.MouseExited += () => button.Scale = Vector2.One;
        return button;
    }

    // A button shaped like the tabs of the game's settings, for tabs, amounts and other choices.
    // In toggle mode it lights up while selected.
    public static Button Plate(string text, Vector2 size, Action onPressed, int fontSize = 24)
    {
        var button = Bare(size, onPressed);
        var plain = Recolor(1f, 1f, 0.65f);
        var bright = Recolor(1f, 1f, 0.9f);
        var image = Picture(Atlas + "settings_tab_selected.tres", plain);
        button.AddChild(image);

        var glow = Picture(Atlas + "settings_tab_stroke.tres",
            new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add });
        glow.Modulate = new Color(0.36f, 0.91f, 0.96f, 0.75f);
        glow.Visible = false;
        button.AddChild(glow);
        button.Toggled += on =>
        {
            image.Material = on ? bright : plain;
            glow.Visible = on;
        };

        var label = Text(text, fontSize, Cream, TitleFont);
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        Outline(label, new Color(0, 0, 0, 0.5f), 8);
        Fill(label);
        button.AddChild(label);
        return button;
    }

    // A square holding a potion or relic.
    public static Button Tile(Texture2D icon, int size, Action onPressed)
    {
        var button = Bare(new Vector2(size, size), onPressed);
        button.ToggleMode = true;

        StyleBoxFlat Style(float shade, Color border)
        {
            var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, shade), BorderColor = border };
            box.SetBorderWidthAll(3);
            box.SetCornerRadiusAll(10);
            return box;
        }

        var none = new Color(0, 0, 0, 0);
        button.AddThemeStyleboxOverride("normal", Style(0.28f, none));
        button.AddThemeStyleboxOverride("hover", Style(0.4f, Dim));
        button.AddThemeStyleboxOverride("pressed", Style(0.55f, Gold));
        button.AddThemeStyleboxOverride("hover_pressed", Style(0.55f, Gold));
        button.AddThemeStyleboxOverride("disabled", Style(0.15f, none));

        var picture = Icon(icon, 0);
        Fill(picture);
        var margin = size / 10f;
        picture.OffsetLeft = picture.OffsetTop = margin;
        picture.OffsetRight = picture.OffsetBottom = -margin;
        button.AddChild(picture);
        return button;
    }

    // The game's ribbon buttons: green to go ahead, red to back out.
    public sealed class Ribbon
    {
        public Button Node { get; }
        private readonly TextureRect _image;
        private readonly Label _label;
        private readonly ShaderMaterial _color;
        private readonly ShaderMaterial _grey = Recolor(0.5f, 0.1f, 0.65f);

        public Ribbon(string text, bool confirm, Vector2 size, Action onPressed)
        {
            Node = Bare(size, onPressed);
            _color = confirm ? Recolor(0.75f, 1.2f, 1.1f) : Recolor(1f, 0.75f, 1.2f);
            _image = Picture(Atlas + (confirm ? "popup_confirm_button.tres" : "popup_cancel_button.tres"), _color);
            Node.AddChild(_image);

            _label = Text(text, (int)(size.Y * 0.36f), Cream, TitleFont);
            _label.AutowrapMode = TextServer.AutowrapMode.Off;
            Outline(_label, confirm ? new Color(0.12f, 0.28f, 0f) : new Color(0.35f, 0.07f, 0f), 12);
            Fill(_label);
            _label.OffsetBottom = -4;
            Node.AddChild(_label);
        }

        public string Text
        {
            set => _label.Text = value;
        }

        public bool Disabled
        {
            set
            {
                if (Node.Disabled == value) return;
                Node.Disabled = value;
                Node.Scale = Vector2.One;
                _image.Material = value ? _grey : _color;
                _label.Modulate = value ? new Color(1, 1, 1, 0.55f) : Colors.White;
            }
        }
    }

    // Calls "refresh" a few times a second for as long as the node exists. Gold, potions, relics and
    // the other player's state can all change while a window is open.
    public static void KeepRefreshed(Node node, Action refresh)
    {
        var timer = new Godot.Timer { WaitTime = 0.2, Autostart = true };
        timer.Timeout += refresh;
        node.AddChild(timer);
    }
}
