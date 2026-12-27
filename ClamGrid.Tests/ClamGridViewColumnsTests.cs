namespace ClamGrid.Tests;

using System.Collections.ObjectModel;

public sealed class ClamGridViewColumnsTests
{
    [Fact]
    public void ReplacingTheValueAccessorsChangesTheResolvedColumns()
    {
        // Arrange
        var row = new Row("a");
        using var grid = new ClamGridView();
        grid.ColumnDefinitions.Add(new GridColumn { Key = "name" });
        grid.ColumnDefinitions.Add(new GridColumn("own", "Own", new GridValueAccessor<Row, string>(static x => x.Name)));

        // Act & Assert
        grid.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name + "1" } };
        Assert.Equal(["a1", "a"], Values(grid, row));

        grid.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name + "2" } };
        Assert.Equal(["a2", "a"], Values(grid, row));

        grid.ValueAccessors = null;
        Assert.Equal([null, "a"], Values(grid, row));
    }

    [Fact]
    public void ADefinitionIsUsedInTwoGrids()
    {
        // Arrange
        var row = new Row("a");
        var column = new GridColumn { Key = "name" };
        using var first = new ClamGridView();
        using var second = new ClamGridView();
        first.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name + "1" } };
        second.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name + "2" } };

        // Act
        first.ColumnDefinitions.Add(column);
        second.ColumnDefinitions.Add(column);
        second.ColumnStates = [new GridColumnState("name", true) { Width = 200 }];

        // Assert
        Assert.Equal(["a1"], Values(first, row));
        Assert.Equal(["a2"], Values(second, row));
        Assert.Equal(GridColumnWidth.Absolute(200), second.ArrangedColumns[0].Width);
        Assert.Null(column.ValueAccessor.GetValue(row));
    }

    [Fact]
    public void AnUnknownKeyIsRefusedAndTheValueAccessorsCanBeSetAgain()
    {
        // Arrange
        var row = new Row("a");
        var grid = new ClamGridView();
        grid.ColumnDefinitions.Add(new GridColumn { Key = "name" });

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => grid.ValueAccessors = new GridValueAccessorCollection<Row>());
        Assert.Null(grid.ValueAccessors);

        grid.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name } };
        Assert.Equal(["a"], Values(grid, row));
        Assert.Throws<InvalidOperationException>(() => grid.ColumnDefinitions.Add(new GridColumn { Key = "other" }));

        grid.Dispose();
        grid.ValueAccessors = new GridValueAccessorCollection<Row>();
    }

    [Fact]
    public void ARefusedItemsSourceKeepsTheRowsAndCanBeSetAgain()
    {
        // Arrange
        var row = new Row("a");
        using var grid = new TestGridView();
        grid.Attach(300, 200);
        grid.ItemsSource = new[] { row };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => grid.ItemsSource = new[] { row, row });
        Assert.Throws<ArgumentException>(() => grid.ItemsSource = new[] { row, null });
        Assert.Throws<ArgumentException>(() => grid.ItemsSource = Enumerable.Repeat(1, 2));
        Assert.Equal(1, grid.RowCount);

        var rows = new ObservableCollection<Row> { row, new("b") };
        grid.ItemsSource = rows;
        Assert.Equal(2, grid.RowCount);

        rows.Add(new Row("c"));
        Assert.Equal(3, grid.RowCount);
    }

    [Fact]
    public void TheRowsAreWatchedOnlyWhileTheGridIsAttached()
    {
        // Arrange
        var rows = new ObservableCollection<Row> { new("a") };
        using var grid = new TestGridView();
        grid.ItemsSource = rows;

        // Act & Assert
        rows.Add(new Row("b"));
        Assert.Equal(1, grid.RowCount);

        grid.Attach(300, 200);
        Assert.Equal(2, grid.RowCount);
    }

    [Fact]
    public void SettingTheSameItemsSourceReadsItOnce()
    {
        // Arrange
        var reads = 0;
        var rows = Enumerable.Range(0, 2).Select(x =>
        {
            reads++;
            return new Row($"{x}");
        });
        using var grid = new ClamGridView();

        // Act
        grid.ItemsSource = rows;
        grid.ItemsSource = grid.ItemsSource;

        // Assert
        Assert.Equal(2, reads);
    }

    [Fact]
    public void AnUndefinedSelectionModeIsRefusedAndCanBeSetAgain()
    {
        // Arrange
        using var grid = new ClamGridView();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.SelectionMode = (GridSelectionMode)9);
        Assert.Equal(GridSelectionMode.MultipleToggle, grid.SelectionMode);

        grid.SelectionMode = GridSelectionMode.SingleToggle;
        Assert.Equal(GridSelectionMode.SingleToggle, grid.DataView?.SelectionMode);
    }

    [Fact]
    public void ANullItemIsRefusedAndTheListsCanBeSetAgain()
    {
        // Arrange
        Row[] rows = [new("b"), new("a")];
        using var view = new GridDataView<Row>(rows);
        view.RegisterSort("name", static x => x.Name);
        using var grid = new ClamGridView();
        grid.ColumnDefinitions.Add(new GridColumn { Key = "name" });
        grid.ColumnDefinitions.Add(new GridColumn { Key = "other" });
        grid.ItemsSource = view;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => grid.SelectedKeys = [rows[0], null!]);
        Assert.Throws<ArgumentNullException>(() => grid.SortOrders = [null!]);
        Assert.Throws<ArgumentNullException>(() => grid.ColumnStates = [null!]);

        grid.SelectedKeys = [rows[0]];
        grid.SortOrders = [new GridSortOrder("name")];
        grid.ColumnStates = [new GridColumnState("other", true)];
        Assert.Equal([rows[0]], view.SelectedItems);
        Assert.Equal([rows[1], rows[0]], view.Items);
        Assert.Equal(["other"], grid.ArrangedColumns.Select(static x => x.Key));
    }

    private static object?[] Values(ClamGridView grid, Row row) => grid.ArrangedColumns.Select(x => x.ValueAccessor.GetValue(row)).ToArray();

    private sealed record Row(string Name);
}
