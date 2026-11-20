using System.Windows;
using System.Windows.Controls;

namespace LufiaForge.Modules.Lufia2;

public partial class L2CutscenesView : UserControl
{
    public L2CutscenesView()
    {
        InitializeComponent();
        Editor.CutsceneMode = true;
        DataContextChanged += (_, e) => { if (e.NewValue is L2CutscenesPage vm) Editor.Bind(vm.Editor); };
    }

    private L2CutscenesPage? Page => DataContext as L2CutscenesPage;

    private void NewCutscene_Click(object sender, RoutedEventArgs e)
    {
        if (Page?.CurrentRom == null || Page.CurrentMain == null) return;
        if (!Page.Editor.ConfirmLeave()) return;
        var window = new L2NewCutsceneWindow(Page, Page.Selected?.Map ?? Page.Editor.Map) { Owner = Window.GetWindow(this) };
        window.ShowDialog();
    }

    private void DeleteCutscene_Click(object sender, RoutedEventArgs e)
    {
        if (Page == null || Page.Selected == null) return;
        string? what = Page.DeleteDescription();
        if (what == null) return;
        if (MessageBox.Show(what + "\n\nDelete it?", "Delete cutscene", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Page.Delete();
    }
}
