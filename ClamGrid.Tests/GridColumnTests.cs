namespace ClamGrid.Tests;

public sealed class GridColumnTests
{
    [Fact]
    public void DefaultsAreKept()
    {
        // Act
        var column = new GridColumn();

        // Assert
        Assert.Equal((String.Empty, String.Empty), (column.Key, column.Header));
        Assert.False(column.IsResolved);
        Assert.Equal((GridColumnWidth.Auto, 40d, 1), (column.Width, column.MinWidth, column.LineCount));
        Assert.Equal((TextAlignment.Start, TextAlignment.Center), (column.Alignment, column.VerticalAlignment));
        Assert.Equal((false, null, null), (column.IsBoolean, column.IsReadOnly, column.SortKey));
        Assert.Equal((true, true), (column.AllowSorting, column.AllowResizing));
        Assert.All(new object?[] { column.Format, column.Converter, column.CellPainter, column.HeaderBackground, column.HeaderTextColor, column.TextColor, column.Background }, Assert.Null);
    }

    [Fact]
    public void TheConstructorChecksItsArguments()
    {
        // Arrange
        var accessor = new GridValueAccessor<object, string>(static _ => String.Empty);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new GridColumn(" ", "A", accessor));
        Assert.Throws<ArgumentNullException>(() => new GridColumn(null!, "A", accessor));
        Assert.Throws<ArgumentNullException>(() => new GridColumn("a", null!, accessor));
        Assert.Throws<ArgumentNullException>(static () => new GridColumn("a", "A", null!));

        var column = new GridColumn("a", "A", accessor);
        Assert.Equal(("a", "A"), (column.Key, column.Header));
        Assert.Same(accessor, column.ValueAccessor);
    }

    [Fact]
    public void MinimumWidthMustBeFiniteAndZeroOrMore()
    {
        // Arrange
        var column = new GridColumn();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => column.MinWidth = -1);
        Assert.Throws<ArgumentOutOfRangeException>(() => column.MinWidth = Double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => column.MinWidth = Double.PositiveInfinity);
        Assert.Equal(40d, column.MinWidth);

        // Act
        column.MinWidth = 0;

        // Assert
        Assert.Equal(0d, column.MinWidth);
    }

    [Fact]
    public void HeaderAndValueAccessorMustNotBeNull()
    {
        // Arrange
        var accessor = new GridValueAccessor<object, string>(static _ => String.Empty);
        var column = new GridColumn { Header = "Name" };

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => column.Header = null!);
        Assert.Throws<ArgumentNullException>(() => column.ValueAccessor = null!);
        Assert.Equal("Name", column.Header);

        column.Header = "Next";
        column.ValueAccessor = accessor;
        Assert.Equal("Next", column.Header);
        Assert.Same(accessor, column.ValueAccessor);
    }

    [Fact]
    public void PropertiesCanBeBound()
    {
        // Arrange
        var column = new GridColumn { BindingContext = new Settings() };

        // Act
        column.SetBinding(GridColumn.HeaderProperty, new Binding(nameof(Settings.Title)));
        column.SetBinding(GridColumn.WidthProperty, new Binding(nameof(Settings.Width)));
        column.SetBinding(GridColumn.IsReadOnlyProperty, new Binding(nameof(Settings.IsReadOnly)));

        // Assert
        Assert.Equal("Title", column.Header);
        Assert.Equal(GridColumnWidth.Absolute(120), column.Width);
        Assert.True(column.IsReadOnly);
    }

    private sealed class Settings
    {
        public string Title { get; } = "Title";

        public GridColumnWidth Width { get; } = GridColumnWidth.Absolute(120);

        public bool? IsReadOnly { get; } = true;
    }
}
