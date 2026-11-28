namespace LufiaForge.Modules.GameData;

public partial class GameDataView : UserControl
{
    public GameDataView()
    {
        InitializeComponent();
        // a page that shows (picked here, or the Game Data tab shown again) picks up what other pages and tabs changed
        foreach (var item in Pages.Items.OfType<System.Windows.Controls.TabItem>())
            if (item.Content is System.Windows.FrameworkElement page)
                page.IsVisibleChanged += (_, e) => { if (e.NewValue is true && page.DataContext is GameDataEditorBase vm) vm.Recheck(); };
        // switching pages here writes every page's edits into the rom first, as switching the app's top tabs does (the map
        // editor and events used to be top tabs of their own, and the next page reads what the last one changed)
        Pages.SelectionChanged += (_, e) =>
        {
            if (e.OriginalSource == Pages && System.Windows.Application.Current?.MainWindow?.DataContext is LufiaForge.ViewModels.MainViewModel main)
                main.WritePendingEdits();
        };
    }
}
