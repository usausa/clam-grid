namespace ClamGrid.Tests;

public sealed class GridColumnTests
{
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
}
