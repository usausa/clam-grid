namespace ClamGrid.Tests;

public sealed class GridValueAccessorTests
{
    [Fact]
    public void ReadOnlyColumnRejectsEditsWithoutChangingTheItem()
    {
        // Arrange
        var item = new Item { IsVisible = true };
        IGridValueAccessor accessor = new GridValueAccessor<Item, bool>(static value => value.IsVisible);

        // Act & Assert
        Assert.False(accessor.CanWrite);
        Assert.Throws<InvalidOperationException>(() => accessor.SetValue(item, false));
        Assert.True(item.IsVisible);
    }

    [Fact]
    public void BooleanColumnWritesBackToTheOriginalItem()
    {
        // Arrange
        var item = new Item();
        IGridValueAccessor accessor = new GridValueAccessor<Item, bool>(static value => value.IsVisible, static (value, visible) => value.IsVisible = visible);

        // Act
        accessor.SetValue(item, true);

        // Assert
        Assert.True(item.IsVisible);
        Assert.Equal(true, accessor.GetValue(item));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    [InlineData(1)]
    public void InvalidBooleanValueDoesNotChangeTheItem(object? value)
    {
        // Arrange
        var item = new Item();
        IGridValueAccessor accessor = new GridValueAccessor<Item, bool>(static target => target.IsVisible, static (target, visible) => target.IsVisible = visible);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => accessor.SetValue(item, value));
        Assert.False(item.IsVisible);
    }

    [Fact]
    public void NullableColumnAcceptsNullWithoutConversion()
    {
        // Arrange
        var item = new Item { Text = "000123" };
        IGridValueAccessor accessor = new GridValueAccessor<Item, string?>(static value => value.Text, static (value, text) => value.Text = text);

        // Act & Assert
        Assert.Equal("000123", accessor.GetValue(item));

        // Act
        accessor.SetValue(item, null);

        // Assert
        Assert.Null(item.Text);
        Assert.Null(accessor.GetValue(item));
    }

    [Fact]
    public void WrongItemTypeIsRejectedBeforeCallingTheSetter()
    {
        // Arrange
        var called = false;
        IGridValueAccessor accessor = new GridValueAccessor<Item, bool>(static value => value.IsVisible, (_, _) => called = true);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => accessor.GetValue(new object()));
        Assert.Throws<ArgumentException>(() => accessor.SetValue(new object(), true));
        Assert.False(called);
    }

    [Fact]
    public void TextOfEveryValueKindMatchesTheTextOfTheBoxedValue()
    {
        // Arrange
        var item = new Item { IsVisible = true, Number = -1234 };
        GridColumn[] columns =
        [
            new("a", "A", new GridValueAccessor<Item, int>(static x => x.Number)),
            new("b", "B", new GridValueAccessor<Item, int>(static x => x.Number)) { Format = "{0:N0} pcs" },
            new("c", "C", new GridValueAccessor<Item, double>(static x => x.Number / 8.0)) { Format = "F2" },
            new("d", "D", new GridValueAccessor<Item, decimal>(static x => x.Number)) { Format = "C" },
            new("e", "E", new GridValueAccessor<Item, bool>(static x => x.IsVisible)),
            new("f", "F", new GridValueAccessor<Item, DayOfWeek>(static _ => DayOfWeek.Friday)) { Format = "D" },
            new("g", "G", new GridValueAccessor<Item, int?>(static _ => null)) { Format = "{0} pcs" },
            new("h", "H", new GridValueAccessor<Item, string?>(static x => x.Text)) { Format = "{0} san" }
        ];

        // Act & Assert
        foreach (var column in columns)
        {
            var text = ((IGridValueFormatter)column.ValueAccessor).Format(item, column.TextFormat, CultureInfo.CurrentCulture);
            Assert.Equal(GridRenderer.GetCellText(column.Arrange(), column.ValueAccessor.GetValue(item)), text);
        }
    }

    private sealed class Item
    {
        public bool IsVisible { get; set; }

        public string? Text { get; set; }

        public int Number { get; set; }
    }
}
