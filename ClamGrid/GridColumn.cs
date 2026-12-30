namespace ClamGrid;

using ClamGrid.Rendering;

using SkiaSharp;

// Has a parameterless constructor for XAML; a column without ValueAccessor is resolved by key from ClamGridView.ValueAccessors
public sealed class GridColumn : Element
{
    public static readonly BindableProperty KeyProperty = BindableProperty.Create(nameof(Key), typeof(string), typeof(GridColumn), String.Empty, validateValue: ValidateKey, propertyChanged: OnKeyChanged);
    public static readonly BindableProperty HeaderProperty = BindableProperty.Create(nameof(Header), typeof(string), typeof(GridColumn), String.Empty, validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(Header)), propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty ValueAccessorProperty = BindableProperty.Create(nameof(ValueAccessor), typeof(IGridValueAccessor), typeof(GridColumn), GridUnresolvedValueAccessor.Instance, validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(ValueAccessor)), propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty WidthProperty = BindableProperty.Create(nameof(Width), typeof(GridColumnWidth), typeof(GridColumn), GridColumnWidth.Auto, validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty MinWidthProperty = BindableProperty.Create(nameof(MinWidth), typeof(double), typeof(GridColumn), 40d, validateValue: static (bindable, value) => ValidateMinWidth(bindable, value, nameof(MinWidth)), propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty AlignmentProperty = BindableProperty.Create(nameof(Alignment), typeof(TextAlignment), typeof(GridColumn), TextAlignment.Start, validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty VerticalAlignmentProperty = BindableProperty.Create(nameof(VerticalAlignment), typeof(TextAlignment), typeof(GridColumn), TextAlignment.Center, validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty LineCountProperty = BindableProperty.Create(nameof(LineCount), typeof(int), typeof(GridColumn), 1, validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty FormatProperty = BindableProperty.Create(nameof(Format), typeof(string), typeof(GridColumn), validateValue: ValidateFormat, propertyChanged: OnFormatChanged);
    public static readonly BindableProperty ConverterProperty = BindableProperty.Create(nameof(Converter), typeof(IValueConverter), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty HeaderBackgroundProperty = BindableProperty.Create(nameof(HeaderBackground), typeof(Color), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty HeaderTextColorProperty = BindableProperty.Create(nameof(HeaderTextColor), typeof(Color), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty BackgroundProperty = BindableProperty.Create(nameof(Background), typeof(Color), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty IsBooleanProperty = BindableProperty.Create(nameof(IsBoolean), typeof(bool), typeof(GridColumn), false, validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty CellPainterProperty = BindableProperty.Create(nameof(CellPainter), typeof(Action<SKCanvas, GridCellPaintContext>), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty IsReadOnlyProperty = BindableProperty.Create(nameof(IsReadOnly), typeof(bool?), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);
    public static readonly BindableProperty SortKeyProperty = BindableProperty.Create(nameof(SortKey), typeof(string), typeof(GridColumn), validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty AllowSortingProperty = BindableProperty.Create(nameof(AllowSorting), typeof(bool), typeof(GridColumn), true, validateValue: ValidateChange, propertyChanged: OnDefinitionChanged);
    public static readonly BindableProperty AllowResizingProperty = BindableProperty.Create(nameof(AllowResizing), typeof(bool), typeof(GridColumn), true, validateValue: ValidateChange, propertyChanged: OnAppearanceChanged);

    private WeakReference<GridColumnCollection>[] collections = [];

    public string Key
    {
        get => (string)GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IGridValueAccessor ValueAccessor
    {
        get => (IGridValueAccessor)GetValue(ValueAccessorProperty);
        set => SetValue(ValueAccessorProperty, value);
    }

    public GridColumnWidth Width
    {
        get => (GridColumnWidth)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    public double MinWidth
    {
        get => (double)GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    public TextAlignment Alignment
    {
        get => (TextAlignment)GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    public TextAlignment VerticalAlignment
    {
        get => (TextAlignment)GetValue(VerticalAlignmentProperty);
        set => SetValue(VerticalAlignmentProperty, value);
    }

    public int LineCount
    {
        get => (int)GetValue(LineCountProperty);
        set => SetValue(LineCountProperty, value);
    }

    // Composite format applied to any value when it contains '{' such as "{0:N0} pcs", otherwise a format string applied to IFormattable values such as "N0" or "yyyy/MM/dd"
    public string? Format
    {
        get => (string?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    public IValueConverter? Converter
    {
        get => (IValueConverter?)GetValue(ConverterProperty);
        set => SetValue(ConverterProperty, value);
    }

    public Color? HeaderBackground
    {
        get => (Color?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    public Color? HeaderTextColor
    {
        get => (Color?)GetValue(HeaderTextColorProperty);
        set => SetValue(HeaderTextColorProperty, value);
    }

    public Color? TextColor
    {
        get => (Color?)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public Color? Background
    {
        get => (Color?)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public bool IsBoolean
    {
        get => (bool)GetValue(IsBooleanProperty);
        set => SetValue(IsBooleanProperty, value);
    }

    public Action<SKCanvas, GridCellPaintContext>? CellPainter
    {
        get => (Action<SKCanvas, GridCellPaintContext>?)GetValue(CellPainterProperty);
        set => SetValue(CellPainterProperty, value);
    }

    public bool? IsReadOnly
    {
        get => (bool?)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public string? SortKey
    {
        get => (string?)GetValue(SortKeyProperty);
        set => SetValue(SortKeyProperty, value);
    }

    public bool AllowSorting
    {
        get => (bool)GetValue(AllowSortingProperty);
        set => SetValue(AllowSortingProperty, value);
    }

    public bool AllowResizing
    {
        get => (bool)GetValue(AllowResizingProperty);
        set => SetValue(AllowResizingProperty, value);
    }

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

    internal void AddCollection(WeakReference<GridColumnCollection> collection) => collections = [.. collections.Where(static x => x.TryGetTarget(out _)), collection];

    internal void RemoveCollection(WeakReference<GridColumnCollection> collection) => collections = collections.Where(x => !ReferenceEquals(x, collection)).ToArray();

    private static bool ValidateKey(BindableObject bindable, object? value)
    {
        ((GridColumn)bindable).CheckKey((string?)value);
        return true;
    }

    private static bool ValidateNotNull(BindableObject bindable, object? value, string name) =>
        value is not null ? ValidateChange(bindable, value) : throw new ArgumentNullException(name);

    private static bool ValidateMinWidth(BindableObject bindable, object? value, string name) =>
        (value is not double number) || (Double.IsFinite(number) && (number >= 0)) ? ValidateChange(bindable, value) : throw new ArgumentOutOfRangeException(name, value, "The minimum width must be finite and non-negative.");

    private static bool ValidateFormat(BindableObject bindable, object? value)
    {
        GridTextFormat.Parse((string?)value);
        return ValidateChange(bindable, value);
    }

    private static bool ValidateChange(BindableObject bindable, object? value)
    {
        foreach (var reference in ((GridColumn)bindable).collections)
        {
            if (reference.TryGetTarget(out var collection))
            {
                collection.Owner?.BeginChange();
            }
        }

        return true;
    }

    private static void OnKeyChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var column = (GridColumn)bindable;
        column.CheckKey((string?)newValue);
        column.NotifyDefinitionChanged();
    }

    private static void OnFormatChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var column = (GridColumn)bindable;
        column.TextFormat = GridTextFormat.Parse((string?)newValue);
        column.NotifyDefinitionChanged();
    }

    private static void OnDefinitionChanged(BindableObject bindable, object? oldValue, object? newValue) => ((GridColumn)bindable).NotifyDefinitionChanged();

    private static void OnAppearanceChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var column = (GridColumn)bindable;
        foreach (var reference in column.collections)
        {
            if (reference.TryGetTarget(out var collection))
            {
                collection.Owner?.OnColumnAppearanceChanged(column);
            }
        }
    }

    private void CheckKey(string? key)
    {
        foreach (var reference in collections)
        {
            if (reference.TryGetTarget(out var collection))
            {
                collection.ValidateKeyChange(this, key);
            }
        }
    }

    private void NotifyDefinitionChanged()
    {
        foreach (var reference in collections)
        {
            if (reference.TryGetTarget(out var collection))
            {
                collection.Owner?.OnColumnDefinitionChanged(this);
            }
        }
    }
}
