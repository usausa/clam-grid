namespace ClamGrid;

using ClamGrid.Rendering;

using SkiaSharp;

// Has a parameterless constructor for XAML; a column without ValueAccessor is resolved by key from ClamGridView.ValueAccessors
public sealed record GridColumn
{
    public string Key { get; set; } = String.Empty;

    public string Header { get; set => field = value ?? throw new ArgumentNullException(nameof(value)); } = String.Empty;

    public IGridValueAccessor ValueAccessor { get; set => field = value ?? throw new ArgumentNullException(nameof(value)); } = GridUnresolvedValueAccessor.Instance;

    public GridColumnWidth Width { get; set; } = GridColumnWidth.Auto;

    public double MinWidth
    {
        get;
        set
        {
            if (!Double.IsFinite(value) || (value < 0))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The minimum width must be finite and non-negative.");
            }

            field = value;
        }
    } = 40;

    public TextAlignment Alignment { get; set; }

    public TextAlignment VerticalAlignment { get; set; } = TextAlignment.Center;

    public int LineCount { get; set; } = 1;

    // Composite format applied to any value when it contains '{' such as "{0:N0} pcs", otherwise a format string applied to IFormattable values such as "N0" or "yyyy/MM/dd"
    public string? Format
    {
        get;
        set
        {
            TextFormat = GridTextFormat.Parse(value);
            field = value;
        }
    }

    public IValueConverter? Converter { get; set; }

    public Color? HeaderBackground { get; set; }

    public Color? HeaderTextColor { get; set; }

    public Color? TextColor { get; set; }

    public Color? Background { get; set; }

    public bool IsBoolean { get; set; }

    public Action<SKCanvas, GridCellPaintContext>? CellPainter { get; set; }

    public bool? IsReadOnly { get; set; }

    public string? SortKey { get; set; }

    public bool AllowSorting { get; set; } = true;

    public bool AllowResizing { get; set; } = true;

    internal bool IsResolved => !ReferenceEquals(ValueAccessor, GridUnresolvedValueAccessor.Instance);

    internal GridTextFormat TextFormat { get; private set; } = GridTextFormat.Default;

    public GridColumn()
    {
    }

    public GridColumn(string key, string header, IGridValueAccessor valueAccessor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(valueAccessor);
        Key = key;
        Header = header;
        ValueAccessor = valueAccessor;
    }
}
