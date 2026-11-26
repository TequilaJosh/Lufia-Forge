namespace LufiaForge.Modules.GameData.Views;

public partial class GameSettingsView : UserControl
{
    public GameSettingsView() => InitializeComponent();

    // the bag sort's categories: the picked one moves and stays picked
    private void SortUp_Click(object sender, System.Windows.RoutedEventArgs e) => MoveSort(-1);
    private void SortDown_Click(object sender, System.Windows.RoutedEventArgs e) => MoveSort(1);

    private void MoveSort(int step)
    {
        if (DataContext is not GameSettingsViewModel vm) return;
        int index = SortList.SelectedIndex, to = index + step;
        if (index < 0 || to < 0 || to >= vm.SortRows.Count) return;
        if (step < 0) vm.SortUpCommand.Execute(index); else vm.SortDownCommand.Execute(index);
        SortList.SelectedIndex = to;
        SortList.ScrollIntoView(SortList.SelectedItem);
    }
}
