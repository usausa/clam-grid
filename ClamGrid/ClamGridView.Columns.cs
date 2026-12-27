namespace ClamGrid;

using System.Diagnostics.CodeAnalysis;

using ClamGrid.Columns;

[ContentProperty(nameof(ColumnDefinitions))]
public partial class ClamGridView
{
    public static readonly BindableProperty ValueAccessorsProperty = BindableProperty.Create(nameof(ValueAccessors), typeof(IGridValueAccessorProvider), typeof(ClamGridView), validateValue: static (bindable, value) => ((ClamGridView)bindable).ValidateValueAccessors((IGridValueAccessorProvider?)value), propertyChanged: OnValueAccessorsChanged);
    public static readonly BindableProperty FrozenColumnCountProperty = BindableProperty.Create(nameof(FrozenColumnCount), typeof(int), typeof(ClamGridView), 0, validateValue: static (_, value) => ValidateCount(value, nameof(FrozenColumnCount)), propertyChanged: OnFrozenColumnCountChanged);
    public static readonly BindableProperty ColumnStatesProperty = BindableProperty.Create(nameof(ColumnStates), typeof(IReadOnlyList<GridColumnState>), typeof(ClamGridView), defaultBindingMode: BindingMode.TwoWay, validateValue: static (_, value) => ValidateItems(value, nameof(ColumnStates)), propertyChanged: OnColumnStatesChanged);

    private GridColumn[] columnCatalog = [];
    private GridColumnState[] columnStates = [];
    private GridColumnState[]? requestedStates;
    private GridColumn[] visibleColumns = [];
    private bool columnsDirty = true;
    private bool publishingStates;

    // All column definitions including hidden ones, declared as XAML content
    public GridColumnCollection ColumnDefinitions { get; } = [];

    // Visible columns in display order, built from the definitions and the states
    internal IReadOnlyList<GridColumn> ArrangedColumns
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

    private static bool ValidateCount(object? value, string name) =>
        (value is not int count) || (count >= 0) ? true : throw new ArgumentOutOfRangeException(name, value, "The value must be zero or more.");

    // An unregistered key is reported where the column is declared or the provider is set
    private bool ValidateValueAccessors(IGridValueAccessorProvider? provider)
    {
        if (!disposed && (provider is not null))
        {
            foreach (var column in ColumnDefinitions)
            {
                GridColumnSettings.ResolveValueAccessor(column, provider);
            }
        }

        return true;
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
