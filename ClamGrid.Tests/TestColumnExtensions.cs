namespace ClamGrid.Tests;

internal static class TestColumnExtensions
{
    public static GridColumn With(this GridColumn column, Action<GridColumn> action)
    {
        action(column);
        return column;
    }

    public static GridArrangedColumn Arrange(this GridColumn column) => new(column, column.Width, column.ValueAccessor);

    public static GridArrangedColumn[] Arrange(this IEnumerable<GridColumn> columns) => columns.Select(static x => x.Arrange()).ToArray();
}
