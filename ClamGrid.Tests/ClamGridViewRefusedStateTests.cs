namespace ClamGrid.Tests;

public sealed class ClamGridViewRefusedStateTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void KeysRefusedByTheViewLeaveThePropertyUsable(bool disposed)
    {
        // Arrange
        var rows = CreateRows();
        var refusing = CreateRefusingView(rows, disposed);
        using var next = CreateView(rows);
        using var grid = new TestGridView();
        grid.ItemsSource = refusing;

        // Act & Assert
        Assert.Throws(disposed ? typeof(ObjectDisposedException) : typeof(InvalidOperationException), () => grid.SelectedKeys = [rows[0]]);
        Assert.Null(grid.GetValue(ClamGridView.SelectedKeysProperty));

        // Act
        grid.ItemsSource = next;

        // Assert
        Assert.Empty(next.SelectedKeys);

        // Act
        grid.SelectedKeys = [rows[1]];

        // Assert
        Assert.Equal([rows[1]], grid.SelectedKeys);
        Assert.Equal([rows[1]], next.SelectedKeys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OrdersRefusedByTheViewLeaveThePropertyUsable(bool disposed)
    {
        // Arrange
        var rows = CreateRows();
        var refusing = CreateRefusingView(rows, disposed);
        using var next = CreateView(rows);
        using var grid = new TestGridView();
        grid.ItemsSource = refusing;

        // Act & Assert
        Assert.Throws(disposed ? typeof(ObjectDisposedException) : typeof(InvalidOperationException), () => grid.SortOrders = [new GridSortOrder("name", true)]);
        Assert.Null(grid.GetValue(ClamGridView.SortOrdersProperty));

        // Act
        grid.ItemsSource = next;

        // Assert
        Assert.Empty(next.SortOrders);

        // Act
        grid.SortOrders = [new GridSortOrder("name", true)];

        // Assert
        Assert.Equal([new GridSortOrder("name", true)], grid.SortOrders);
        Assert.Equal([new GridSortOrder("name", true)], next.SortOrders);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void AViewThatRefusesTheWaitingStateLeavesTheSourceUsable(bool keys, bool disposed)
    {
        // Arrange
        var rows = CreateRows();
        using var next = CreateView(rows);
        using var grid = new TestGridView();
        SetState(grid, rows, keys);
        var empty = grid.DataView;

        // Act & Assert
        Assert.Throws(disposed ? typeof(ObjectDisposedException) : typeof(InvalidOperationException), () => grid.ItemsSource = CreateRefusingView(rows, disposed));
        Assert.Null(grid.ItemsSource);
        Assert.Same(empty, grid.DataView);

        // Act
        grid.ItemsSource = next;

        // Assert
        Assert.Same(next, grid.DataView);
        AssertState(next, rows, keys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AViewThatRefusesTheStateOfThePreviousViewLeavesThePreviousViewInUse(bool keys)
    {
        // Arrange
        var rows = CreateRows();
        using var view = CreateView(rows);
        using var grid = new TestGridView();
        grid.ItemsSource = view;
        SetState(grid, rows, keys);

        // Act
        Assert.Throws<ObjectDisposedException>(() => grid.ItemsSource = CreateRefusingView(rows, true));

        // Assert
        Assert.Same(view, grid.ItemsSource);
        Assert.Same(view, grid.DataView);
        AssertState(view, rows, keys);

        // Act
        grid.ItemsSource = rows;

        // Assert
        Assert.Same(rows, grid.ItemsSource);
        Assert.Equal(2, grid.RowCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADisposedViewThatAlreadyHasTheStateIsAccepted(bool keys)
    {
        // Arrange
        var rows = CreateRows();
        var view = CreateView(rows);
        view.SetSelectedKeys([rows[0]]);
        view.RestoreSortOrders([new GridSortOrder("name", true)]);
        view.Dispose();
        using var grid = new TestGridView();
        SetState(grid, rows, keys);

        // Act
        grid.ItemsSource = view;

        // Assert
        Assert.Same(view, grid.DataView);
        Assert.Equal([rows[0]], grid.SelectedKeys);
        Assert.Equal([new GridSortOrder("name", true)], grid.SortOrders);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADisposedViewWithAStateOfItsOwnReplacesTheAppliedState(bool keys)
    {
        // Arrange
        var rows = CreateRows();
        using var first = CreateView(rows);
        var second = CreateView(rows);
        second.SetSelectedKeys([rows[1]]);
        second.RestoreSortOrders([new GridSortOrder("name")]);
        second.Dispose();
        using var grid = new TestGridView();
        grid.ItemsSource = first;
        SetState(grid, rows, keys);

        // Act
        grid.ItemsSource = second;

        // Assert
        Assert.Equal([rows[1]], grid.SelectedKeys);
        Assert.Equal([new GridSortOrder("name")], grid.SortOrders);
    }

    [Fact]
    public void TheStateOfADisposedViewAndNullAreAccepted()
    {
        // Arrange
        var rows = CreateRows();
        var view = CreateView(rows);
        view.SetSelectedKeys([rows[0]]);
        view.RestoreSortOrders([new GridSortOrder("name", true)]);
        using var grid = new TestGridView();
        grid.ItemsSource = view;
        view.Dispose();

        // Act
        grid.SelectedKeys = [rows[0]];
        grid.SortOrders = [new GridSortOrder("name", true)];

        // Assert
        Assert.Equal([rows[0]], grid.SelectedKeys);
        Assert.Equal([new GridSortOrder("name", true)], grid.SortOrders);

        // Act
        grid.SelectedKeys = null;
        grid.SortOrders = null;

        // Assert
        Assert.Null(grid.GetValue(ClamGridView.SelectedKeysProperty));
        Assert.Null(grid.GetValue(ClamGridView.SortOrdersProperty));
    }

    [Fact]
    public void OrdersOfAPlainListAreAcceptedWithoutAView()
    {
        // Arrange
        using var grid = new TestGridView();
        grid.ItemsSource = CreateRows();

        // Act
        grid.SortOrders = [new GridSortOrder("name", true)];

        // Assert
        Assert.Equal([new GridSortOrder("name", true)], grid.SortOrders);
    }

    [Fact]
    public void AStateSetInsideANotificationIsReplacedByTheViewAndCanBeSetAgain()
    {
        // Arrange
        var rows = CreateRows();
        using var view = CreateView(rows);
        using var grid = new TestGridView();
        grid.ItemsSource = view;
        var results = grid.RunInsideNotification(view, x =>
        {
            x.SelectedKeys = [rows[1]];
            x.SortOrders = [new GridSortOrder("name", true)];
        });

        // Act
        view.SetSelected(0, true);

        // Assert
        Assert.Null(Assert.Single(results));
        Assert.Equal([rows[0]], grid.SelectedKeys);
        Assert.Empty(grid.SortOrders);

        // Act
        grid.SelectedKeys = [rows[1]];
        grid.SortOrders = [new GridSortOrder("name", true)];

        // Assert
        Assert.Equal([rows[1]], view.SelectedKeys);
        Assert.Equal([new GridSortOrder("name", true)], view.SortOrders);
    }

    private static void SetState(TestGridView grid, Row[] rows, bool keys)
    {
        if (keys)
        {
            grid.SelectedKeys = [rows[0]];
        }
        else
        {
            grid.SortOrders = [new GridSortOrder("name", true)];
        }
    }

    private static void AssertState(GridDataView<Row> view, Row[] rows, bool keys)
    {
        if (keys)
        {
            Assert.Equal([rows[0]], view.SelectedKeys);
        }
        else
        {
            Assert.Equal([new GridSortOrder("name", true)], view.SortOrders);
        }
    }

    private static Row[] CreateRows() => [new("a"), new("b")];

    private static GridDataView<Row> CreateView(IEnumerable<Row> rows)
    {
        var view = new GridDataView<Row>(rows);
        view.RegisterSort("name", static x => x.Name);
        return view;
    }

    private static GridDataView<Row> CreateRefusingView(IEnumerable<Row> rows, bool disposed)
    {
        if (disposed)
        {
            var view = CreateView(rows);
            view.Dispose();
            return view;
        }

        GridDataView<Row>? other = null;
        var thread = new Thread(() => other = CreateView(rows));
        thread.Start();
        thread.Join();
        return other!;
    }

    private sealed record Row(string Name);
}
