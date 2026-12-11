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
