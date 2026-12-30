namespace ClamGrid.Tests;

using System.Runtime.CompilerServices;

public sealed class GridRepeatedRowTests
{
    private const int Steps = 4;

    [Fact]
    public void GridShowsTheSameRowMoreThanOnce()
    {
        // Arrange
        using var grid = CreateGrid();
        ObservableCollection<string> rows = ["a", "b", "a"];

        // Act
        grid.ItemsSource = rows;

        // Assert
        Assert.Equal(3, grid.RowCount);

        // Act
        rows.Add("a");
        grid.Attach(300, 200);
        rows.Add("b");
        grid.Paint();

        // Assert
        Assert.Equal(["a", "b", "a", "a", "b"], grid.DataView!.Items);

        // Act
        grid.Press(50, 100);
        grid.Release(50, 100);

        // Assert
        Assert.Equal([false, false, true, false, false], Selection(grid.DataView));
        Assert.Equal(["a"], grid.SelectedItems);
    }

    [Fact]
    public void NullAndValueTypesAreStillRefused()
    {
        // Arrange
        using var grid = CreateGrid();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => grid.ItemsSource = new List<string?> { "a", "a", null });
        Assert.Throws<ArgumentException>(() => grid.ItemsSource = new List<int> { 1, 1 });
        Assert.Null(grid.ItemsSource);
    }

    [Fact]
    public void KeySelectorStillNeedsUniqueKeys()
    {
        // Arrange
        var row = new Row(1, 1);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new GridDataView<Row>(new[] { row, row }, static x => x.Id));
    }

    [Fact]
    public void FirstRowIsItsOwnKeyAndTheOthersHaveStableKeys()
    {
        // Arrange
        var row = new Row(1, 1);
        using var view = new GridDataView<Row>(new[] { row, row, row });
        var keys = Enumerable.Range(0, 3).Select(view.GetRowKey).ToArray();

        // Act
        view.Refresh();

        // Assert
        Assert.Same(row, keys[0]);
        Assert.Equal(3, keys.Distinct().Count());
        Assert.Equal([0, 1, 2], keys.Select(view.IndexOfKey));
        for (var i = 0; i < 3; i++)
        {
            Assert.Same(keys[i], view.GetRowKey(i));
        }
    }

    [Fact]
    public void KeysOfTheOthersAreAcceptedByAnotherViewOfTheSameRows()
    {
        // Arrange
        Row[] rows = [new(1, 1), new(2, 2)];
        using var grid = CreateGrid();
        grid.ItemsSource = new[] { rows[0], rows[1], rows[0] };
        grid.Attach(300, 200);
        grid.DataView!.SetSelected(2, true);
        var saved = grid.SelectedKeys;

        // Act
        grid.ItemsSource = new[] { rows[0], rows[0], rows[1], rows[0] };

        // Assert
        Assert.Equal([false, true, false, false], Selection(grid.DataView));

        // Act
        grid.ClearSelection();
        grid.SelectedKeys = saved;

        // Assert
        Assert.Equal([false, true, false, false], Selection(grid.DataView));
        Assert.Equal(saved, grid.SelectedKeys);
        Assert.True(grid.TryToggleSelectionByKey(saved[0], out var selected));
        Assert.False(selected);
    }

    [Fact]
    public void RowsWithEqualValuesAreNotTheSameRow()
    {
        // Arrange
        var first = new EqualRow(1);
        var second = new EqualRow(1);
        using var view = new GridDataView<EqualRow>(new[] { first, second, first, second });

        // Act
        view.SetSelected(3, true);

        // Assert
        Assert.Equal(first.Value, second.Value);
        Assert.Same(first, view.GetRowKey(0));
        Assert.Same(second, view.GetRowKey(1));
        Assert.Equal([false, false, false, true], Selection(view));

        // Act
        view.SetSelectedKeys([view.GetRowKey(2)]);

        // Assert
        Assert.Equal([false, false, true, false], Selection(view));
    }

    [Fact]
    public void KeyIsComparedByTheReferenceAndTheNumber()
    {
        // Arrange
        var row = new EqualRow(1);
        var key = new GridRepeatedRow(row, 2);

        // Act & Assert
        Assert.True(key.Equals(new GridRepeatedRow(row, 2)));
        Assert.False(key.Equals(new GridRepeatedRow(row, 3)));
        Assert.False(key.Equals(new GridRepeatedRow(new EqualRow(1), 2)));
    }

    [Fact]
    public void SameRowIsObservedOnce()
    {
        // Arrange
        var row = new Row(1, 1);
        ObservableCollection<Row> rows = [row, row];
        using var view = new GridDataView<Row>(rows);
        var changes = 0;
        view.Changed += (_, _) => changes++;

        // Act
        row.Value = 2;

        // Assert
        Assert.Equal(1, changes);

        // Act
        rows.RemoveAt(0);
        row.Value = 3;

        // Assert
        Assert.Equal(3, changes);
    }

    [Fact]
    public void SameRowCanBeDragged()
    {
        // Arrange
        var row = new Row(1, 1);
        ObservableCollection<Row> rows = [row, new(2, 2), row];
        using var view = new GridDataView<Row>(rows);
        var mover = new GridRowMover<Row>(rows, view);

        // Act
        var moved = mover.Move(view.GetRowKey(2), 1);

        // Assert
        Assert.True(moved);
        Assert.Equal([1, 1, 2], view.Select(static x => x.Id));
    }

    [Fact]
    public void SortCallbackMustReturnTheSameRowAsOftenAsItWasGiven()
    {
        // Arrange
        Row[] rows = [new(1, 1), new(2, 2)];
        using var view = new GridDataView<Row>(new[] { rows[1], rows[0], rows[1] });
        var output = new StrongBox<Row[]>([rows[0], rows[1], rows[1]]);
        view.SetSortCallback(["value"], (_, _) => output.Value!);

        // Act & Assert
        Assert.Equal(GridSortStatus.Applied, view.SortBy("value").Status);
        Assert.Equal([1, 2, 2], view.Select(static x => x.Id));

        // Arrange
        output.Value = [rows[1], rows[0], rows[0]];

        // Act & Assert
        Assert.Equal(GridSortStatus.Failed, view.SortBy("value").Status);

        // Arrange
        output.Value = [rows[1], rows[1], rows[1]];

        // Act & Assert
        Assert.Equal(GridSortStatus.Failed, view.SortBy("value").Status);
        Assert.Equal([1, 2, 2], view.Select(static x => x.Id));
    }

    [Fact]
    public void SelectionNeverMovesToAnotherRow()
    {
        // Arrange
        var operations = Scenario.OperationCount;
        var total = (int)Math.Pow(operations, Steps);

        // Act & Assert
        for (var sequence = 0; sequence < total; sequence++)
        {
            using var scenario = new Scenario();
            var rest = sequence;
            for (var step = 0; step < Steps; step++)
            {
                scenario.Run(rest % operations, step);
                scenario.Verify(sequence, step);
                rest /= operations;
            }
        }
    }

    private static TestGridView CreateGrid()
    {
        var grid = new TestGridView { RowHeight = 40, ColumnHeadersVisible = false, RowHeadersVisible = false };
        grid.ColumnDefinitions.Add(new GridColumn("text", "Text", new GridValueAccessor<object, object>(static x => x)) { Width = GridColumnWidth.Absolute(100) });
        return grid;
    }

    private static bool[] Selection(IGridDataView view) => Enumerable.Range(0, view.Items.Count).Select(view.IsSelected).ToArray();

    private sealed class Scenario : IDisposable
    {
        public const int OperationCount = 11;

        private readonly RowCollection rows;
        private readonly GridDataView<Row> view;
        private HashSet<(int Id, int Number)> expected = [];
        private HashSet<(int Id, int Number)> savedExpected = [];
        private IReadOnlyList<object> savedKeys = [];

        public Scenario()
        {
            var first = new Row(1, 3);
            var second = new Row(2, 1);
            var third = new Row(3, 2);
            rows = [first, second, first, third, second, first];
            view = new GridDataView<Row>(rows);
            view.RegisterSort("value", static x => x.Value);
            Toggle(2);
            Toggle(4);
        }

        public void Dispose() => view.Dispose();

        public void Run(int operation, int step)
        {
            var count = rows.Count;
            switch (operation)
            {
                case 0:
                    view.SortBy("value", GridSortCycle.AscendingDescendingNone);
                    break;
                case 1:
                    view.Filter = view.Filter is null ? static x => x.Value != 3 : null;
                    break;
                case 2:
                    rows.Insert(step % (count + 1), rows[count / 2]);
                    break;
                case 3:
                    rows.RemoveAt(0);
                    break;
                case 4:
                    rows.RemoveAt(count - 1);
                    break;
                case 5:
                    rows.Replace(rows.Reverse().Skip(step % 2).ToArray());
                    break;
                case 6:
                    Toggle((step * 2) % Math.Max(1, view.Count));
                    break;
                case 7:
                    view.SelectAll();
                    expected = Numbers().ToHashSet();
                    break;
                case 8:
                    savedKeys = view.SelectedKeys;
                    savedExpected = [.. expected];
                    break;
                case 9:
                    view.SetSelectedKeys(savedKeys);
                    expected = [.. savedExpected];
                    break;
                default:
                    rows[count / 2].Value = 3 - step;
                    break;
            }

            expected.IntersectWith(Numbers());
        }

        public void Verify(int sequence, int step)
        {
            var shown = rows.Where(x => view.Filter?.Invoke(x) ?? true).ToArray();
            var valid = shown.Select(static x => x.Id).Order().SequenceEqual(view.Select(static x => x.Id).Order());
            if (view.SortOrders is [var order])
            {
                var values = view.Select(static x => x.Value).ToArray();
                valid &= values.SequenceEqual(order.Descending ? values.OrderDescending() : values.Order());
            }
            else
            {
                valid &= shown.SequenceEqual(view);
            }

            var numbers = Numbers().ToArray();
            for (var i = 0; i < numbers.Length; i++)
            {
                valid &= view.IsSelected(i) == expected.Contains(numbers[i]);
                valid &= view.IndexOfKey(view.GetRowKey(i)) == i;
            }

            valid &= (view.SelectedCount == expected.Count) && (view.SelectedItems.Count == expected.Count);
            Assert.True(valid, $"sequence=[{sequence}], step=[{step}]");
        }

        private void Toggle(int index)
        {
            if (!view.TryToggleSelection(index, out var selected))
            {
                return;
            }

            var number = Numbers().ElementAt(index);
            if (selected)
            {
                expected.Add(number);
            }
            else
            {
                expected.Remove(number);
            }
        }

        private IEnumerable<(int Id, int Number)> Numbers() => view.Select((x, index) => (x.Id, view.Take(index + 1).Count(y => y.Id == x.Id)));
    }

    private sealed class RowCollection : ObservableCollection<Row>
    {
        public void Replace(IEnumerable<Row> rows)
        {
            Items.Clear();
            foreach (var row in rows)
            {
                Items.Add(row);
            }

            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    private sealed record EqualRow(int Value);

    private sealed class Row(int id, int value) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id => id;

        public int Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        } = value;
    }
}
