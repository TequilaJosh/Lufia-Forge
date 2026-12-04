using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LufiaForge.Modules.Common;

// the radio's controls and playlist, on both Music pages. it sits in a PopOutHost, so its Pop out button can put it
// in a window of its own (and back)
public partial class MusicRadioView : UserControl
{
    private PopOutHost? _host;
    private MusicRadio? _radio;

    public MusicRadioView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            // the host is found while the radio is still on its page (in its own window there's none above it)
            _host ??= FindHost();
            PopButton.Content = _host is { IsPoppedOut: true } ? "Put back" : "Pop out";
            PopButton.Visibility = _host == null ? Visibility.Collapsed : Visibility.Visible;
            // the list is there before anything plays (the search on the other tab may have changed meanwhile)
            _radio?.EnsurePlaylist();
            ShowCurrent();
        };
        DataContextChanged += (_, e) =>
        {
            if (_radio != null) _radio.PropertyChanged -= Radio_PropertyChanged;
            _radio = e.NewValue as MusicRadio;
            if (_radio != null) _radio.PropertyChanged += Radio_PropertyChanged;
        };
    }

    private PopOutHost? FindHost()
    {
        for (DependencyObject? node = this; node != null; node = VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node))
            if (node is PopOutHost host) return host;
        return null;
    }

    private void Pop_Click(object sender, RoutedEventArgs e)
    {
        if (_host == null) return;
        if (_host.IsPoppedOut) _host.PutBack();
        else _host.PopOut();
    }

    // the song playing stays in view in the list
    private void Radio_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MusicRadio.Current)) Dispatcher.BeginInvoke(ShowCurrent, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void ShowCurrent()
    {
        if (_radio?.Current is { } track && IsLoaded) List.ScrollIntoView(track);
    }
}
