namespace ClamGrid.Columns;

using ClamGrid.Rendering;

using SkiaSharp;

internal sealed class GridArrangedColumn
{
    public GridColumn Definition { get; }

    public string Key { get; }

    public string Header { get; }

    public IGridValueAccessor ValueAccessor { get; }

    public GridColumnWidth Width { get; }

    public double MinWidth { get; }

    public TextAlignment Alignment { get; private set; }

    public TextAlignment VerticalAlignment { get; private set; }

    public int LineCount { get; }

    public GridTextFormat TextFormat { get; }

    public IValueConverter? Converter { get; }

    public Color? HeaderBackground { get; private set; }

    public Color? HeaderTextColor { get; private set; }

    public Color? TextColor { get; private set; }

    public Color? Background { get; private set; }

    public bool IsBoolean { get; }

    public Action<SKCanvas, GridCellPaintContext>? CellPainter { get; }

    public bool? IsReadOnly { get; private set; }

    public string SortKey { get; }

    public bool AllowSorting { get; }

    public bool AllowResizing { get; private set; }

    public GridArrangedColumn(GridColumn definition, GridColumnWidth width, IGridValueAccessor valueAccessor)
    {
        Definition = definition;
        Key = definition.Key;
        Header = definition.Header;
        ValueAccessor = valueAccessor;
        Width = width;
        MinWidth = definition.MinWidth;
        LineCount = definition.LineCount;
        TextFormat = definition.TextFormat;
        Converter = definition.Converter;
        IsBoolean = definition.IsBoolean;
        CellPainter = definition.CellPainter;
        SortKey = definition.SortKey ?? definition.Key;
        AllowSorting = definition.AllowSorting;
        UpdateAppearance();
    }

    public void UpdateAppearance()
    {
        Alignment = Definition.Alignment;
        VerticalAlignment = Definition.VerticalAlignment;
        HeaderBackground = Definition.HeaderBackground;
        HeaderTextColor = Definition.HeaderTextColor;
        TextColor = Definition.TextColor;
        Background = Definition.Background;
        IsReadOnly = Definition.IsReadOnly;
        AllowResizing = Definition.AllowResizing;
    }
}
