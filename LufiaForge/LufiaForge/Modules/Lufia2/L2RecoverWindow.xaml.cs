using System.Windows;
using System.Windows.Input;
using LufiaForge.Core.Lufia2;

namespace LufiaForge.Modules.Lufia2;

// Recover... on the events page: the removed events of the open map (kept in the project, or found in older copies of
// it) and a button to put one back
public partial class L2RecoverWindow : Window
{
    public sealed record Row(L2Recovery.Found Found, string Title, string Detail);

    private readonly L2EventsPage _page;
    private readonly List<L2Recovery.Found> _found = new();
    private bool _lookedInCopies;

    public L2RecoverWindow(L2EventsPage page)
    {
        InitializeComponent();
        _page = page;
        HeaderText.Text = $"Recover an event of {page.CurrentMapName} (map {page.CurrentMap:X2})";
        _found.AddRange(page.Recoverable(copies: false));
        // nothing kept in the project yet: the older copies are the only place to look, so look right away
        if (_found.Count == 0) LookInCopies();
        Fill();
    }

    private void Fill()
    {
        FoundList.ItemsSource = _found.Select(f => new Row(f, f.Title,
            $"{f.Script.Steps.Count} steps, {f.Source} ({f.When:yyyy-MM-dd HH:mm})" + (f.Kept != null ? "" : ", as it was in that copy"))).ToList();
        StatusText.Text = _found.Count > 0
            ? $"{_found.Count} found." + (_lookedInCopies ? "" : " Look in older copies finds more (the project's backup and the ROM files next to it).")
            : _lookedInCopies ? "Nothing removed from this map was found: not in this project, nor in the copies in its folder. Another file... looks somewhere else."
            : "Nothing removed from this map is kept in this project.";
        RestoreButton.IsEnabled = false;
    }

    private void LookInCopies()
    {
        Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try
        {
            foreach (var found in _page.Recoverable(copies: true))
                if (!_found.Any(f => f.Source == found.Source && f.Head == found.Head && f.Id == found.Id && f.Script.Steps.Count == found.Script.Steps.Count)) _found.Add(found);
        }
        finally { Mouse.OverrideCursor = null; }
        _lookedInCopies = true;
        CopiesButton.IsEnabled = false;
    }

    private void Copies_Click(object sender, RoutedEventArgs e) { LookInCopies(); Fill(); }

    private void File_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Lufia Forge projects and ROMs (*.lfproj;*.bak;*.sfc;*.smc)|*.lfproj;*.bak;*.sfc;*.smc|All files (*.*)|*.*",
            Title = "Look for removed events in",
        };
        if (dialog.ShowDialog(this) != true) return;
        Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        List<L2Recovery.Found> more;
        try { more = _page.RecoverableIn(dialog.FileName); }
        finally { Mouse.OverrideCursor = null; }
        _found.InsertRange(0, more);
        Fill();
        if (more.Count == 0) StatusText.Text = $"{System.IO.Path.GetFileName(dialog.FileName)} has no event of this map that the map doesn't have now (or it isn't a Lufia II ROM or project).";
    }

    private void FoundList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e) =>
        RestoreButton.IsEnabled = FoundList.SelectedItem != null;

    private void FoundList_DoubleClick(object sender, MouseButtonEventArgs e) { if (FoundList.SelectedItem != null) Restore(); }

    private void Restore_Click(object sender, RoutedEventArgs e) => Restore();

    private void Restore()
    {
        if (FoundList.SelectedItem is not Row row) return;
        string note = _page.RestoreEvent(row.Found);
        if (note.StartsWith("Not put back", StringComparison.Ordinal)) { StatusText.Text = note; return; }
        MessageBox.Show(this, note, "Recover an event", MessageBoxButton.OK);
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
