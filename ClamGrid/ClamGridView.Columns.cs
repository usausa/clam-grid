namespace ClamGrid;

using System.Diagnostics.CodeAnalysis;

using ClamGrid.Columns;
using ClamGrid.Rendering;

[ContentProperty(nameof(ColumnDefinitions))]
public partial class ClamGridView
{
    public static readonly BindableProperty ValueAccessorsProperty = BindableProperty.Create(nameof(ValueAccessors), typeof(IGridValueAccessorProvider), typeof(ClamGridView), validateValue: static (bindable, value) => ((ClamGridView)bindable).ValidateValueAccessors((IGridValueAccessorProvider?)value), propertyChanged: OnValueAccessorsChanged);
    public static readonly BindableProperty FrozenColumnCountProperty = BindableProperty.Create(nameof(FrozenColumnCount), typeof(int), typeof(ClamGridView), 0, validateValue: static (bindable, value) => ValidateCount(bindable, value, nameof(FrozenColumnCount)), propertyChanged: OnFrozenColumnCountChanged);
    public static readonly BindableProperty ColumnStatesProperty = BindableProperty.Create(nameof(ColumnStates), typeof(IReadOnlyList<GridColumnState>), typeof(ClamGridView), defaultBindingMode: BindingMode.TwoWay, validateValue: static (bindable, value) => ValidateItems(value, nameof(ColumnStates)) && (((ClamGridView)bindable).publishingStates || ValidateChange(bindable, value)), propertyChanged: OnColumnStatesChanged);

    private GridColumn[] columnCatalog = [];
    private GridColumnState[] columnStates = [];
    private GridColumnState[]? requestedStates;
    private GridArrangedColumn[] visibleColumns = [];
    private bool columnsDirty = true;
    private bool publishingStates;

    // All column definitions including hidden ones, declared as XAML content
    public GridColumnCollection ColumnDefinitions { get; } = [];

    // Visible columns in display order, built from the definitions and the states
    internal IReadOnlyList<GridArrangedColumn> ArrangedColumns
    {
        get
        {
            EnsureColumns();
            return visibleColumns;
        }
    }

    // Resolves the value accessor of columns declared without one by key; the definitions keep theirs unresolved
    public IGridValueAccessorProvider? ValueAccessors
    {
        get => (IGridValueAccessorProvider?)GetValue(ValueAccessorsProperty);
        set => SetValue(ValueAccessorsProperty, value);
    }

    // Number of leading columns that stay in place while the others scroll horizontally
    public int FrozenColumnCount
    {
        get => (int)GetValue(FrozenColumnCountProperty);
        set => SetValue(FrozenColumnCountProperty, value);
    }

    // Visibility, order and saved width of all columns; the normalized value is written back for TwoWay bindings and null restores the default
    [AllowNull]
    public IReadOnlyList<GridColumnState> ColumnStates
    {
        get
        {
            EnsureColumns();
            return (IReadOnlyList<GridColumnState>?)GetValue(ColumnStatesProperty) ?? Array.AsReadOnly(columnStates);
        }
        set => SetValue(ColumnStatesProperty, value);
    }

    public GridColumnEditSession CreateColumnEditSession()
    {
        RequireUiThread();
        EnsureColumns();
        return GridColumnEditSession.Create(columnCatalog, columnStates);
    }

    private static void OnColumnStatesChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.publishingStates || !grid.BeginChange())
        {
            return;
        }

        grid.requestedStates = (newValue as IEnumerable<GridColumnState>)?.ToArray();
        grid.CancelInput();
        grid.InvalidateColumns();
    }

    private static void OnFrozenColumnCountChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.BeginChange())
        {
            grid.CancelInput();
            grid.InvalidateLayout();
        }
    }

    private static void OnValueAccessorsChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.BeginChange())
        {
            grid.CancelInput();
            grid.InvalidateColumns();
        }
    }

    private static bool ValidateCount(BindableObject bindable, object? value, string name) =>
        (value is not int count) || (count >= 0) ? ValidateChange(bindable, value) : throw new ArgumentOutOfRangeException(name, value, "The value must be zero or more.");

    // An unregistered key is reported where the column is declared or the provider is set
    private bool ValidateValueAccessors(IGridValueAccessorProvider? provider)
    {
        if (BeginChange() && (provider is not null))
        {
            foreach (var column in ColumnDefinitions)
            {
                GridColumnSettings.ResolveValueAccessor(column, column.Key, provider);
            }
        }

        return true;
    }

    internal void ValidateValueAccessor(GridColumn column, string key)
    {
        if (ValueAccessors is { } provider)
        {
            GridColumnSettings.ResolveValueAccessor(column, key, provider);
        }
    }

    private void OnColumnDefinitionsChanged(object? sender, EventArgs e)
    {
        if (!BeginChange())
        {
            return;
        }

        ValidateValueAccessors(ValueAccessors);
        CancelInput();
        InvalidateColumns();
    }

    internal void OnColumnDefinitionChanged(GridColumn column)
    {
        BeginChange();
        ValidateValueAccessor(column, column.Key);
        CancelInput();
        InvalidateColumns();
    }

    internal void OnColumnAppearanceChanged(GridColumn column)
    {
        BeginChange();
        CancelInput();
        if (!columnsDirty)
        {
            Array.Find(visibleColumns, x => ReferenceEquals(x.Definition, column))?.UpdateAppearance();
        }

        InvalidateSurface();
    }

    private void InvalidateColumns()
    {
        columnsDirty = true;
        InvalidateLayout();
    }

    // Definitions and states are folded into a single normalization, so declaring columns in XAML arranges them once
    private void EnsureColumns()
    {
        if (!columnsDirty || disposed)
        {
            return;
        }

        columnsDirty = false;
        var catalog = ColumnDefinitions.ToArray();
        var states = GridColumnSettings.Normalize(catalog, requestedStates);
        columnCatalog = catalog;
        columnStates = states;
        visibleColumns = GridColumnSettings.Arrange(catalog, states, ValueAccessors);
        HeaderLineCount = catalog.Select(static column => GridRenderer.GetTextLines(column.Header).Length).Append(1).Max();
        CellLineCount = catalog.Select(static column => column.LineCount).Append(1).Max();
        PublishColumnStates();
    }

    // A dragged width is saved in the column states, so the definitions keep their declared width
    private void SetColumnWidth(string key, double width)
    {
        EnsureColumns();
        requestedStates = columnStates.Select(state => state.Key == key ? state with { Width = width } : state).ToArray();
        InvalidateColumns();
    }

    // Writes the value back as a control side change so OneWay bindings survive and TwoWay bindings update the source
    private void PublishColumnStates()
    {
        if ((GetValue(ColumnStatesProperty) is IReadOnlyList<GridColumnState> current) && current.SequenceEqual(columnStates))
        {
            return;
        }

        publishingStates = true;
        try
        {
            SetValueFromRenderer(ColumnStatesProperty, Array.AsReadOnly(columnStates));
        }
        finally
        {
            publishingStates = false;
        }
    }
}
