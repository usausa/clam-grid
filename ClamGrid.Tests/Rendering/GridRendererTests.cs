namespace ClamGrid.Tests.Rendering;

using SkiaSharp;

public sealed class GridRendererTests
{
    [Fact]
    public void FormatStringAppliesToFormattableValuesOnly()
    {
        // Arrange
        var column = Column("a").Arrange();
        var number6 = Column("a").With(static x => x.Format = "D6").Arrange();
        var compactDate = Column("a").With(static x => x.Format = "yyyyMMdd").Arrange();
        var date = new DateTime(2026, 9, 13, 8, 5, 0);

        // Act
        var number = GridRenderer.GetCellText(number6, 1234);
        var formattedDate = GridRenderer.GetCellText(compactDate, date);
        var text = GridRenderer.GetCellText(number6, "text");
        var nothing = GridRenderer.GetCellText(number6, null);
        var unformatted = GridRenderer.GetCellText(column, 1234);

        // Assert
        Assert.Equal("001234", number);
        Assert.Equal("20260913", formattedDate);
        Assert.Equal("text", text);
        Assert.Equal(String.Empty, nothing);
        Assert.Equal("1234", unformatted);
    }

    [Fact]
    public void ColumnFormatIsParsedWhenItIsSet()
    {
        // Arrange
        var column = Column("a");

        // Act & Assert
        Assert.Same(GridTextFormat.Default, column.TextFormat);

        column.Format = "{0:N0} pcs";
        var parsed = column.TextFormat;
        column.Header = "B";
        Assert.Same(parsed, column.TextFormat);
        Assert.Same(parsed, column.Arrange().TextFormat);
        Assert.Equal("1,234 pcs", parsed.Format(1234, CultureInfo.InvariantCulture));

        column.Format = "N0";
        Assert.Equal("1,234", column.TextFormat.Format(1234, CultureInfo.InvariantCulture));

        Assert.Throws<FormatException>(() => column.Format = "{0:N0");
        Assert.Equal("N0", column.Format);

        column.Format = null;
        Assert.Same(GridTextFormat.Default, column.TextFormat);
    }

    [Fact]
    public void ConverterRunsBeforeTheFormatString()
    {
        // Arrange
        var plain = Column("a").With(static x => x.Format = "D6").Arrange();
        var scaled = Column("a").With(static x => (x.Format, x.Converter) = ("D6", new ScaleConverter())).Arrange();
        var marked = Column("a").With(static x => (x.Format, x.Converter) = ("D6", new MarkConverter())).Arrange();

        // Act
        var formatted = GridRenderer.GetCellText(plain, 12);
        var converted = GridRenderer.GetCellText(scaled, 12);
        var text = GridRenderer.GetCellText(marked, 12);
        var nothing = GridRenderer.GetCellText(marked, null);

        // Assert
        Assert.Equal("000012", formatted);
        Assert.Equal("000120", converted);
        Assert.Equal("★12", text);
        Assert.Equal(String.Empty, nothing);
    }

    [Fact]
    public void DefaultHeaderMarksOnlyThePrimarySortKey()
    {
        // Arrange
        using var view = CreateView([new("a", true), new("b")]);
        using var renderer = new GridRenderer(new GridStyle());

        // Act
        var primary = renderer.GetHeaderMark(Column("a").Arrange(), view);
        var secondary = renderer.GetHeaderMark(Column("b").Arrange(), view);
        var unsorted = renderer.GetHeaderMark(Column("c").Arrange(), view);
        var disabled = renderer.GetHeaderMark(Column("a").With(static x => x.AllowSorting = false).Arrange(), view);
        var unbound = renderer.GetHeaderMark(Column("a").Arrange(), null);

        // Assert
        Assert.Equal("↓ ", primary);
        Assert.Equal(String.Empty, secondary);
        Assert.Equal(String.Empty, unsorted);
        Assert.Equal(String.Empty, disabled);
        Assert.Equal(String.Empty, unbound);
    }

    [Fact]
    public void CustomMarksCanFollowTheHeaderAndShowThePriority()
    {
        // Arrange
        using var view = CreateView([new("a", true), new("b")]);
        using var renderer = new GridRenderer(new GridStyle { AscendingSortMark = "▲", DescendingSortMark = "▼", SortMarkPosition = GridSortMarkPosition.End, SortPriorityVisible = true });

        // Act
        var primary = renderer.GetHeaderMark(Column("a").Arrange(), view);
        var secondary = renderer.GetHeaderMark(Column("b").Arrange(), view);
        var aliased = renderer.GetHeaderMark(Column("d").With(static x => x.SortKey = "a").Arrange(), view);

        // Assert
        Assert.Equal(" ▼1", primary);
        Assert.Equal(" ▲2", secondary);
        Assert.Same(primary, aliased);
    }

    [Fact]
    public void PriorityIsOmittedForASingleSortKey()
    {
        // Arrange
        using var view = CreateView([new("b")]);
        using var renderer = new GridRenderer(new GridStyle { AscendingSortMark = "▲", SortPriorityVisible = true });

        // Act
        var mark = renderer.GetHeaderMark(Column("b").Arrange(), view);

        // Assert
        Assert.Equal("▲ ", mark);
    }

    [Fact]
    public void EmptyMarkAddsNoSpace()
    {
        // Arrange
        using var view = CreateView([new("a")]);
        using var renderer = new GridRenderer(new GridStyle { AscendingSortMark = String.Empty });

        // Act
        var mark = renderer.GetHeaderMark(Column("a").Arrange(), view);

        // Assert
        Assert.Equal(String.Empty, mark);
    }

    [Fact]
    public void HeaderLinesBreakAtEveryLineBreak()
    {
        // Act & Assert
        Assert.Equal(["対応", "開始日"], GridRenderer.GetTextLines("対応\n開始日"));
        Assert.Equal(["A", "B", "C"], GridRenderer.GetTextLines("A\r\nB\rC"));
        Assert.Equal(["A", String.Empty], GridRenderer.GetTextLines("A\n"));
        Assert.Equal([String.Empty], GridRenderer.GetTextLines(String.Empty));
    }

    [Fact]
    public void MultiLineHeaderIsMeasuredByItsWidestLine()
    {
        // Arrange
        using var renderer = new GridRenderer(new GridStyle());
        var single = Column("a").With(static x => x.Header = "WWWWWWWW").Arrange();
        var last = Column("a").With(static x => x.Header = "W\nWWWWWWWW").Arrange();
        var first = Column("a").With(static x => x.Header = "WWWWWWWW\nW").Arrange();

        // Act
        var widths = renderer.MeasureColumns([single, last, first], [], 1000, 0, null);

        // Assert
        Assert.True(widths[0] > single.MinWidth);
        Assert.Equal(widths[0], widths[1]);
        Assert.Equal(widths[0], widths[2]);
    }

    [Fact]
    public void AutomaticHeightGrowsWithTheLines()
    {
        // Arrange
        using var renderer = new GridRenderer(new GridStyle());

        // Act
        var one = renderer.GetAutoHeight(1);
        var two = renderer.GetAutoHeight(2);

        // Assert
        Assert.Equal(renderer.AutoRowHeight, one);
        Assert.Equal(one, renderer.GetAutoHeight(0));
        Assert.True(two > one);
        Assert.True(two < one * 2);
    }

    [Fact]
    public void MeasurementUsesFallbackFontsForCharactersThePrimaryFontLacks()
    {
        // Arrange
        using var renderer = new GridRenderer(new GridStyle());
        var column = new GridColumn("id", "見出し 🍎 ▲", new GridValueAccessor<Item, int>(static x => x.Id));

        // Act
        var widths = renderer.MeasureColumns([column.Arrange()], [new Item(1)], 500, 1, null);

        // Assert
        Assert.True(widths[0] > 0);
        Assert.True(renderer.AutoRowHeight > 0);
        Assert.True(renderer.Measurements > 0);
    }

    [Fact]
    public void RowHeaderTextCallbackOverridesTheRowNumber()
    {
        // Arrange
        using var renderer = new GridRenderer(new GridStyle { RowHeaderText = static context => context.IsSelected ? "S" : null });
        using var plainRenderer = new GridRenderer(new GridStyle());
        var item = new Item(1);

        // Act
        var selected = renderer.GetRowHeaderText(item, 4, true);
        var unselected = renderer.GetRowHeaderText(item, 4, false);
        var plain = plainRenderer.GetRowHeaderText(item, 4, true);
        var large = plainRenderer.GetRowHeaderText(item, 999, false);

        // Assert
        Assert.Equal("S", selected);
        Assert.Equal("5", unselected);
        Assert.Equal("5", plain);
        Assert.Equal("1000", large);
        Assert.Same(large, plainRenderer.GetRowHeaderText(item, 999, true));
    }

    [Fact]
    public void AlternatingRowsYieldToRowAndColumnColors()
    {
        // Arrange
        var style = new GridStyle { Background = Colors.White, AlternatingRowBackground = Colors.LightGray };
        var plain = Column("a").Arrange();
        var colored = Column("a").With(static x => x.Background = Colors.Yellow).Arrange();

        // Act
        var even = GridRenderer.GetCellBackground(style, plain, 2, null);
        var odd = GridRenderer.GetCellBackground(style, plain, 3, null);
        var column = GridRenderer.GetCellBackground(style, colored, 3, null);
        var row = GridRenderer.GetCellBackground(style, colored, 3, Colors.Red);
        var unset = GridRenderer.GetCellBackground(new GridStyle { Background = Colors.White }, plain, 3, null);

        // Assert
        Assert.Equal(Colors.White, even);
        Assert.Equal(Colors.LightGray, odd);
        Assert.Equal(Colors.Yellow, column);
        Assert.Equal(Colors.Red, row);
        Assert.Equal(Colors.White, unset);
    }

    [Fact]
    public void AutoRowHeightIncludesFontsResolvedWhileMeasuring()
    {
        // Arrange
        using var renderer = new GridRenderer(new GridStyle());
        var before = renderer.AutoRowHeight;
        var column = new GridColumn("id", "日本語の見出し", new GridValueAccessor<Item, int>(static x => x.Id));

        // Act
        renderer.MeasureColumns([column.Arrange()], [new Item(1)], 500, 1, null);
        var after = renderer.AutoRowHeight;

        // Assert
        Assert.True(after >= before);
        Assert.Equal(after, renderer.AutoRowHeight);
    }

    [Theory]
    [InlineData("日本語")]
    [InlineData("🔥")]
    public void AutoRowHeightDoesNotChangeAfterRenderingFixedWidthCells(string format)
    {
        // Arrange
        var items = CreateItems(3);
        using var renderer = new GridRenderer(new GridStyle());
        using var bitmap = new SKBitmap(300, 200);
        using var canvas = new SKCanvas(bitmap);
        GridArrangedColumn[] columns = [new GridColumn("id", "ID", new GridValueAccessor<Item, int>(static x => x.Id)) { Width = GridColumnWidth.Absolute(150), Format = format }.Arrange()];
        renderer.MeasureColumns(columns, items, 300, 3, null);
        var measured = renderer.AutoRowHeight;

        // Act
        renderer.Render(canvas, CreateLayout(items), columns, items, null, false);

        // Assert
        Assert.Equal(measured, renderer.AutoRowHeight);
    }

    [Fact]
    public void FixedWidthCellsAreReadOnceForTheSampleRows()
    {
        // Arrange
        var reads = 0;
        var column = new GridColumn("id", "ID", new GridValueAccessor<Item, int>(x =>
        {
            reads++;
            return x.Id;
        })) { Width = GridColumnWidth.Absolute(150) };
        GridArrangedColumn[] columns = [column.Arrange()];
        using var renderer = new GridRenderer(new GridStyle());

        // Act & Assert
        renderer.MeasureColumns(columns, CreateItems(3), 300, 10, null);
        Assert.Equal(3, reads);
        renderer.MeasureColumns(columns, CreateItems(3), 200, 10, null);
        Assert.Equal(3, reads);
        renderer.MeasureColumns(columns, CreateItems(5), 300, 10, null);
        Assert.Equal(5, reads);
        renderer.MeasureColumns(columns, CreateItems(20), 300, 10, null);
        Assert.Equal(10, reads);
        renderer.MeasureColumns(columns, [], 300, 10, null);
        renderer.MeasureColumns(columns, CreateItems(2), 300, 10, null);
        Assert.Equal(12, reads);
        renderer.MeasureColumns([column.Arrange()], CreateItems(2), 300, 10, null);
        Assert.Equal(14, reads);
        using var view = new GridDataView<Item>(CreateItems(2));
        renderer.MeasureColumns([column.Arrange()], view.Items, 300, 10, view);
        Assert.Equal(16, reads);
    }

    [Fact]
    public void FixedWidthCellsAreNotReadWhenTheHeightsAreSet()
    {
        // Arrange
        var reads = 0;
        GridArrangedColumn[] columns =
        [
            new GridColumn("id", "ID", new GridValueAccessor<Item, int>(x =>
            {
                reads++;
                return x.Id;
            })) { Width = GridColumnWidth.Absolute(150) }.Arrange()
        ];
        using var both = new GridRenderer(new GridStyle { RowHeight = 40, HeaderHeight = 40 });
        using var noHeader = new GridRenderer(new GridStyle { RowHeight = 40, ColumnHeadersVisible = false });
        using var autoHeader = new GridRenderer(new GridStyle { RowHeight = 40 });

        // Act & Assert
        both.MeasureColumns(columns, CreateItems(3), 300, 10, null);
        noHeader.MeasureColumns(columns, CreateItems(3), 300, 10, null);
        Assert.Equal(0, reads);
        autoHeader.MeasureColumns(columns, CreateItems(3), 300, 10, null);
        Assert.Equal(3, reads);
    }

    [Fact]
    public void IntegerTextCellsAddNoAllocationPerFrame()
    {
        // Arrange
        var items = CreateItems(20);
        var layout = CreateLayout(items);

        // Act
        var allocated = MeasureFrameAllocation(Column("a"), layout, items);

        // Assert
        Assert.Equal(0L, allocated);
    }

    [Fact]
    public void DoubleTextCellsAllocateOnlyTheirText()
    {
        // Arrange
        var items = CreateItems(20);
        var layout = CreateLayout(items);
        var column = new GridColumn("a", "A", new GridValueAccessor<Item, double>(static x => x.Id));
        var texts = GridAllocation.Measure((items, layout.VisibleRows), static x =>
        {
            for (var row = x.VisibleRows.Start; row < x.VisibleRows.End; row++)
            {
                _ = ((double)x.items[row].Id).ToString(CultureInfo.CurrentCulture);
            }
        });

        // Act
        var allocated = MeasureFrameAllocation(column, layout, items);

        // Assert
        Assert.Equal(texts, allocated);
    }

    [Fact]
    public void SampledCellsAreMeasuredWithoutAllocatingPerRow()
    {
        // Arrange
        var items = Enumerable.Range(0, 40).Select(static x => new Item(x % 4)).ToArray();
        GridArrangedColumn[] columns = [Column("a").Arrange()];
        using var renderer = new GridRenderer(new GridStyle());

        // Act
        var few = GridAllocation.Measure((renderer, columns, items), static x => x.renderer.MeasureColumns(x.columns, x.items, 500, 10, null));
        var many = GridAllocation.Measure((renderer, columns, items), static x => x.renderer.MeasureColumns(x.columns, x.items, 500, 40, null));

        // Assert
        Assert.Equal(few, many);
    }

    [Fact]
    public void AutomaticWidthMeasuresTheConvertedText()
    {
        // Arrange
        using var renderer = new GridRenderer(new GridStyle());
        var plain = Column("a").With(static x => x.MinWidth = 0).Arrange();
        var marked = Column("a").With(static x => (x.MinWidth, x.Converter) = (0, new MarkConverter())).Arrange();

        // Act
        var widths = renderer.MeasureColumns([plain, marked], [new Item(12)], 1000, 1, null);

        // Assert
        Assert.True(widths[1] > widths[0]);
    }

    [Fact]
    public void CellColorsReceiveTheValueOfTextCells()
    {
        // Arrange
        var values = new List<object?>();
        var items = CreateItems(3);
        using var renderer = new GridRenderer(new GridStyle { CellColors = Record });
        using var bitmap = new SKBitmap(300, 200);
        using var canvas = new SKCanvas(bitmap);

        // Act
        renderer.Render(canvas, CreateLayout(items), [Column("a").Arrange()], items, null, false);

        // Assert
        Assert.Equal([0, 1, 2], values);

        GridColors Record(GridCellColorContext context)
        {
            values.Add(context.Value);
            return default;
        }
    }

    private static Item[] CreateItems(int count) => Enumerable.Range(0, count).Select(static x => new Item(x)).ToArray();

    private static GridLayout CreateLayout(Item[] items) => new([150], items.Length, 40, 0, 0, 300, 200);

    private static long MeasureFrameAllocation(GridColumn column, GridLayout layout, Item[] items)
    {
        GridArrangedColumn[] columns = [column.Arrange()];
        using var renderer = new GridRenderer(new GridStyle { ScrollBarVisible = false });
        using var bitmap = new SKBitmap(300, 200);
        using var canvas = new SKCanvas(bitmap);
        return GridAllocation.Measure((renderer, canvas, layout, columns, items), static x => x.renderer.Render(x.canvas, x.layout, x.columns, x.items, null, false));
    }

    private static GridDataView<Item> CreateView(IEnumerable<GridSortOrder> orders)
    {
        Item[] items = [new(1), new(2)];
        var view = new GridDataView<Item>(items, static x => x.Id);
        view.RegisterSort("a", static x => x.Id);
        view.RegisterSort("b", static x => -x.Id);
        view.RestoreSortOrders(orders);
        return view;
    }

    private static GridColumn Column(string key) => new(key, key.ToUpperInvariant(), new GridValueAccessor<Item, int>(static x => x.Id));

    private sealed record Item(int Id);

    // Keeps the value formattable
    private sealed class ScaleConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int number ? number * 10 : value;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    // Produces text, so the format string no longer applies
    private sealed class MarkConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is null ? null : $"★{value}";

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
