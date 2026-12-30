namespace Example.Components;

// Lists the visible columns from the public definitions and states, the same way the grid arranges them
public static class GridViewExtensions
{
    public static IReadOnlyList<VisibleColumn> VisibleColumns(this ClamGridView grid)
    {
        var map = grid.ColumnDefinitions.ToDictionary(static column => column.Key, StringComparer.Ordinal);
        return grid.ColumnStates
            .Where(static state => state.IsVisible)
            .Select(state => new VisibleColumn(map[state.Key], state.Width is { } width ? GridColumnWidth.Absolute(width) : map[state.Key].Width))
            .ToArray();
    }
}
