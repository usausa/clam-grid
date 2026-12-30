namespace Example.Components;

public sealed record VisibleColumn(GridColumn Definition, GridColumnWidth Width)
{
    public string Key => Definition.Key;
}
