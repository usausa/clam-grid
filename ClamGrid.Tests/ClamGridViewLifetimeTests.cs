namespace ClamGrid.Tests;

public sealed class ClamGridViewLifetimeTests
{
    [Fact]
    public void BindingsClearedAfterDisposeAreIgnored()
    {
        // Arrange
        var grid = new TestGridView();
        grid.Attach(300, 200);
        grid.SetBinding(ClamGridView.ItemsSourceProperty, new Binding(nameof(Model.Rows)));
        grid.SetBinding(ClamGridView.SelectionModeProperty, new Binding(nameof(Model.Mode)));
        grid.SetBinding(ClamGridView.FrozenColumnCountProperty, new Binding(nameof(Model.FrozenColumnCount)));
        grid.SetBinding(ClamGridView.EmptyTextProperty, new Binding(nameof(Model.EmptyText)));
        grid.SetBinding(ClamGridView.FontSizeProperty, new Binding(nameof(Model.FontSize)));
        grid.SetBinding(ClamGridView.TextColorProperty, new Binding(nameof(Model.TextColor)));
        grid.SetBinding(ClamGridView.AllowRowDraggingProperty, new Binding(nameof(Model.AllowRowDragging)));
        grid.BindingContext = new Model();
        grid.Dispose();

        // Act
        var exception = Record.Exception(() => grid.BindingContext = null);

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void PropertyChangesAfterDisposeAreIgnoredAndMethodsThrow()
    {
        // Arrange
        var rows = new[] { new Row(1), new Row(2) };
        using var view = new GridDataView<Row>(rows);
        view.RegisterSort("value", static x => x.Value);
        var grid = new TestGridView { ItemsSource = view };
        grid.Attach(300, 200);
        grid.Dispose();

        // Act
        grid.SelectedKeys = [rows[0]];
        grid.SortOrders = [new GridSortOrder("value", true)];
        var exception = Record.Exception(() =>
        {
            grid.SelectionMode = GridSelectionMode.None;
            grid.ItemsSource = Array.Empty<Row>();
            grid.FrozenColumnCount = 1;
            grid.AutoMeasureRowLimit = 4;
            grid.EmptyText = "None";
            grid.AllowColumnResizing = false;
            grid.FontSize = 20;
            grid.TextColor = Colors.Red;
        });

        // Assert
        Assert.Null(exception);
        Assert.Equal(0, view.SelectedCount);
        Assert.Empty(view.SortOrders);
        Assert.Equal(GridSelectionMode.MultipleToggle, view.SelectionMode);
        Assert.Throws<ObjectDisposedException>(grid.Refresh);
        Assert.Throws<ObjectDisposedException>(() => grid.ScrollTo(0, 40));
    }

    [Fact]
    public void GridClosesAfterItsViewWasDisposed()
    {
        // Arrange
        var view = new GridDataView<Row>(new[] { new Row(1) });
        var grid = new TestGridView { ItemsSource = view };
        grid.Attach(300, 200);
        view.Dispose();

        // Act
        grid.Handler = null;
        grid.Dispose();

        // Assert
        Assert.Throws<ObjectDisposedException>(() => grid.ScrollTo(0, 40));
    }

    private sealed class Model
    {
        public Row[] Rows { get; } = [new(1)];

        public GridSelectionMode Mode { get; } = GridSelectionMode.SingleToggle;

        public int FrozenColumnCount { get; } = 1;

        public string EmptyText { get; } = "None";

        public double FontSize { get; } = 20;

        public Color TextColor { get; } = Colors.Red;

        public bool AllowRowDragging { get; } = true;
    }

    private sealed record Row(int Value);
}
