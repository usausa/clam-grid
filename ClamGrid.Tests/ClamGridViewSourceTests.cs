namespace ClamGrid.Tests;

public sealed class ClamGridViewSourceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SelectedKeysWaitForRowsThatArriveLater(bool keysFirst)
    {
        // Arrange
        var model = new Model { Keys = [1, 3] };
        using var grid = new TestGridView();
        Bind(grid, keysFirst);
        grid.BindingContext = model;
        grid.Attach(300, 400);

        // Assert
        Assert.Equal([1, 3], model.Keys);
        Assert.Equal(0, grid.SelectedCount);

        // Act
        using var view = CreateView(5);
        model.Rows = view;

        // Assert
        Assert.Equal([1, 3], view.SelectedKeys);
        Assert.Equal([1, 3], model.Keys);
        Assert.Equal([1, 3], grid.SelectedKeys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SelectedKeysAreAppliedInAnyBindingOrder(bool keysFirst)
    {
        // Arrange
        using var view = CreateView(5);
        var model = new Model { Keys = [1, 3, 9], Rows = view };
        using var grid = new TestGridView();
        Bind(grid, keysFirst);

        // Act
        grid.BindingContext = model;

        // Assert
        Assert.Equal([1, 3], view.SelectedKeys);
        Assert.Equal([1, 3], model.Keys);
    }

    [Fact]
    public void KeysWithoutARowAreStillDroppedFromAnEmptyList()
    {
        // Arrange
        ObservableCollection<Row> rows = [];
        using var view = new GridDataView<Row>(rows, static x => x.Id);
        var model = new Model { Keys = [1], Rows = view };
        using var grid = new TestGridView();
        Bind(grid, true);

        // Act
        grid.BindingContext = model;
        rows.Add(new Row(1));

        // Assert
        Assert.Empty(model.Keys);
        Assert.Equal(0, view.SelectedCount);
    }

    [Fact]
    public void SelectionAndSortAreKeptWhileTheSourceIsNull()
    {
        // Arrange
        using var first = CreateView(5);
        using var second = CreateView(3);
        var model = new Model { Rows = first };
        using var grid = CreateAttachedGrid(model);
        first.SetSelectedKeys([1, 4]);
        first.RestoreSortOrders([new GridSortOrder("id", true)]);

        // Act
        model.Rows = null;

        // Assert
        Assert.Equal([1, 4], model.Keys);
        Assert.Single(model.Orders!);

        // Act
        model.Rows = second;

        // Assert
        Assert.Equal([1], second.SelectedKeys);
        Assert.Equal([1], model.Keys);
        Assert.Equal([2, 1, 0], second.Select(static x => x.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StateOfANewViewWins(bool touched)
    {
        // Arrange
        using var first = CreateView(5);
        var model = new Model { Rows = first };
        using var grid = CreateAttachedGrid(model);
        if (touched)
        {
            first.SetSelected(0, true);
            first.SetSelected(0, false);
            first.SortBy("id");
            first.RestoreSortOrders([]);
        }

        using var second = CreateView(8);
        second.SetSelected(6, true);
        second.RestoreSortOrders([new GridSortOrder("id", true)]);

        // Act
        model.Rows = second;

        // Assert
        Assert.Equal([6], second.SelectedKeys);
        Assert.Equal([6], model.Keys);
        Assert.Equal([new GridSortOrder("id", true)], second.SortOrders);
        Assert.Equal(second.SortOrders, model.Orders);
    }

    [Fact]
    public void EachStateOfANewViewIsDecidedOnItsOwn()
    {
        // Arrange
        using var first = CreateView(5);
        var model = new Model { Rows = first };
        using var grid = CreateAttachedGrid(model);
        first.SetSelectedKeys([2]);
        first.RestoreSortOrders([new GridSortOrder("id", true)]);
        using var selected = CreateView(5);
        selected.SetSelectedKeys([4]);
        using var plain = CreateView(5);

        // Act
        model.Rows = selected;

        // Assert
        Assert.Equal([4], selected.SelectedKeys);
        Assert.Equal([new GridSortOrder("id", true)], selected.SortOrders);

        // Act
        model.Rows = plain;

        // Assert
        Assert.Equal([4], plain.SelectedKeys);
        Assert.Equal([new GridSortOrder("id", true)], plain.SortOrders);
    }

    [Fact]
    public void ValuesAssignedBeforeTheViewAreAppliedOverItsState()
    {
        // Arrange
        using var view = CreateView(5);
        view.SetSelectedKeys([4]);
        view.RestoreSortOrders([new GridSortOrder("id", true)]);
        using var grid = new TestGridView();
        grid.SelectedKeys = [1];
        grid.SortOrders = [];

        // Act
        grid.ItemsSource = view;

        // Assert
        Assert.Equal([1], view.SelectedKeys);
        Assert.Empty(view.SortOrders);

        // Arrange
        using var next = CreateView(5);
        next.SetSelectedKeys([4]);
        next.RestoreSortOrders([new GridSortOrder("id", true)]);

        // Act
        grid.ItemsSource = next;

        // Assert
        Assert.Equal([4], next.SelectedKeys);
        Assert.Single(next.SortOrders);
    }

    [Fact]
    public void ChangesMadeWhileDetachedAreWrittenBackOnAttach()
    {
        // Arrange
        using var view = CreateView(5);
        var model = new Model { Rows = view };
        using var grid = CreateAttachedGrid(model);
        view.SetSelectedKeys([2, 4]);
        view.SortBy("id");
        var changes = 0;
        grid.SelectionChanged += (_, _) => changes++;

        // Act
        grid.Handler = null;
        view.ClearSelection();
        view.RestoreSortOrders([]);
        view.SelectionMode = GridSelectionMode.SingleToggle;

        // Assert
        Assert.Equal([2, 4], model.Keys);

        // Act
        grid.Attach(300, 400);

        // Assert
        Assert.Empty(model.Keys!);
        Assert.Empty(model.Orders!);
        Assert.Equal(GridSelectionMode.SingleToggle, grid.GetValue(ClamGridView.SelectionModeProperty));
        Assert.Equal(1, changes);

        // Act
        grid.Handler = null;
        grid.Attach(300, 400);

        // Assert
        Assert.Equal(1, changes);
    }

    [Fact]
    public void RowsRemovedFromAPlainListWhileDetachedLeaveSelectedKeys()
    {
        // Arrange
        ObservableCollection<Row> rows = [new(0), new(1)];
        var model = new Model { Rows = rows };
        using var grid = CreateAttachedGrid(model);
        grid.SelectAll();

        // Act
        grid.Handler = null;
        rows.RemoveAt(0);
        grid.Attach(300, 400);

        // Assert
        Assert.Equal([rows[0]], model.Keys);
    }

    [Fact]
    public void FirstAttachWritesOnlyAStateThatExists()
    {
        // Arrange
        using var view = CreateView(5);
        var model = new Model { Rows = view };
        using var grid = new TestGridView();
        Bind(grid, false);
        grid.BindingContext = model;

        // Act
        grid.Attach(300, 400);

        // Assert
        Assert.Null(model.Keys);
        Assert.Null(model.Orders);

        // Act
        using var next = CreateView(5);
        model.Rows = next;

        // Assert
        Assert.Null(model.Keys);
        Assert.Null(model.Orders);

        // Act
        grid.Handler = null;
        next.SetSelectedKeys([3]);
        grid.Attach(300, 400);

        // Assert
        Assert.Equal([3], model.Keys);
        Assert.Null(model.Orders);
    }

    [Fact]
    public void NullLeavesTheStateOfTheViewAndIsNotReplaced()
    {
        // Arrange
        using var view = CreateView(3);
        var model = new Model { Rows = view };
        using var grid = CreateAttachedGrid(model);
        view.SetSelectedKeys([1]);
        view.RestoreSortOrders([new GridSortOrder("id", true)]);

        // Act
        model.Keys = null;
        model.Orders = null;

        // Assert
        Assert.Null(model.Keys);
        Assert.Null(model.Orders);
        Assert.Equal([1], view.SelectedKeys);
        Assert.Single(view.SortOrders);
    }

    [Fact]
    public void NothingIsWrittenBackAfterDispose()
    {
        // Arrange
        using var view = CreateView(3);
        var model = new Model { Rows = view };
        var grid = CreateAttachedGrid(model);
        var changes = 0;
        grid.SelectionChanged += (_, _) => changes++;
        grid.Dispose();
        view.SetSelectedKeys([1]);

        // Act
        grid.Handler = null;

        // Assert
        Assert.Null(model.Keys);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void KeysThatWaitForRowsSurviveTheAttach()
    {
        // Arrange
        var model = new Model { Keys = [1], Orders = [new GridSortOrder("id", true)] };
        using var grid = CreateAttachedGrid(model);

        // Act
        grid.Handler = null;
        grid.Attach(300, 400);

        // Assert
        Assert.Equal([1], model.Keys);
        Assert.Single(model.Orders);

        // Act
        using var view = CreateView(3);
        model.Rows = view;

        // Assert
        Assert.Equal([1], view.SelectedKeys);
        Assert.Equal([2, 1, 0], view.Select(static x => x.Id));
    }

    [Fact]
    public void AnAttachKeepsTheScrollPositionOfAListInsideTheRows()
    {
        // Arrange
        var rows = Enumerable.Range(0, 100).Select(static x => new Row(x)).ToList();
        using var grid = CreateAttachedGrid(new Model { Rows = rows });
        grid.ScrollTo(0, 1000);

        // Act
        grid.Handler = null;
        grid.Attach(300, 400);

        // Assert
        Assert.Equal(1000, grid.ScrollY);

        // Act
        grid.Handler = null;
        rows.RemoveRange(20, 80);
        grid.Attach(300, 400);
        var body = grid.BodyBounds;

        // Assert
        Assert.True(body.Height > 0);
        Assert.InRange(grid.ScrollY, 1, 999);
    }

    private static TestGridView CreateAttachedGrid(Model model)
    {
        var grid = new TestGridView();
        Bind(grid, false);
        grid.BindingContext = model;
        grid.Attach(300, 400);
        return grid;
    }

    private static void Bind(TestGridView grid, bool keysFirst)
    {
        if (keysFirst)
        {
            grid.SetBinding(ClamGridView.SelectedKeysProperty, new Binding(nameof(Model.Keys)));
        }

        grid.SetBinding(ClamGridView.ItemsSourceProperty, new Binding(nameof(Model.Rows)));
        grid.SetBinding(ClamGridView.SortOrdersProperty, new Binding(nameof(Model.Orders)));
        if (!keysFirst)
        {
            grid.SetBinding(ClamGridView.SelectedKeysProperty, new Binding(nameof(Model.Keys)));
        }
    }

    private static GridDataView<Row> CreateView(int count)
    {
        var view = new GridDataView<Row>(new ObservableCollection<Row>(Enumerable.Range(0, count).Select(static x => new Row(x))), static x => x.Id);
        view.RegisterSort("id", static x => x.Id);
        return view;
    }

    private sealed record Row(int Id);

    private sealed class Model : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public IEnumerable? Rows
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rows)));
            }
        }

        public IReadOnlyList<object>? Keys
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Keys)));
            }
        }

        public IReadOnlyList<GridSortOrder>? Orders
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Orders)));
            }
        }
    }
}
