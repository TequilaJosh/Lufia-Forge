using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Image = System.Windows.Controls.Image;
using Cursors = System.Windows.Input.Cursors;
using HorizontalAlignment = System.Windows.HorizontalAlignment;

namespace LufiaForge.Modules.Common;

// the help guide: the pages in Help\ next to the exe (a small markdown, see HelpMarkdown), listed in the order of
// Help\contents.txt. one window, F1 or Help > Help Guide brings it up on the page you're working on
public partial class HelpWindow : Window
{
    public sealed record Topic(string Id, string Title, string Group, string Text, bool IsGroup = false);

    private static HelpWindow? _open;
    private readonly List<Topic> _topics;
    private readonly List<string> _back = new(), _forward = new();
    private string? _current;
    private string[] _terms = Array.Empty<string>();
    private bool _listing;

    public static string Folder => Path.Combine(AppContext.BaseDirectory, "Help");

    // shows the guide on a page (the start page if it has none), the window that's open already if there is one
    public static void ShowTopic(Window? owner, string? id)
    {
        if (_open == null)
        {
            _open = new HelpWindow();
            if (owner is { IsVisible: true }) _open.Owner = owner;
            _open.Closed += (_, _) => _open = null;
            _open.Show();
        }
        else
        {
            if (_open.WindowState == WindowState.Minimized) _open.WindowState = WindowState.Normal;
            _open.Activate();
        }
        _open.Go(id != null && _open.Find(id) != null ? id : _open.FirstId(), remember: _open._current != null);
    }

    public HelpWindow()
    {
        InitializeComponent();
        _topics = Load();
        ShowList();
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.Left) { Back_Click(this, e); e.Handled = true; }
            else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.Right) { Forward_Click(this, e); e.Handled = true; }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { SearchBox.Focus(); SearchBox.SelectAll(); e.Handled = true; }
            else if (e.Key == Key.Escape && SearchBox.IsKeyboardFocused && SearchBox.Text.Length > 0) { SearchBox.Text = ""; e.Handled = true; }
        };
        UpdateButtons();
    }

    // every page, in the contents order (pages that aren't in it go at the end)
    private static List<Topic> Load()
    {
        var topics = new List<Topic>();
        if (!Directory.Exists(Folder)) return topics;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string group = "";
        void Add(string id)
        {
            string file = Path.Combine(Folder, id + ".md");
            if (!File.Exists(file) || !seen.Add(id)) return;
            string text = File.ReadAllText(file).Replace("\r", "");
            string title = text.Split('\n').FirstOrDefault(l => l.StartsWith("# "))?[2..].Trim() ?? id;
            topics.Add(new Topic(id, title, group, text));
        }
        string contents = Path.Combine(Folder, "contents.txt");
        if (File.Exists(contents))
            foreach (var raw in File.ReadAllLines(contents))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("## ")) group = line[3..].Trim();
                else Add(line);
            }
        group = "More";
        foreach (var file in Directory.GetFiles(Folder, "*.md").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            Add(Path.GetFileNameWithoutExtension(file));
        return topics;
    }

    private Topic? Find(string id) => _topics.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    private string? FirstId() => _topics.FirstOrDefault()?.Id;

    // the list, with group headers. while searching only the pages that have every word
    private void ShowList()
    {
        var shown = _terms.Length == 0 ? _topics
            : _topics.Where(t => _terms.All(w => t.Text.Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var items = new List<Topic>();
        string? group = null;
        foreach (var t in shown)
        {
            if (t.Group != group) { group = t.Group; if (group.Length > 0) items.Add(new Topic("", group.ToUpperInvariant(), group, "", IsGroup: true)); }
            items.Add(t);
        }
        _listing = true;
        TopicList.ItemsSource = items;
        TopicList.SelectedItem = items.FirstOrDefault(t => !t.IsGroup && t.Id == _current);
        _listing = false;
        SearchInfo.Visibility = _terms.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        SearchInfo.Text = shown.Count == 0 ? "No page has all of those words." : shown.Count == 1 ? "1 page" : $"{shown.Count} pages";
    }

    private void Go(string? id, bool remember)
    {
        if (id == null || Find(id) is not { } topic)
        {
            Viewer.Document = HelpMarkdown.Render("# The guide is missing\n\nThe Help folder next to LufiaForge.exe wasn't found. Installing the latest version puts it back.", Folder, _ => { }, _terms);
            return;
        }
        if (remember && _current != null && _current != topic.Id) { _back.Add(_current); _forward.Clear(); }
        _current = topic.Id;
        Viewer.Document = HelpMarkdown.Render(topic.Text, Folder, link => Go(link, remember: true), _terms);
        Title = $"{topic.Title} - Lufia Forge Help Guide";
        _listing = true;
        TopicList.SelectedItem = (TopicList.ItemsSource as IEnumerable<Topic>)?.FirstOrDefault(t => !t.IsGroup && t.Id == topic.Id);
        if (TopicList.SelectedItem != null) TopicList.ScrollIntoView(TopicList.SelectedItem);
        _listing = false;
        UpdateButtons();
        // back to the top of the page
        Dispatcher.BeginInvoke(() => FindScroll(Viewer)?.ScrollToTop(), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private static ScrollViewer? FindScroll(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ScrollViewer sv) return sv;
            if (FindScroll(child) is { } found) return found;
        }
        return null;
    }

    private void UpdateButtons()
    {
        BackButton.IsEnabled = _back.Count > 0;
        ForwardButton.IsEnabled = _forward.Count > 0;
    }

    private void TopicList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_listing || TopicList.SelectedItem is not Topic { IsGroup: false } t) return;
        Go(t.Id, remember: true);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _terms = SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(w => w.Length > 1).ToArray();
        ShowList();
        // the open page shows the words too
        if (_current != null && Find(_current) is { } topic)
            Viewer.Document = HelpMarkdown.Render(topic.Text, Folder, link => Go(link, remember: true), _terms);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_back.Count == 0) return;
        if (_current != null) _forward.Add(_current);
        string id = _back[^1]; _back.RemoveAt(_back.Count - 1);
        Go(id, remember: false);
    }

    private void Forward_Click(object sender, RoutedEventArgs e)
    {
        if (_forward.Count == 0) return;
        if (_current != null) _back.Add(_current);
        string id = _forward[^1]; _forward.RemoveAt(_forward.Count - 1);
        Go(id, remember: false);
    }

    private void Home_Click(object sender, RoutedEventArgs e) => Go(FirstId(), remember: true);
}

// turns a help page into a FlowDocument. knows: # ## ### headings, paragraphs, "- " and "1. " lists (lines
// indented 2 spaces carry on the item), "> " tip boxes, ![caption](images/x.png) pictures on their own line,
// and inline **bold**, `code` and [text](page-id) links
public static class HelpMarkdown
{
    private static readonly Regex InlineRx = new(@"\*\*(.+?)\*\*|`([^`]+)`|\[([^\]]+)\]\(([^)\s]+)\)", RegexOptions.Compiled);
    private static readonly Regex ImageRx = new(@"^!\[(.*)\]\(([^)]+)\)$", RegexOptions.Compiled);
    private static readonly Regex NumberRx = new(@"^\d+\.\s+", RegexOptions.Compiled);

    private static Brush Res(string key, Brush fallback) => Application.Current?.TryFindResource(key) as Brush ?? fallback;

    public static FlowDocument Render(string text, string folder, Action<string> follow, string[] highlight)
    {
        var gold = Res("GoldBrush", Brushes.Goldenrod);
        var goldLight = Res("GoldLightBrush", Brushes.Gold);
        var primary = Res("TextPrimaryBrush", Brushes.White);
        var secondary = Res("TextSecondaryBrush", Brushes.Gray);
        var surface = Res("SurfacePurpleBrush", Brushes.DarkSlateBlue);
        var border = Res("BorderPurpleBrush", Brushes.SlateBlue);
        var mark = new SolidColorBrush(Color.FromArgb(0x90, 0xC8, 0x94, 0x2A));

        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 14, Foreground = primary, Background = Brushes.Transparent,
            PagePadding = new Thickness(32, 22, 32, 40), MaxPageWidth = 1040, TextAlignment = TextAlignment.Left, LineHeight = 21,
        };

        // text with the search words marked
        void AddText(InlineCollection into, string s, Func<string, Inline> make)
        {
            if (highlight.Length == 0) { into.Add(make(s)); return; }
            int at = 0;
            while (at < s.Length)
            {
                int best = -1, len = 0;
                foreach (var w in highlight)
                {
                    int i = s.IndexOf(w, at, StringComparison.OrdinalIgnoreCase);
                    if (i >= 0 && (best < 0 || i < best)) { best = i; len = w.Length; }
                }
                if (best < 0) { into.Add(make(s[at..])); break; }
                if (best > at) into.Add(make(s[at..best]));
                var hit = make(s.Substring(best, len)); hit.Background = mark;
                into.Add(hit);
                at = best + len;
            }
        }

        void AddInlines(InlineCollection into, string s)
        {
            int at = 0;
            foreach (Match m in InlineRx.Matches(s))
            {
                if (m.Index > at) AddText(into, s[at..m.Index], t => new Run(t));
                if (m.Groups[1].Success)
                    AddText(into, m.Groups[1].Value, t => new Run(t) { FontWeight = FontWeights.SemiBold, Foreground = goldLight });
                else if (m.Groups[2].Success)
                    AddText(into, m.Groups[2].Value, t => new Run(t) { FontFamily = new FontFamily("Consolas"), Background = surface });
                else
                {
                    string target = m.Groups[4].Value;
                    var link = new Hyperlink { Foreground = goldLight, Cursor = Cursors.Hand, ToolTip = "Opens that page of the guide" };
                    link.Inlines.Add(new Run(m.Groups[3].Value));
                    link.Click += (_, _) => follow(target);
                    into.Add(link);
                }
                at = m.Index + m.Length;
            }
            if (at < s.Length) AddText(into, s[at..], t => new Run(t));
        }

        var paragraph = new List<string>();
        var tip = new List<string>();
        List? list = null;
        ListItem? item = null;
        var itemText = new List<string>();

        void FlushItem()
        {
            if (item == null) return;
            var p = new Paragraph { Margin = new Thickness(0, 0, 0, 4) };
            AddInlines(p.Inlines, string.Join(" ", itemText));
            item.Blocks.Add(p);
            item = null; itemText.Clear();
        }
        void FlushList() { FlushItem(); if (list != null) { doc.Blocks.Add(list); list = null; } }
        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            var p = new Paragraph { Margin = new Thickness(0, 0, 0, 12) };
            AddInlines(p.Inlines, string.Join(" ", paragraph));
            doc.Blocks.Add(p);
            paragraph.Clear();
        }
        void FlushTip()
        {
            if (tip.Count == 0) return;
            var p = new Paragraph { Margin = new Thickness(0, 2, 0, 14), Padding = new Thickness(12, 8, 12, 8), Background = surface, BorderBrush = gold, BorderThickness = new Thickness(3, 0, 0, 0) };
            AddInlines(p.Inlines, string.Join(" ", tip));
            doc.Blocks.Add(p);
            tip.Clear();
        }
        void FlushAll() { FlushParagraph(); FlushTip(); FlushList(); }

        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            string line = raw.TrimEnd();
            string trimmed = line.Trim();
            if (trimmed.Length == 0) { FlushAll(); continue; }

            // a list item carries on onto indented lines
            if (item != null && line.StartsWith("  ") && !trimmed.StartsWith("- ") && !NumberRx.IsMatch(trimmed)) { itemText.Add(trimmed); continue; }

            if (trimmed.StartsWith("#"))
            {
                FlushAll();
                int level = trimmed.TakeWhile(c => c == '#').Count();
                string title = trimmed[level..].Trim();
                var h = new Paragraph
                {
                    FontWeight = FontWeights.Bold, Foreground = level == 1 ? gold : goldLight,
                    FontSize = level switch { 1 => 26, 2 => 19, _ => 16 },
                    Margin = level switch { 1 => new Thickness(0, 0, 0, 12), 2 => new Thickness(0, 18, 0, 8), _ => new Thickness(0, 12, 0, 6) },
                };
                if (level == 2) { h.BorderBrush = border; h.BorderThickness = new Thickness(0, 0, 0, 1); h.Padding = new Thickness(0, 0, 0, 4); }
                AddText(h.Inlines, title, t => new Run(t));
                doc.Blocks.Add(h);
                continue;
            }
            if (ImageRx.Match(trimmed) is { Success: true } im)
            {
                FlushAll();
                AddImage(doc, Path.Combine(folder, im.Groups[2].Value.Replace('/', Path.DirectorySeparatorChar)), im.Groups[1].Value, secondary, border, AddInlines);
                continue;
            }
            if (trimmed.StartsWith(">"))
            {
                FlushParagraph(); FlushList();
                tip.Add(trimmed.TrimStart('>').Trim());
                continue;
            }
            bool bullet = trimmed.StartsWith("- ") || trimmed.StartsWith("* ");
            bool number = !bullet && NumberRx.IsMatch(trimmed);
            if (bullet || number)
            {
                FlushParagraph(); FlushTip();
                var style = bullet ? TextMarkerStyle.Disc : TextMarkerStyle.Decimal;
                if (list != null && list.MarkerStyle != style) FlushList();
                FlushItem();
                list ??= new List { MarkerStyle = style, Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(24, 0, 0, 0) };
                item = new ListItem();
                list.ListItems.Add(item);
                itemText.Add(bullet ? trimmed[2..].Trim() : NumberRx.Replace(trimmed, ""));
                continue;
            }
            FlushTip(); FlushList();
            paragraph.Add(trimmed);
        }
        FlushAll();
        return doc;
    }

    private static void AddImage(FlowDocument doc, string path, string caption, Brush secondary, Brush border, Action<InlineCollection, string> addInlines)
    {
        if (!File.Exists(path))
        {
            var missing = new Paragraph(new Run($"(picture missing: {Path.GetFileName(path)})")) { Foreground = secondary, FontStyle = FontStyles.Italic };
            doc.Blocks.Add(missing);
            return;
        }
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;   // the file isn't kept open
        bitmap.UriSource = new Uri(path);
        bitmap.EndInit();
        bitmap.Freeze();
        var image = new Image { Source = bitmap, Stretch = Stretch.Uniform, MaxWidth = bitmap.PixelWidth, HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand, ToolTip = "Click to see it full size" };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        image.MouseLeftButtonUp += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch (Exception) { }
        };
        var frame = new Border { BorderBrush = border, BorderThickness = new Thickness(1), Child = image, HorizontalAlignment = HorizontalAlignment.Left };
        doc.Blocks.Add(new BlockUIContainer(frame) { Margin = new Thickness(0, 6, 0, 4) });
        if (caption.Length > 0)
        {
            var p = new Paragraph { Foreground = secondary, FontSize = 12.5, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 0, 0, 16) };
            addInlines(p.Inlines, caption);
            doc.Blocks.Add(p);
        }
    }
}
