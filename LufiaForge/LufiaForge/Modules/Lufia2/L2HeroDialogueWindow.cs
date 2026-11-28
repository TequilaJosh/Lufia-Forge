using System.Windows;
using System.Windows.Controls;
using LufiaForge.Core;
using LufiaForge.Core.Lufia2;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;

namespace LufiaForge.Modules.Lufia2;

// asks which name the dialogue should stop saying and what it says instead, counting the lines as you type
public static class L2HeroDialogueWindow
{
    public static (string Before, string After)? Ask(Window? owner, RomBuffer rom, string before, string after)
    {
        var window = L2Ui.Window("Change a name in the dialogue", 520, 260);
        window.Owner = owner;
        var beforeBox = new TextBox { Style = L2Ui.S("GdText"), Width = 160, Text = before };
        var afterBox = new TextBox { Style = L2Ui.S("GdText"), Width = 160, Text = after };
        var count = L2Ui.Label("", true);
        count.TextWrapping = TextWrapping.Wrap;
        Button? ok = null;
        void Count()
        {
            string from = beforeBox.Text.Trim(), to = afterBox.Text.Trim();
            int lines = from.Length == 0 ? 0 : L2HeroMaker.LinesSaying(rom, from).Count;
            count.Text = from.Length == 0 ? "Type the name the dialogue says now."
                : to.Length == 0 ? "Type the name it should say."
                : from == to ? "The two names are the same."
                : $"{lines} line{(lines == 1 ? "" : "s")} of dialogue say \"{from}\".";
            if (ok != null) ok.IsEnabled = lines > 0 && to.Length > 0 && from != to;
        }
        Grid Row(string label, TextBox box)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(L2Ui.Label(label));
            Grid.SetColumn(box, 1); box.HorizontalAlignment = HorizontalAlignment.Left;
            grid.Children.Add(box);
            return grid;
        }
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        ok = L2Ui.Button("Change", true, (_, _) => window.DialogResult = true);
        buttons.Children.Add(ok);
        buttons.Children.Add(L2Ui.Button("Cancel", false, (_, _) => window.DialogResult = false));
        var panel = new StackPanel { Margin = new Thickness(12) };
        var intro = L2Ui.Label("Every line of dialogue that says the first name gets the second one (as a word: \"Tia\" doesn't touch \"Tiara\"). Edit > Undo takes it back.", true);
        intro.TextWrapping = TextWrapping.Wrap; intro.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(intro);
        panel.Children.Add(Row("The dialogue says", beforeBox));
        panel.Children.Add(Row("Make it say", afterBox));
        panel.Children.Add(count);
        panel.Children.Add(buttons);
        window.Content = panel;
        beforeBox.TextChanged += (_, _) => Count();
        afterBox.TextChanged += (_, _) => Count();
        window.Loaded += (_, _) => { Count(); afterBox.Focus(); afterBox.SelectAll(); };
        return window.ShowDialog() == true ? (beforeBox.Text.Trim(), afterBox.Text.Trim()) : null;
    }
}
