namespace ClamGrid.Tests;

public sealed class ClamGridViewInputTests
{
    private static readonly string[] Keys = ["A", "B", "C", "D"];

    [Fact]
    public void PanContinuesWhileRowValuesChange()
    {
        // Arrange
        var rows = Rows(100);
        using var view = new GridDataView<Row>(rows);
        using var grid = CreateGrid(view, 300, 400);
        grid.Press(150, 380);
        grid.Move(150, 330);

        // Act
        rows[0].Value = 1000;
        grid.Move(150, 280);

        // Assert
        Assert.Equal(GridGestureState.Panning, grid.InputState);
        Assert.Equal(100, grid.ScrollY);

        // Act
        grid.RefreshRows(0, 1);
        grid.Move(150, 230);

        // Assert
        Assert.Equal(GridGestureState.Panning, grid.InputState);
        Assert.Equal(150, grid.ScrollY);
    }

    [Fact]
    public void InertiaContinuesWhileRowValuesChange()
    {
        // Arrange
        var rows = Rows(100);
        using var view = new GridDataView<Row>(rows);
        using var grid = CreateGrid(view, 300, 400);
        grid.Press(150, 380);
        grid.Move(150, 300);
        grid.Move(150, 200);
        grid.Release(150, 200);

        // Assert
        Assert.True(grid.IsInertiaRunning);

        // Act
        rows[0].Value = 1000;
        grid.RefreshRows(0, 1);

        // Assert
        Assert.True(grid.IsInertiaRunning);
    }

    [Fact]
    public void PressThatSeesARowChangeDoesNotTapButCanStillPan()
    {
        // Arrange
        var rows = Rows(100);
        using var view = new GridDataView<Row>(rows);
        using var grid = CreateGrid(view, 300, 400);
        var tapped = 0;
        grid.CellTapped += (_, _) => tapped++;

        // Act
        grid.Press(150, 100);
        rows[0].Value = 1000;
        grid.Release(150, 100);

        // Assert
        Assert.Equal(0, tapped);
        Assert.Equal(0, grid.SelectedCount);

        // Act
        grid.Press(150, 300);
        rows[0].Value = 2000;
        grid.Move(150, 250);

        // Assert
        Assert.Equal(GridGestureState.Panning, grid.InputState);
        Assert.Equal(50, grid.ScrollY);
    }

    [Fact]
    public void ResizeIsCanceledWhenTheColumnStatesChange()
    {
        // Arrange
        using var grid = CreateGrid(Rows(10), 400, 300);
        grid.Press(200, 20);
        grid.Move(230, 20);

        // Assert
        Assert.Equal(GridGestureState.Resizing, grid.InputState);

        // Act
        grid.ColumnStates = [new GridColumnState("C", true), new GridColumnState("A", true), new GridColumnState("B", false)];
        grid.Move(250, 20);
        grid.Release(250, 20);

        // Assert
        Assert.All(grid.ColumnStates, static state => Assert.Null(state.Width));
    }

    [Fact]
    public void ResizeIsCanceledWhenTheColumnDefinitionsChange()
    {
        // Arrange
        using var grid = CreateGrid(Rows(10), 400, 300);
        grid.Press(300, 20);
        grid.Move(330, 20);

        // Act
        grid.ColumnDefinitions.RemoveAt(0);
        grid.Move(350, 20);
        grid.Release(350, 20);

        // Assert
        Assert.Equal(GridGestureState.Idle, grid.InputState);
        Assert.All(grid.ColumnStates, static state => Assert.Null(state.Width));
    }

    [Fact]
    public void ClosingDuringAResizeCancelsIt()
    {
        // Arrange
        using var view = new GridDataView<Row>(Rows(100));
        using var grid = CreateGrid(view, 300, 400);
        var boundary = grid.GetCellBounds(0, 0)!.Value.Right;
        grid.Press(boundary, 10);
        grid.Move(boundary + 30, 10);

        // Assert
        Assert.Equal(GridGestureState.Resizing, grid.InputState);

        // Act
        ((TestViewHandler)grid.Handler!).PlatformView = null;
        grid.Handler = null;

        // Assert
        Assert.Equal(GridGestureState.Idle, grid.InputState);
    }

    [Fact]
    public void ClosingDuringARowDragCancelsIt()
    {
        // Arrange
        var rows = new ObservableCollection<Row>(Rows(100));
        using var view = new GridDataView<Row>(rows);
        using var grid = CreateGrid(view, 300, 400);
        grid.RowMover = new GridRowMover<Row>(rows, view);
        grid.RowHeaderWidth = 48;
        grid.AllowRowDragging = true;
        var cell = grid.GetCellBounds(1, 0)!.Value;
        grid.Press(cell.Left - 10, cell.Center.Y);
        grid.Move(cell.Left - 10, cell.Center.Y + 60);

        // Assert
        Assert.Equal(GridGestureState.RowDragging, grid.InputState);
        Assert.False(grid.IsPullFromTop(0, 10));

        // Act
        ((TestViewHandler)grid.Handler!).PlatformView = null;
        grid.Handler = null;

        // Assert
        Assert.Equal(GridGestureState.Idle, grid.InputState);
        Assert.Equal(1, rows[1].Value);
    }

    [Fact]
    public void OnlyAPullFromTheTopGoesToTheParent()
    {
        // Arrange
        using var view = new GridDataView<Row>(Rows(100));
        using var grid = CreateGrid(view, 300, 400);

        // Act & Assert
        Assert.False(grid.IsPullFromTop(0, 10));
        grid.Press(150, 200);
        Assert.True(grid.IsPullFromTop(0, 10));
        Assert.True(grid.IsPullFromTop(6, 10));
        Assert.False(grid.IsPullFromTop(8, 10));
        Assert.False(grid.IsPullFromTop(0, -10));
        grid.Move(150, 210);
        Assert.True(grid.IsPullFromTop(0, 10));
        grid.Move(150, 150);
        Assert.False(grid.IsPullFromTop(0, 10));
    }

    [Fact]
    public void APullDuringAResizeStaysInTheGrid()
    {
        // Arrange
        using var view = new GridDataView<Row>(Rows(100));
        using var grid = CreateGrid(view, 300, 400);

        // Act
        grid.Press(grid.GetCellBounds(0, 0)!.Value.Right, 10);

        // Assert
        Assert.False(grid.IsPullFromTop(0, 10));
    }

    [Fact]
    public void FrozenColumnsThatDoNotFitLetTheOthersScroll()
    {
        // Arrange
        using var grid = CreateGrid(Rows(10), 360, 200, 4, 200);
        grid.FrozenColumnCount = 2;
        var frozen = -1;
        grid.FrameRendered += (_, e) => frozen = e.FrozenColumns;

        // Act
        grid.ScrollTo(440, 0);
        grid.Paint();

        // Assert
        Assert.Equal(2, grid.FrozenColumnCount);
        Assert.Equal(1, frozen);
        Assert.Equal("A", grid.HitTest(100, 60).ColumnKey);
        Assert.Equal("D", grid.HitTest(300, 60).ColumnKey);

        // Act
        grid.Resize(500, 200);
        grid.Paint();

        // Assert
        Assert.Equal(2, frozen);
        Assert.Equal("B", grid.HitTest(300, 60).ColumnKey);
    }

    [Fact]
    public void PressThatStopsTheInertiaDoesNotTapButCanStillPan()
    {
        // Arrange
        using var grid = CreateGrid(Rows(200), 300, 400);
        var tapped = 0;
        grid.CellTapped += (_, _) => tapped++;
        Fling(grid);

        // Assert
        Assert.True(grid.IsInertiaRunning);

        // Act
        grid.Press(150, 200);
        grid.Release(150, 200);

        // Assert
        Assert.False(grid.IsInertiaRunning);
        Assert.Equal(0, tapped);
        Assert.Equal(0, grid.SelectedCount);

        // Act
        grid.Press(150, 200);
        grid.Release(150, 200);

        // Assert
        Assert.Equal(1, tapped);
        Assert.Equal(1, grid.SelectedCount);

        // Arrange
        Fling(grid);
        var offset = grid.ScrollY;

        // Act
        grid.Press(150, 300);
        grid.Move(150, 250);

        // Assert
        Assert.Equal(GridGestureState.Panning, grid.InputState);
        Assert.Equal(offset + 50, grid.ScrollY);
    }

    [Fact]
    public void PressThatStopsTheInertiaDoesNotLongPress()
    {
        // Arrange
        using var grid = CreateGrid(Rows(200), 300, 400);
        var pressed = 0;
        grid.CellLongPressed += (_, _) => pressed++;
        Fling(grid);

        // Act
        grid.Press(150, 200);
        Thread.Sleep((int)GridGestureController.LongPressMilliseconds + 50);
        grid.Release(150, 200);

        // Assert
        Assert.Equal(0, pressed);
        Assert.Equal(0, grid.SelectedCount);
    }

    [Fact]
    public void PressThatStopsTheInertiaOnAHeaderNeitherSortsNorResizes()
    {
        // Arrange
        using var view = new GridDataView<Row>(Rows(200));
        view.RegisterSort("A", static x => x.Value);
        using var grid = CreateGrid(view, 300, 400, 4, 200);
        Fling(grid);

        // Act
        grid.Press(100, 20);
        grid.Release(100, 20);

        // Assert
        Assert.Empty(view.SortOrders);

        // Arrange
        Fling(grid);

        // Act
        grid.Press(200, 20);
        grid.Move(150, 20);

        // Assert
        Assert.Equal(GridGestureState.Panning, grid.InputState);
        Assert.Equal(50, grid.ScrollX);

        // Act
        grid.Release(150, 20);

        // Assert
        Assert.All(grid.ColumnStates, static state => Assert.Null(state.Width));
    }

    [Fact]
    public void PressThatStopsTheInertiaOnARowHeaderDoesNotDragTheRow()
    {
        // Arrange
        ObservableCollection<Row> rows = [with(Rows(200))];
        using var view = new GridDataView<Row>(rows);
        using var grid = CreateGrid(view, 300, 400);
        grid.RowHeaderWidth = 40;
        grid.AllowRowDragging = true;
        grid.RowMover = new GridRowMover<Row>(rows, view);
        Fling(grid);
        var offset = grid.ScrollY;

        // Act
        grid.Press(20, 300);
        grid.Move(20, 250);

        // Assert
        Assert.Equal(GridGestureState.Panning, grid.InputState);
        Assert.Equal(offset + 50, grid.ScrollY);
    }

    private static void Fling(TestGridView grid)
    {
        grid.Press(150, 380);
        grid.Move(150, 300);
        grid.Move(150, 200);
        grid.Release(150, 200);
    }

    private static TestGridView CreateGrid(IEnumerable rows, double width, double height, int columns = 3, double columnWidth = 100)
    {
        var grid = new TestGridView { RowHeight = 40, HeaderHeight = 40, RowHeaderWidth = 0 };
        foreach (var key in Keys.Take(columns))
        {
            grid.ColumnDefinitions.Add(new GridColumn(key, key, new GridValueAccessor<Row, int>(static x => x.Value)) { Width = GridColumnWidth.Absolute(columnWidth) });
        }

        grid.ItemsSource = rows;
        grid.Attach(width, height);
        grid.Paint();
        return grid;
    }

    private static Row[] Rows(int count) => [.. Enumerable.Range(0, count).Select(static x => new Row(x))];

    private sealed class Row(int value) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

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
