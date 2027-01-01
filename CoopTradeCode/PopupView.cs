using Godot;

namespace CoopTrade.CoopTradeCode;

// What offers and notices look like.
public static class PopupView
{
    private const int Width = 460;

    public static PanelContainer Notice(string text)
    {
        var panel = Framed(out var box);
        box.AddChild(Ui.Text(text, 24));
        return panel;
    }

    public class Offer
    {
        public PanelContainer Root { get; }

        private readonly HFlowContainer _icons = new() { Alignment = FlowContainer.AlignmentMode.Center };
        private readonly Label _text = Ui.Text("", 23);
        private readonly Label _problem = Ui.Text("", 21, Ui.Red);
        private readonly Ui.Ribbon _accept;

        public Offer(string title, Action accept, Action decline)
        {
            Root = Framed(out var box);
            box.AddChild(Ui.Heading(title, 26));
            _icons.AddThemeConstantOverride("h_separation", 12);
            box.AddChild(_icons);
            box.AddChild(_text);
            box.AddChild(_problem);

            var buttons = Ui.Row(24);
            buttons.AddChild(new Ui.Ribbon("Decline", false, new Vector2(160, 66), decline).Node);
            _accept = new Ui.Ribbon("Accept", true, new Vector2(160, 66), accept);
            buttons.AddChild(_accept.Node);
            box.AddChild(buttons);
        }

        // The pictures of what is offered, with a word in between for swaps.
        public void AddIcon(Texture2D icon, int size = 76) => _icons.AddChild(Ui.Icon(icon, size));

        public void AddWord(string word)
        {
            var label = Ui.Text(word, 24, Ui.Dim);
            label.AutowrapMode = TextServer.AutowrapMode.Off; // in a row it would break between letters
            _icons.AddChild(label);
        }

        public void Set(string text, string? problem)
        {
            _text.Text = text;
            _problem.Text = problem ?? "";
            _problem.Visible = problem != null;
            _accept.Disabled = problem != null;
        }
    }

    private static PanelContainer Framed(out VBoxContainer box)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(Width, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Frame());
        box = Ui.Column(10);
        panel.AddChild(box);
        return panel;
    }
}
