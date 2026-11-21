using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using LufiaForge.Core.Maps;

namespace LufiaForge.Modules.Common;

// the places on the full-screen world map (both games): a list per world, the full map drawn as it'll show in the
// game next to it, a click on the picture moves the picked place
public partial class WorldPlacesWindow : Window
{
    public partial class Row : ObservableObject
    {
        public int World { get; init; }
        [ObservableProperty] private string _name = "";
        [ObservableProperty] private int _x, _y;
        [ObservableProperty] private bool _town = true;
    }

    private readonly List<Row> _all;
    private readonly ObservableCollection<Row> _shown = new();
    private readonly Func<int, IReadOnlyList<WorldMapPictures.Place>, uint[]> _draw;
    private readonly Func<int, IReadOnlyList<(int X, int Y, string Name, bool Town)>> _defaults;
    private readonly Func<int, int, (int X, int Y)?> _toTile;
    private int _world;

    // what the user kept (null when cancelled)
    public List<(int World, int X, int Y, string Name, bool Town)>? Result { get; private set; }

    // draw(world, places) = the full map as 256 x 224 argb; defaults(world) = the entrances' places; toTile(x, y) =
    // the map tile at a full map pixel, or null off the world
    public WorldPlacesWindow(IReadOnlyList<string> worlds, IEnumerable<(int World, int X, int Y, string Name, bool Town)> places,
        Func<int, IReadOnlyList<WorldMapPictures.Place>, uint[]> draw, Func<int, IReadOnlyList<(int X, int Y, string Name, bool Town)>> defaults,
        Func<int, int, (int X, int Y)?> toTile)
    {
        InitializeComponent();
        _draw = draw; _defaults = defaults; _toTile = toTile;
        _all = places.Select(p => NewRow(p.World, p.X, p.Y, p.Name, p.Town)).ToList();
        Grid.ItemsSource = _shown;
        WorldBox.ItemsSource = worlds;
        WorldBox.SelectedIndex = 0;
    }

    private Row NewRow(int world, int x, int y, string name, bool town)
    {
        var row = new Row { World = world, Name = name, X = x, Y = y, Town = town };
        row.PropertyChanged += (_, _) => Redraw();
        return row;
    }

    private void WorldBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _world = Math.Max(0, WorldBox.SelectedIndex);
        _shown.Clear();
        foreach (var r in _all.Where(r => r.World == _world)) _shown.Add(r);
        Redraw();
    }

    private bool _redrawQueued;

    // draws the picture again once the current edit is done
    private void Redraw()
    {
        if (_redrawQueued) return;
        _redrawQueued = true;
        Dispatcher.BeginInvoke(() =>
        {
            _redrawQueued = false;
            var places = _shown.Select(r => new WorldMapPictures.Place(Math.Clamp(r.X, 0, 255), Math.Clamp(r.Y, 0, 255), r.Name, r.Town)).ToList();
            try
            {
                var pixels = _draw(_world, places);
                var bmp = BitmapSource.Create(WorldMapPictures.FullWidth, WorldMapPictures.FullHeight, 96, 96, PixelFormats.Bgra32, null,
                    pixels.SelectMany(BitConverter.GetBytes).ToArray(), WorldMapPictures.FullWidth * 4);
                Preview.Source = bmp;
                StatusText.Text = $"{_shown.Count} places on this world, {_shown.Count(r => r.Town)} of them towns.";
            }
            catch (Exception ex) { StatusText.Text = "The picture couldn't be drawn: " + ex.Message; }
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void Grid_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e) => Redraw();
    private void Grid_CurrentCellChanged(object? sender, EventArgs e) { }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var row = NewRow(_world, 128, 128, "New place", true);
        _all.Add(row);
        _shown.Add(row);
        Grid.SelectedItem = row;
        Grid.ScrollIntoView(row);
        Redraw();
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not Row row) return;
        _all.Remove(row);
        _shown.Remove(row);
        Redraw();
    }

    private void Fill_Click(object sender, RoutedEventArgs e)
    {
        var fresh = _defaults(_world);
        if (_shown.Count > 0 && MessageBox.Show($"Put back this world's {fresh.Count} places from its entrances? The {_shown.Count} in the list now go.",
                "Place names", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
        _all.RemoveAll(r => r.World == _world);
        _shown.Clear();
        foreach (var p in fresh)
        {
            var row = NewRow(_world, p.X, p.Y, p.Name, p.Town);
            _all.Add(row);
            _shown.Add(row);
        }
        Redraw();
    }

    private void Preview_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Grid.SelectedItem is not Row row) { StatusText.Text = "Pick a place in the list first, then click where it goes."; return; }
        var at = e.GetPosition(Preview);
        var tile = _toTile((int)(at.X * WorldMapPictures.FullWidth / Preview.ActualWidth), (int)(at.Y * WorldMapPictures.FullHeight / Preview.ActualHeight));
        if (tile == null) return;
        row.X = tile.Value.X;
        row.Y = tile.Value.Y;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
        Result = _all.Where(r => r.Name.Trim().Length > 0).Select(r => (r.World, Math.Clamp(r.X, 0, 255), Math.Clamp(r.Y, 0, 255), r.Name.Trim(), r.Town)).ToList();
        DialogResult = true;
    }
}
