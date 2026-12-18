using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Adawat.App;

/// <summary>
/// A vertical drag-and-drop list used by the Order page. Rows can be dragged onto another
/// row's upper or lower half to move before or after it; the callback receives the new order.
/// </summary>
internal sealed class OrderList : StackPanel
{
    private const string DragFormat = "Adawat.OrderList.Id";

    internal sealed record OrderItem(string Id, string Label, string Icon);

    private readonly List<OrderItem> _items;
    private readonly Action<IReadOnlyList<string>> _changed;
    private string? _pressedId;
    private Point _pressPoint;
    private bool _dragging;
    private Border? _indicatorRow;
    private bool _indicatorAfter;

    public OrderList(IEnumerable<OrderItem> items, Action<IReadOnlyList<string>> changed)
    {
        _items = [.. items];
        _changed = changed;
        DragLeave += (_, _) => { if (!IsMouseOver) ClearIndicator(); };
        RenderItems();
    }

    public IReadOnlyList<string> OrderedIds => _items.Select(item => item.Id).ToList();

    private void RenderItems()
    {
        Children.Clear();
        if (_items.Count == 0)
        {
            var empty = UI.Caption("No enabled items.");
            empty.Margin = new Thickness(2, 4, 2, 4);
            Children.Add(empty);
            return;
        }
        for (var i = 0; i < _items.Count; i++) Children.Add(BuildRow(_items[i], i));
    }

    private Border BuildRow(OrderItem item, int index)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var grip = UI.Icon("\uE76F", 12, Theme.Muted);
        grip.Margin = new Thickness(0, 0, 9, 0);
        grid.Children.Add(grip);

        if (!string.IsNullOrEmpty(item.Icon))
        {
            var glyph = UI.Icon(item.Icon, 13, Theme.Accent);
            glyph.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(glyph, 1);
            grid.Children.Add(glyph);
        }

        var label = UI.Text(item.Label, 12.5, FontWeights.Medium, Theme.Ink);
        Grid.SetColumn(label, 2);
        grid.Children.Add(label);

        var number = UI.Text((index + 1).ToString(), 11, FontWeights.Normal, Theme.Muted);
        Grid.SetColumn(number, 3);
        grid.Children.Add(number);

        var row = new Border
        {
            Height = 36,
            Margin = new Thickness(0, 0, 0, 5),
            Padding = new Thickness(10, 0, 10, 0),
            BorderThickness = new Thickness(1),
            CornerRadius = Theme.SmallRadius,
            Background = Theme.Field,
            BorderBrush = Theme.Line,
            Cursor = Cursors.SizeAll,
            Child = grid,
            AllowDrop = true,
            ToolTip = "Drag to reorder",
        };

        row.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left) return;
            _pressedId = item.Id;
            _pressPoint = e.GetPosition(this);
        };
        row.MouseMove += (_, e) =>
        {
            if (_pressedId != item.Id || _dragging || e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(this);
            if (Math.Abs(pos.X - _pressPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(pos.Y - _pressPoint.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            BeginDrag(row, item);
        };
        row.DragOver += (_, e) =>
        {
            if (!e.Data.GetDataPresent(DragFormat) || e.Data.GetData(DragFormat) is not string source || source == item.Id)
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }
            ShowIndicator(row, e.GetPosition(row).Y > row.ActualHeight / 2);
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        };
        row.Drop += (_, e) =>
        {
            if (!e.Data.GetDataPresent(DragFormat) || e.Data.GetData(DragFormat) is not string source) return;
            MoveItem(source, item.Id, e.GetPosition(row).Y > row.ActualHeight / 2);
            e.Handled = true;
        };
        return row;
    }

    private void BeginDrag(Border row, OrderItem item)
    {
        _dragging = true;
        row.Opacity = 0.55;
        try
        {
            var data = new DataObject(DragFormat, item.Id);
            DragDrop.DoDragDrop(row, data, DragDropEffects.Move);
        }
        finally
        {
            _dragging = false;
            _pressedId = null;
            row.Opacity = 1;
            ClearIndicator();
        }
    }

    private void MoveItem(string sourceId, string targetId, bool after)
    {
        if (sourceId == targetId) return;
        var sourceIndex = _items.FindIndex(item => item.Id == sourceId);
        if (sourceIndex < 0) return;
        var moved = _items[sourceIndex];
        _items.RemoveAt(sourceIndex);
        var targetIndex = _items.FindIndex(item => item.Id == targetId);
        if (targetIndex < 0)
        {
            _items.Insert(sourceIndex, moved);
            return;
        }
        _items.Insert(after ? targetIndex + 1 : targetIndex, moved);
        RenderItems();
        _changed(OrderedIds);
    }

    private void ShowIndicator(Border row, bool after)
    {
        if (ReferenceEquals(_indicatorRow, row) && _indicatorAfter == after) return;
        ClearIndicator();
        _indicatorRow = row;
        _indicatorAfter = after;
        row.SetResourceReference(Border.BorderBrushProperty, "Theme.Accent");
        row.BorderThickness = after ? new Thickness(1, 1, 1, 3) : new Thickness(1, 3, 1, 1);
    }

    private void ClearIndicator()
    {
        if (_indicatorRow is null) return;
        _indicatorRow.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
        _indicatorRow.BorderThickness = new Thickness(1);
        _indicatorRow = null;
    }
}
