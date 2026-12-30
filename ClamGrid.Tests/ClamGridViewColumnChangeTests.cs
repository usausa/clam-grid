namespace ClamGrid.Tests;

using System.Reflection;
using System.Runtime.CompilerServices;

public sealed class ClamGridViewColumnChangeTests
{
    [Fact]
    public void ADefinitionChangeIsShown()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[0];
        Assert.Equal(100, grid.GetColumnHeaderBounds(0)!.Value.Width);
        var invalidations = Invalidations(grid);

        // Act
        column.Width = GridColumnWidth.Absolute(150);

        // Assert
        Assert.True(Invalidations(grid) > invalidations);
        Assert.Equal(150, grid.GetColumnHeaderBounds(0)!.Value.Width);
    }

    [Fact]
    public void EveryDefinitionPropertyReachesTheArrangedColumn()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"));
        var column = grid.ColumnDefinitions[0];
        var accessor = new GridValueAccessor<Row, string>(static _ => "next");
        var converter = new MarkConverter();

        // Act & Assert
        Check(static x => x.Key = "next", static x => x.Key == "next");
        Check(static x => x.Header = "Next", static x => x.Header == "Next");
        Check(x => x.ValueAccessor = accessor, x => x.ValueAccessor == accessor);
        Check(static x => x.Width = GridColumnWidth.Star(), static x => x.Width == GridColumnWidth.Star());
        Check(static x => x.MinWidth = 60, static x => x.MinWidth.Equals(60d));
        Check(static x => x.LineCount = 2, static x => x.LineCount == 2);
        Check(static x => x.Format = "N0", static x => x.TextFormat.Format(1234, CultureInfo.InvariantCulture) == "1,234");
        Check(x => x.Converter = converter, x => x.Converter == converter);
        Check(static x => x.IsBoolean = true, static x => x.IsBoolean);
        Check(static x => x.CellPainter = static (_, _) => { }, static x => x.CellPainter is not null);
        Check(static x => x.SortKey = "sort", static x => x.SortKey == "sort");
        Check(static x => x.AllowSorting = false, static x => !x.AllowSorting);

        void Check(Action<GridColumn> change, Func<GridArrangedColumn, bool> changed)
        {
            Assert.False(changed(grid.ArrangedColumns[0]));
            change(column);
            Assert.True(changed(grid.ArrangedColumns[0]));
        }
    }

    [Fact]
    public void AnAppearanceChangeNeitherArrangesNorMeasuresTheColumns()
    {
        // Arrange
        var reads = new List<Row>();
        var column = new GridColumn("a", "A", new GridValueAccessor<Row, string>(x =>
        {
            reads.Add(x);
            return x.Name;
        }));
        using var grid = CreateGrid(column, Column("b"));
        grid.Paint();
        reads.Clear();
        grid.Paint();
        var frame = reads.Count;
        var arranged = grid.ArrangedColumns;

        // Act & Assert
        Check(static x => x.Alignment = TextAlignment.End, static x => x.Alignment == TextAlignment.End);
        Check(static x => x.VerticalAlignment = TextAlignment.End, static x => x.VerticalAlignment == TextAlignment.End);
        Check(static x => x.HeaderBackground = Colors.Red, static x => Equals(x.HeaderBackground, Colors.Red));
        Check(static x => x.HeaderTextColor = Colors.Red, static x => Equals(x.HeaderTextColor, Colors.Red));
        Check(static x => x.TextColor = Colors.Red, static x => Equals(x.TextColor, Colors.Red));
        Check(static x => x.Background = Colors.Red, static x => Equals(x.Background, Colors.Red));
        Check(static x => x.IsReadOnly = false, static x => x.IsReadOnly == false);
        Check(static x => x.AllowResizing = false, static x => !x.AllowResizing);

        void Check(Action<GridColumn> change, Func<GridArrangedColumn, bool> changed)
        {
            var invalidations = Invalidations(grid);
            Assert.False(changed(grid.ArrangedColumns[0]));
            change(column);
            reads.Clear();
            grid.Paint();
            Assert.True(Invalidations(grid) > invalidations);
            Assert.True(changed(grid.ArrangedColumns[0]));
            Assert.Same(arranged, grid.ArrangedColumns);
            Assert.Equal(frame, reads.Count);
        }
    }

    [Fact]
    public void AnAppearanceChangeOfAHiddenColumnIsShownWhenTheColumnIs()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        grid.ColumnStates = [new GridColumnState("a", true)];
        grid.Paint();

        // Act
        grid.ColumnDefinitions[1].TextColor = Colors.Red;
        grid.ColumnStates = [new GridColumnState("b", true)];

        // Assert
        Assert.Equal(Colors.Red, Assert.Single(grid.ArrangedColumns).TextColor);
    }

    [Fact]
    public void SeveralChangesAreArrangedOnce()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        grid.ColumnStates = [new GridColumnState("a", true) { Width = 50 }, new GridColumnState("b", true)];
        grid.Paint();
        var published = new List<double?>();
        grid.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(ClamGridView.ColumnStates))
            {
                published.Add(((ClamGridView)sender!).ColumnStates[0].Width);
            }
        };

        // Act
        grid.ColumnDefinitions[0].MinWidth = 60;
        grid.ColumnDefinitions[0].MinWidth = 70;
        grid.ColumnDefinitions[0].Header = "Next";
        grid.ColumnDefinitions[0].MinWidth = 80;
        Assert.Empty(published);
        grid.Paint();
        grid.Paint();

        // Assert
        Assert.Equal([80d], published);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeMadeWhileTheStatesAreWrittenBackIsShownInTheNextFrame(bool remove)
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        grid.Paint();
        var once = true;
        grid.PropertyChanged += (sender, e) =>
        {
            if ((e.PropertyName == nameof(ClamGridView.ColumnStates)) && once)
            {
                once = false;
                var definitions = ((ClamGridView)sender!).ColumnDefinitions;
                definitions[0].Width = GridColumnWidth.Absolute(150);
                if (remove)
                {
                    definitions.RemoveAt(1);
                }
            }
        };

        // Act
        grid.ColumnDefinitions[1].Key = "c";
        grid.Paint();
        Assert.False(once);
        grid.Paint();

        // Assert
        Assert.Equal(150, grid.GetColumnHeaderBounds(0)!.Value.Width);
        Assert.Equal(remove ? 1 : 2, grid.ArrangedColumns.Count);
    }

    [Fact]
    public void TheLinesOfAHiddenColumnCountForTheHeights()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        grid.ColumnStates = [new GridColumnState("a", true)];
        var header = grid.GetColumnHeaderBounds(0)!.Value.Height;
        var row = grid.GetRowHeaderBounds(0)!.Value.Height;

        // Act
        grid.ColumnDefinitions[1].Header = "A\nB";
        grid.ColumnDefinitions[1].LineCount = 2;

        // Assert
        var stacked = grid.GetColumnHeaderBounds(0)!.Value.Height;
        Assert.True(stacked > header);
        Assert.True(grid.GetRowHeaderBounds(0)!.Value.Height > row);

        grid.CornerText = "A\nB\nC";
        Assert.True(grid.GetColumnHeaderBounds(0)!.Value.Height > stacked);

        grid.RowHeadersVisible = false;
        Assert.Equal(stacked, grid.GetColumnHeaderBounds(0)!.Value.Height);
    }

    [Fact]
    public void TheCallbacksReceiveTheDefinitionItself()
    {
        // Arrange
        var definition = new GridColumn { Key = "a" };
        var painted = new GridColumn { Key = "b" };
        var columns = new List<GridColumn>();
        painted.CellPainter = (_, context) => columns.Add(context.Column);
        using var grid = CreateGrid();
        grid.ValueAccessors = new GridValueAccessorCollection<Row> { { "a", static x => x.Name }, { "b", static x => x.Name } };
        grid.ColumnDefinitions.ReplaceAll([definition, painted]);
        grid.ColumnStates = [new GridColumnState("a", true) { Width = 80 }, new GridColumnState("b", true) { Width = 80 }];
        var values = new List<object?>();
        grid.CellColors = context =>
        {
            columns.Add(context.Column);
            values.Add(context.Value);
            return default;
        };
        grid.ColumnHeaderColors = context =>
        {
            columns.Add(context.Column);
            return default;
        };
        GridColumnConfigurationEventArgs? configuration = null;
        grid.ColumnConfigurationRequested += (_, e) => configuration = e;

        // Act
        grid.Paint();
        grid.ActivateCell(grid.HitTest(60, 5), new Point(60, 5), true);

        // Assert
        Assert.Equal(["n0", "n0", "n1", "n1"], values);
        Assert.Equal(8, columns.Count);
        Assert.All(columns, x => Assert.True(ReferenceEquals(x, definition) || ReferenceEquals(x, painted)));
        Assert.Equal([definition, painted], configuration!.Columns);
        Assert.Equal(GridColumnWidth.Auto, definition.Width);
        Assert.False(definition.IsResolved);
    }

    [Fact]
    public void AKeyThatIsEmptyOrUsedIsRefusedWhereItIsChanged()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[1];
        grid.Paint();
        var arranged = grid.ArrangedColumns;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => column.Key = null!);
        Assert.Throws<ArgumentException>(() => column.Key = " ");
        Assert.Throws<ArgumentException>(() => column.Key = "a");
        Assert.Equal("b", column.Key);
        Assert.Same(arranged, grid.ArrangedColumns);

        column.Key = "b";
        column.Key = "c";
        Assert.Equal(["a", "c"], grid.ColumnStates.Select(static x => x.Key));
    }

    [Fact]
    public void AKeyIsRefusedBeforeTheGridIsAttachedAndWithoutAGrid()
    {
        // Arrange
        using var grid = new ClamGridView();
        grid.ColumnDefinitions.Add(Column("a"));
        grid.ColumnDefinitions.Add(Column("b"));
        GridColumnCollection columns = [Column("a"), Column("b")];

        // Act & Assert
        Assert.Throws<ArgumentException>(() => grid.ColumnDefinitions[1].Key = "a");
        Assert.Throws<ArgumentException>(() => columns[1].Key = "a");
    }

    [Fact]
    public void AnUnknownKeyIsRefusedWhereItIsChanged()
    {
        // Arrange
        var row = new Row("a");
        using var grid = CreateGrid(new GridColumn { Key = "name" });
        var column = grid.ColumnDefinitions[0];
        grid.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name + "1" }, { "next", static x => x.Name + "2" } };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => column.Key = "other");
        Assert.Equal("name", column.Key);
        Assert.Equal("a1", grid.ArrangedColumns[0].ValueAccessor.GetValue(row));

        column.Key = "next";
        Assert.Equal("a2", grid.ArrangedColumns[0].ValueAccessor.GetValue(row));

        column.ValueAccessor = new GridValueAccessor<Row, string>(static x => x.Name);
        column.Key = "other";
        Assert.Equal("a", grid.ArrangedColumns[0].ValueAccessor.GetValue(row));
        Assert.Throws<InvalidOperationException>(() => column.ClearValue(GridColumn.ValueAccessorProperty));

        column.ValueAccessor = new GridValueAccessor<Row, string>(static x => x.Name + "3");
        Assert.Equal("a3", grid.ArrangedColumns[0].ValueAccessor.GetValue(row));
    }

    [Fact]
    public void AClearedKeyIsReportedAndCanBeSetAgain()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[1];
        grid.Paint();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => column.ClearValue(GridColumn.KeyProperty));
        grid.Paint();

        column.Key = "c";
        Assert.Equal(["a", "c"], grid.ColumnStates.Select(static x => x.Key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeCancelsTheInput(bool appearance)
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var taps = 0;
        grid.CellTapped += (_, _) => taps++;
        Tap();
        Assert.Equal(1, taps);

        // Act
        grid.Press(60, 60);
        Change(grid.ColumnDefinitions[0], appearance);
        grid.Release(60, 60);

        // Assert
        Assert.Equal(1, taps);
        Tap();
        Assert.Equal(2, taps);

        void Tap()
        {
            grid.Press(60, 60);
            grid.Release(60, 60);
        }
    }

    [Fact]
    public void ADefinitionChangeIsShownInEveryGrid()
    {
        // Arrange
        var column = Column("a");
        using var second = CreateGrid(column, Column("b"));

        // Act & Assert
        using (var first = CreateGrid(column))
        {
            Assert.Throws<ArgumentException>(() => column.Key = "b");
            Assert.Equal("a", first.ArrangedColumns[0].Key);

            column.Width = GridColumnWidth.Absolute(150);
            Assert.Equal(150, first.GetColumnHeaderBounds(0)!.Value.Width);
            Assert.Equal(150, second.GetColumnHeaderBounds(0)!.Value.Width);
        }

        column.Width = GridColumnWidth.Absolute(160);
        Assert.Equal(160, second.GetColumnHeaderBounds(0)!.Value.Width);
    }

    [Theory]
    [InlineData("replace all")]
    [InlineData("set")]
    [InlineData("remove")]
    [InlineData("clear")]
    public void ARemovedColumnIsNoLongerWatched(string operation)
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[1];
        switch (operation)
        {
            case "replace all":
                grid.ColumnDefinitions.ReplaceAll([grid.ColumnDefinitions[0], Column("c")]);
                break;
            case "set":
                grid.ColumnDefinitions[1] = Column("c");
                break;
            case "remove":
                grid.ColumnDefinitions.RemoveAt(1);
                break;
            default:
                grid.ColumnDefinitions.Clear();
                grid.ColumnDefinitions.Add(Column("a"));
                break;
        }

        // Act
        grid.Press(60, 60);
        column.Key = "a";
        column.Width = GridColumnWidth.Absolute(150);
        column.TextColor = Colors.Red;

        // Assert
        Assert.Equal(GridGestureState.Pressed, grid.InputState);
        grid.ColumnDefinitions[0].Width = GridColumnWidth.Absolute(150);
        Assert.NotEqual(GridGestureState.Pressed, grid.InputState);
    }

    [Fact]
    public void AColumnSetAgainAtItsPlaceIsStillWatchedOnce()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[1];

        // Act & Assert
        grid.ColumnDefinitions[1] = column;
        Assert.Throws<ArgumentException>(() => column.Key = "a");

        grid.ColumnDefinitions.RemoveAt(1);
        column.Key = "a";
    }

    [Fact]
    public void ChangesWhileDetachedAreShownAfterAttachingAgain()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[0];
        grid.Paint();

        // Act
        grid.Handler = null;
        _ = grid.ColumnStates;
        column.Width = GridColumnWidth.Absolute(150);
        column.TextColor = Colors.Red;
        column.Key = "c";
        grid.Attach(400, 200);

        // Assert
        Assert.Equal(150, grid.GetColumnHeaderBounds(0)!.Value.Width);
        Assert.Equal(Colors.Red, grid.ArrangedColumns[0].TextColor);
        Assert.Equal(["c", "b"], grid.ColumnStates.Select(static x => x.Key));

        column.Width = GridColumnWidth.Absolute(160);
        Assert.Equal(160, grid.GetColumnHeaderBounds(0)!.Value.Width);
    }

    [Fact]
    public void AKeyUsedTwiceWhileDetachedIsReportedWhenAttachingAgain()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[1];
        grid.Handler = null;
        column.Key = "a";

        // Act & Assert
        Assert.Throws<ArgumentException>(() => grid.Attach(400, 200));

        column.Key = "c";
        grid.Resize(400, 200);
        grid.Paint();
        Assert.Equal(["a", "c"], grid.ColumnStates.Select(static x => x.Key));
    }

    [Fact]
    public void AnUnknownKeySetWhileDetachedIsReportedWhenAttachingAgain()
    {
        // Arrange
        using var grid = CreateGrid(new GridColumn { Key = "name" });
        grid.ValueAccessors = new GridValueAccessorCollection<Row> { { "name", static x => x.Name } };
        grid.Handler = null;
        grid.ColumnDefinitions[0].Key = "other";

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => grid.Attach(400, 200));

        grid.ColumnDefinitions[0].Key = "name";
        grid.Resize(400, 200);
        grid.Paint();
    }

    [Theory]
    [InlineData("new")]
    [InlineData("attached")]
    [InlineData("detached")]
    [InlineData("disposed")]
    public void AColumnDoesNotKeepTheGridAlive(string state)
    {
        // Arrange
        var column = Column("a");
        var reference = Create(column, state);

        // Act
        for (var i = 0; (i < 10) && reference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // Assert
        Assert.False(reference.IsAlive);
        column.Width = GridColumnWidth.Absolute(150);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference Create(GridColumn column, string state)
        {
            var grid = CreateDetachedGrid(column);
            if (state != "new")
            {
                grid.Attach(400, 200);
                grid.Paint();
            }

            if (state == "detached")
            {
                grid.Handler = null;
            }
            else if (state == "disposed")
            {
                grid.Dispose();
            }

            return new WeakReference(grid);
        }
    }

    [Fact]
    public void AColumnForgetsTheGridsThatAreGone()
    {
        // Arrange
        var column = Column("a");
        for (var i = 0; i < 10; i++)
        {
            Create(column);
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Act
        using var grid = CreateGrid(column);

        // Assert
        var collections = (Array)typeof(GridColumn).GetField("collections", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(column)!;
        Assert.InRange(collections.Length, 1, 2);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Create(GridColumn column) => CreateGrid(column);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AGridThatIsClosedNoLongerChecksItsColumns(bool detach, bool dispose)
    {
        // Arrange
        var grid = CreateGrid(Column("a"), Column("b"));
        var column = grid.ColumnDefinitions[1];
        if (detach)
        {
            grid.Handler = null;
        }

        if (dispose)
        {
            grid.Dispose();
            grid.ColumnDefinitions.Add(Column("c"));
            grid.ColumnDefinitions[2].Key = "a";
        }

        // Act
        column.Key = "a";
        column.Width = GridColumnWidth.Absolute(150);

        // Assert
        Assert.Equal("a", column.Key);
        grid.Dispose();
    }

    [Fact]
    public void AChangeFromAnotherThreadIsRefusedAndThePropertyCanBeSetAgain()
    {
        // Arrange
        using var grid = CreateGrid(Column("a"));
        var column = grid.ColumnDefinitions[0];
        Action<GridColumn>[] changes =
        [
            static x => x.Key = "b",
            static x => x.Header = "B",
            static x => x.ValueAccessor = new GridValueAccessor<Row, string>(static _ => "b"),
            static x => x.Width = GridColumnWidth.Absolute(150),
            static x => x.MinWidth = 50,
            static x => x.Alignment = TextAlignment.End,
            static x => x.VerticalAlignment = TextAlignment.End,
            static x => x.LineCount = 2,
            static x => x.Format = "N0",
            static x => x.Converter = new MarkConverter(),
            static x => x.HeaderBackground = Colors.Red,
            static x => x.HeaderTextColor = Colors.Red,
            static x => x.TextColor = Colors.Red,
            static x => x.Background = Colors.Red,
            static x => x.IsBoolean = true,
            static x => x.CellPainter = static (_, _) => { },
            static x => x.IsReadOnly = false,
            static x => x.SortKey = "b",
            static x => x.AllowSorting = false,
            static x => x.AllowResizing = false
        ];
        var changed = 0;
        column.PropertyChanged += (_, _) => changed++;
        var failures = new List<Exception?>();

        // Act
        var thread = new Thread(() => failures.AddRange(changes.Select(x => Record.Exception(() => x(column)))));
        thread.Start();
        thread.Join();

        // Assert
        Assert.All(failures, static x => Assert.IsType<InvalidOperationException>(x));
        Assert.Equal(0, changed);
        Assert.All(changes, x => x(column));
        Assert.Equal(changes.Length, changed);
        Assert.Equal(150, grid.GetColumnHeaderBounds(0)!.Value.Width);
    }

    [Fact]
    public void ScrollingAndPaintingAllocateNothingForTheColumns()
    {
        // Arrange
        using var few = CreateGrid(Column("a"));
        using var many = CreateGrid(Column("a"), Column("b"), Column("c"));

        // Act
        var one = GridAllocation.Measure(few, static x => x.Paint());
        var three = GridAllocation.Measure(many, static x => x.Paint());

        // Assert
        Assert.Equal(one, three);
    }

    private static void Change(GridColumn column, bool appearance)
    {
        if (appearance)
        {
            column.TextColor = Colors.Red;
        }
        else
        {
            column.Header = "Next";
        }
    }

    private static int Invalidations(TestGridView grid) => ((TestViewHandler)grid.Handler!).Invalidations;

    private static GridColumn Column(string key) => new(key, key.ToUpperInvariant(), new GridValueAccessor<Row, string>(static x => x.Name)) { Width = GridColumnWidth.Absolute(100) };

    private static TestGridView CreateGrid(params GridColumn[] columns)
    {
        var grid = CreateDetachedGrid(columns);
        grid.Attach(400, 200);
        return grid;
    }

    private static TestGridView CreateDetachedGrid(params GridColumn[] columns)
    {
        var grid = new TestGridView();
        grid.ColumnDefinitions.ReplaceAll(columns);
        grid.ItemsSource = new[] { new Row("n0"), new Row("n1") };
        return grid;
    }

    private sealed record Row(string Name);

    private sealed class MarkConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
