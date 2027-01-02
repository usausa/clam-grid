namespace ClamGrid;

using System.Collections;
using System.Diagnostics;

using ClamGrid.Layout;
using ClamGrid.Platform;
using ClamGrid.Rendering;

using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

public partial class ClamGridView : SKCanvasView, IDisposable
{
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(nameof(ItemsSource), typeof(IEnumerable), typeof(ClamGridView), validateValue: static (bindable, value) => ((ClamGridView)bindable).PrepareDataView((IEnumerable?)value), propertyChanged: OnItemsSourceChanged);
    public static readonly BindableProperty SelectionModeProperty = BindableProperty.Create(nameof(SelectionMode), typeof(GridSelectionMode), typeof(ClamGridView), GridSelectionMode.MultipleToggle, validateValue: static (bindable, value) => ((ClamGridView)bindable).PrepareSelectionMode(value, nameof(SelectionMode)), propertyChanged: OnSelectionModeChanged);
    public static readonly BindableProperty EmptyTextProperty = BindableProperty.Create(nameof(EmptyText), typeof(string), typeof(ClamGridView), validateValue: ValidateChange, propertyChanged: OnEmptyTextChanged);

    private static readonly SKColor AccentColor = new(0x25, 0x63, 0xEB);

    private GridDataView<object>? ownedDataView;
    private GridDataView<object>? preparedDataView;
    private bool dataSubscribed;
    private bool applyingSelectionMode;
    private bool selectionModeFromView;
    private long inputGeneration;
    private long lastResetVersion;
    private GridRenderer? renderer;
    private IGridPlatformBridge? platform;
    private bool disposed;
    private bool layoutDirty = true;
    private Func<GridLayout, bool>? pendingScroll;

    public event EventHandler<GridCellEventArgs>? CellTapped;

    public event EventHandler<GridFrameEventArgs>? FrameRendered;

    public event EventHandler? SelectionChanged;

    public event EventHandler<GridSortRequestedEventArgs>? SortRequested;

    public event EventHandler? SortChanged;

    public event EventHandler<GridSortFailedEventArgs>? SortFailed;

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public GridSelectionMode SelectionMode
    {
        get => DataView?.SelectionMode ?? (GridSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public string? EmptyText
    {
        get => (string?)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    public IGridDataView? DataView { get; private set; }

    public int RowCount => Items.Count;

    public int SelectedCount => DataView?.SelectedCount ?? 0;

    public IReadOnlyList<object> SelectedItems => DataView?.SelectedItems ?? Array.Empty<object>();

    public int AutoMeasureRowLimit
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            if (!BeginChange())
            {
                return;
            }

            field = value;
            InvalidateLayout();
        }
    }

    public double ScrollX => CurrentLayout?.ScrollX ?? 0;

    public double ScrollY => CurrentLayout?.ScrollY ?? 0;

    private IReadOnlyList<object> Items => DataView?.Items ?? Array.Empty<object>();

    private GridLayout? CurrentLayout { get; set; }

    // Every definition counts, hidden ones included, so showing or hiding columns keeps the header and row heights
    private int HeaderLineCount
    {
        get => EffectiveStyle.RowHeadersVisible ? Math.Max(field, GridRenderer.GetTextLines(EffectiveStyle.CornerText).Length) : field;
        set;
    } = 1;

    private int CellLineCount { get; set; } = 1;

    public ClamGridView()
    {
        AutoMeasureRowLimit = 32;
        EnableTouchEvents = true;
        ColumnDefinitions.Owner = this;
        ColumnDefinitions.Changed += OnColumnDefinitionsChanged;
        Touch += OnGridTouch;
        SizeChanged += OnSizeChanged;
        Unloaded += OnUnloaded;
        SetDataSource(null);
    }

    //--------------------------------------------------------------------------------
    // Platform
    //--------------------------------------------------------------------------------

    partial void AttachPlatform();

    private void DetachPlatform()
    {
        platform?.Dispose();
        platform = null;
    }

    private void ResetPlatform()
    {
        DetachPlatform();
        AttachPlatform();
    }

    private void SetParentIntercept(bool allow) => platform?.SetParentIntercept(allow);

    //--------------------------------------------------------------------------------
    // Lifecycle
    //--------------------------------------------------------------------------------

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || disposed)
        {
            return;
        }

        CancelPendingSort();
        disposed = true;
        UnsubscribeData();
        ownedDataView?.Dispose();
        ownedDataView = null;
        preparedDataView?.Dispose();
        preparedDataView = null;
        CancelInput(true);
        if (inputTimer is not null)
        {
            inputTimer.Tick -= OnInputTick;
            inputTimer = null;
        }

        DetachPlatform();
        renderer?.Dispose();
        renderer = null;
        ColumnDefinitions.StopWatching();
        ColumnDefinitions.Owner = null;
        ColumnDefinitions.Changed -= OnColumnDefinitionsChanged;
        Touch -= OnGridTouch;
        SizeChanged -= OnSizeChanged;
        Unloaded -= OnUnloaded;
    }

    protected override void OnHandlerChanging(HandlerChangingEventArgs args)
    {
        if (!disposed)
        {
            CancelPendingSort();
        }

        UnsubscribeData();
        ColumnDefinitions.StopWatching();
        ownedDataView?.Suspend();
        CancelInput(true);
        DetachPlatform();
        renderer?.Dispose();
        renderer = null;
        layoutDirty = true;
        base.OnHandlerChanging(args);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (!disposed && (Handler is not null))
        {
            if (ownedDataView is { } owned)
            {
                owned.Resume();
                lastResetVersion = owned.ResetVersion;
            }
            else if ((DataView is { } view) && (lastResetVersion != view.ResetVersion))
            {
                CurrentLayout = null;
                lastResetVersion = view.ResetVersion;
            }

            SubscribeData();
            ColumnDefinitions.StartWatching();
            columnsDirty = true;
            layoutDirty = true;
            NotifyDataProperties();
        }

        AttachPlatform();
        InvalidateCanvas();
        if (!disposed)
        {
            PublishDetachedChanges();
            if (Handler is not null)
            {
                ColumnDefinitions.ValidateKeys();
                ValidateValueAccessors(ValueAccessors);
            }
        }
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if ((propertyName is nameof(IsEnabled) or nameof(IsVisible)) && (!IsEnabled || !IsVisible))
        {
            CancelInput(true);
        }

        if (propertyName is nameof(BackgroundColor))
        {
            RefreshStyle();
            InvalidateCanvas();
        }
    }

    //--------------------------------------------------------------------------------
    // Selection
    //--------------------------------------------------------------------------------

    public bool IsSelected(int rowIndex) => DataView?.IsSelected(rowIndex) ?? false;

    public bool SetSelected(int rowIndex, bool value)
    {
        RequireUiThread();
        return DataView?.SetSelected(rowIndex, value) ?? false;
    }

    public bool TryToggleSelection(int rowIndex, out bool isSelected)
    {
        RequireUiThread();
        isSelected = false;
        return DataView?.TryToggleSelection(rowIndex, out isSelected) ?? false;
    }

    public bool TryToggleSelectionByKey(object key, out bool isSelected)
    {
        var row = DataView?.IndexOfKey(key) ?? -1;
        if (!TryToggleSelection(row, out isSelected))
        {
            return false;
        }

        ScrollIntoView(row);
        return true;
    }

    public void SelectAll()
    {
        RequireUiThread();
        DataView?.SelectAll();
    }

    public void ClearSelection()
    {
        RequireUiThread();
        DataView?.ClearSelection();
    }

    //--------------------------------------------------------------------------------
    // Sort
    //--------------------------------------------------------------------------------

    public GridSortResult SortByColumn(string columnKey)
    {
        RequireUiThread();
        if ((IndexOfColumn(columnKey) is not { } columnIndex) || !ArrangedColumns[columnIndex].AllowSorting || (DataView is null))
        {
            return new GridSortResult(GridSortStatus.Rejected, Array.Empty<string>());
        }

        var column = ArrangedColumns[columnIndex];
        return DataView.SortBy(column.SortKey, SortCycle);
    }

    private int? IndexOfColumn(string columnKey)
    {
        var columns = ArrangedColumns;
        for (var i = 0; i < columns.Count; i++)
        {
            if (String.Equals(columns[i].Key, columnKey, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return null;
    }

    //--------------------------------------------------------------------------------
    // Scroll
    //--------------------------------------------------------------------------------

    public void Refresh()
    {
        RequireUiThread();
        DataView?.Refresh();
        if (!dataSubscribed)
        {
            InvalidateLayout();
        }
    }

    public void ScrollTo(double x, double y) => RequestScroll(layout => layout.ScrollTo(x, y));

    // Places the row at the position; the column is revealed with the smallest move and a null column keeps the horizontal offset
    public bool ScrollIntoView(int rowIndex, string? columnKey = null, ScrollToPosition position = ScrollToPosition.MakeVisible)
    {
        if (!Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        var columnIndex = columnKey is null ? null : IndexOfColumn(columnKey);
        return RequestScroll(layout => layout.ScrollIntoView(rowIndex, columnIndex, position));
    }

    // Moves only vertically; false when no shown row has the key
    public bool ScrollIntoViewByKey(object key, ScrollToPosition position = ScrollToPosition.MakeVisible)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        return RequestScroll(layout => layout.ScrollIntoView(DataView?.IndexOfKey(key) ?? -1, null, position));
    }

    public GridHit HitTest(double x, double y)
    {
        RequireUiThread();
        EnsureLayout();
        var hit = CurrentLayout?.HitTest(x, y) ?? GridHit.None;
        return (hit.ColumnIndex >= 0) && (hit.ColumnIndex < ArrangedColumns.Count) ? hit with { ColumnKey = ArrangedColumns[hit.ColumnIndex].Key } : hit;
    }

    public Rect BodyBounds
    {
        get
        {
            RequireUiThread();
            EnsureLayout();
            return CurrentLayout is { } layout ? ToRect(layout.BodyBounds) : Rect.Zero;
        }
    }

    public Rect? GetCellBounds(int row, int column)
    {
        RequireUiThread();
        EnsureLayout();
        return (CurrentLayout is { } layout) && IsRowIndex(row) && IsColumnIndex(column) ? ToRect(layout.GetCellBounds(row, column)) : null;
    }

    public Rect? GetCellBounds(int row, string columnKey)
    {
        RequireUiThread();
        return GetCellBounds(row, IndexOfArrangedColumn(columnKey));
    }

    public Rect? GetColumnHeaderBounds(int column)
    {
        RequireUiThread();
        EnsureLayout();
        return (CurrentLayout is { } layout) && IsColumnIndex(column) ? ToRect(layout.GetColumnHeaderBounds(column)) : null;
    }

    public Rect? GetColumnHeaderBounds(string columnKey)
    {
        RequireUiThread();
        return GetColumnHeaderBounds(IndexOfArrangedColumn(columnKey));
    }

    public Rect? GetRowHeaderBounds(int row)
    {
        RequireUiThread();
        EnsureLayout();
        return (CurrentLayout is { } layout) && IsRowIndex(row) ? ToRect(layout.GetRowHeaderBounds(row)) : null;
    }

    private bool IsRowIndex(int row) => (row >= 0) && (row < RowCount);

    private bool IsColumnIndex(int column) => (column >= 0) && (column < ArrangedColumns.Count);

    private int IndexOfArrangedColumn(string columnKey)
    {
        var columns = ArrangedColumns;
        for (var i = 0; i < columns.Count; i++)
        {
            if (String.Equals(columns[i].Key, columnKey, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private static Rect ToRect(GridRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    //--------------------------------------------------------------------------------
    // Render
    //--------------------------------------------------------------------------------

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var started = Stopwatch.GetTimestamp();
        var measurements = renderer?.Measurements ?? 0;
        EnsureLayout();
        if ((CurrentLayout is not { } current) || (renderer is not { } currentRenderer) || (Width <= 0) || (Height <= 0))
        {
            e.Surface.Canvas.Clear();
            return;
        }

        var canvas = e.Surface.Canvas;
        canvas.Save();
        int cells;
        try
        {
            canvas.Scale((float)(e.Info.Width / Width), (float)(e.Info.Height / Height));
            cells = currentRenderer.Render(canvas, current, visibleColumns, Items, DataView, AllowRowDragging && (RowMover is not null));
            if ((Items.Count == 0) && (EmptyText is { Length: > 0 } emptyText))
            {
                currentRenderer.DrawEmptyText(canvas, emptyText, current);
            }

            DrawResizeIndicator(canvas, current);
            DrawRowDragIndicator(canvas, current);
        }
        finally
        {
            canvas.Restore();
        }

        base.OnPaintSurface(e);
        FrameRendered?.Invoke(this, new GridFrameEventArgs(Stopwatch.GetElapsedTime(started).TotalMilliseconds, cells, currentRenderer.Measurements - measurements, current.VisibleRows, current.VisibleColumns, current.FrozenColumnCount, current.ScrollX, current.ScrollY));
    }

    //--------------------------------------------------------------------------------
    // Internal
    //--------------------------------------------------------------------------------

    internal bool ActivateCell(GridHit hit, Point point, bool longPress = false)
    {
        if (disposed || !IsEnabled || (hit.CellType == GridCellType.None) || (hit.RowIndex >= Items.Count) || (hit.ColumnIndex >= ArrangedColumns.Count))
        {
            return false;
        }

        var item = (hit.RowIndex >= 0) && (hit.RowIndex < Items.Count) ? Items[hit.RowIndex] : null;
        if ((hit.CellType == GridCellType.Cell) && (item is not null) && ActivateBoolean(hit, item, longPress))
        {
            return true;
        }

        var key = (hit.ColumnIndex >= 0) && (hit.ColumnIndex < ArrangedColumns.Count) ? ArrangedColumns[hit.ColumnIndex].Key : null;
        var generation = inputGeneration;
        var args = new GridCellEventArgs(hit, point, item, key);
        if (longPress)
        {
            CellLongPressed?.Invoke(this, args);
        }
        else
        {
            CellTapped?.Invoke(this, args);
        }

        if (!args.Handled && (generation == inputGeneration))
        {
            var command = longPress ? CellLongPressedCommand : CellTappedCommand;
            if ((command?.CanExecute(args) ?? false) && (generation == inputGeneration) && !args.Handled)
            {
                args.Handled = true;
                command.Execute(args);
            }
        }

        if (!args.Handled && (generation == inputGeneration))
        {
            if (longPress)
            {
                ActivateLongPressDefault(args, generation);
            }
            else if ((hit.CellType == GridCellType.Cell) || (hit.CellType == GridCellType.RowHeader))
            {
                TryToggleSelection(hit.RowIndex, out _);
            }
            else if ((hit.CellType == GridCellType.ColumnHeader) && (args.ColumnKey is { } columnKey))
            {
                SortByColumn(columnKey);
            }
        }

        return true;
    }

    private void ActivateLongPressDefault(GridCellEventArgs args, long generation)
    {
        if ((args.Hit.CellType == GridCellType.ColumnHeader) && AllowColumnConfiguration)
        {
            var request = new GridColumnConfigurationEventArgs(Array.AsReadOnly(columnCatalog), args.ColumnKey, Array.AsReadOnly(columnStates));
            ColumnConfigurationRequested?.Invoke(this, request);
            if (!request.Handled && (generation == inputGeneration) && (ColumnConfigurationCommand is { } command) && command.CanExecute(request) && (generation == inputGeneration) && !request.Handled)
            {
                request.Handled = true;
                command.Execute(request);
            }
        }
        else if ((args.Hit.CellType is GridCellType.Cell or GridCellType.RowHeader) && (SelectionMode == GridSelectionMode.MultipleToggle))
        {
            var select = !IsSelected(args.Hit.RowIndex);
            if (SelectAllCommand is { } command)
            {
                if (command.CanExecute(select) && (generation == inputGeneration))
                {
                    command.Execute(select);
                }
            }
            else if (select)
            {
                SelectAll();
            }
            else
            {
                ClearSelection();
            }
        }
    }

    private void ScrollCore(double x, double y)
    {
        EnsureLayout();
        if (CurrentLayout?.ScrollTo(x, y) ?? false)
        {
            InvalidateCanvas();
        }
    }

    // A request made before the size is known is kept and applied by the first layout
    private bool RequestScroll(Func<GridLayout, bool> scroll)
    {
        RequireUiThread();
        CancelInput();
        EnsureLayout();
        if (CurrentLayout is not { } layout)
        {
            pendingScroll = scroll;
            return true;
        }

        pendingScroll = null;
        if (!scroll(layout))
        {
            return false;
        }

        InvalidateCanvas();
        return true;
    }

    // Rows that cannot be shown are refused before the value is stored; an exception after that would leave the property unusable
    private bool PrepareDataView(IEnumerable? source)
    {
        preparedDataView = null;
        if (BeginChange() && !Equals(source, ItemsSource))
        {
            if (source is not IGridDataView view)
            {
                preparedDataView = new GridDataView<object>(source ?? Array.Empty<object>(), null, false);
            }
            else
            {
                if ((view is IGridDataViewLifetime { CanAccess: false } lifetime) && (NeedsSortOrders(view) || NeedsSelectedKeys(view)))
                {
                    lifetime.RequireAccess();
                }

                if (IsSet(SelectionModeProperty) && !selectionModeFromView)
                {
                    ApplySelectionMode(view, (GridSelectionMode)GetValue(SelectionModeProperty));
                }
            }
        }

        return true;
    }

    private void SetDataSource(IEnumerable? source)
    {
        GridDataView<object>? owned = null;
        IGridDataView replacement;
        if (source is IGridDataView existing)
        {
            replacement = existing;
        }
        else
        {
            owned = preparedDataView ?? new GridDataView<object>(source ?? Array.Empty<object>(), null, false);
            preparedDataView = null;
            owned.SelectionMode = (GridSelectionMode)GetValue(SelectionModeProperty);
            replacement = owned;
            if (Handler is not null)
            {
                owned.Connect();
            }
        }

        UnsubscribeData();
        ownedDataView?.Dispose();
        ownedDataView = owned;
        DataView = replacement;
        lastResetVersion = replacement.ResetVersion;
        PublishSelectionMode();
        if (Handler is not null)
        {
            SubscribeData();
        }

        CurrentLayout = null;
        CancelInput();
        renderer?.ClearCache();
        InvalidateLayout();
        ResetPlatform();
        NotifyDataProperties();
        OnPropertyChanged(nameof(DataView));
        ApplyRequestedSortOrders();
        ApplyRequestedSelectedKeys();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void OnItemsSourceChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.BeginChange())
        {
            grid.SetDataSource((IEnumerable?)newValue);
        }
    }

    private static void OnSelectionModeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.BeginChange() && (grid.DataView is { } view))
        {
            ApplySelectionMode(view, (GridSelectionMode)newValue);
        }
    }

    private static void ApplySelectionMode(IGridDataView view, GridSelectionMode mode)
    {
        if (view.SelectionMode != mode)
        {
            view.SelectionMode = mode;
        }
    }

    private bool PrepareSelectionMode(object? value, string name)
    {
        if ((value is GridSelectionMode mode) && !Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(name, value, "The selection mode is not defined.");
        }

        if (BeginChange() && (DataView is IGridDataViewLifetime lifetime) && (value is GridSelectionMode next) && (DataView.SelectionMode != next))
        {
            lifetime.RequireMutation();
        }

        selectionModeFromView &= applyingSelectionMode;
        return true;
    }

    private static bool ValidateChange(BindableObject bindable, object? value)
    {
        ((ClamGridView)bindable).BeginChange();
        return true;
    }

    private static bool ValidateItems(object? value, string name) =>
        (value is IEnumerable<object?> items) && items.Contains(null) ? throw new ArgumentNullException(name, "The items must not be null.") : true;

    private static void OnEmptyTextChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.BeginChange())
        {
            grid.InvalidateCanvas();
        }
    }

    private void PublishSelectionMode()
    {
        if ((DataView is { } view) && ((GridSelectionMode)GetValue(SelectionModeProperty) != view.SelectionMode))
        {
            selectionModeFromView |= !IsSet(SelectionModeProperty);
            applyingSelectionMode = true;
            try
            {
                SetValueFromRenderer(SelectionModeProperty, view.SelectionMode);
            }
            finally
            {
                applyingSelectionMode = false;
            }
        }
    }

    private void PublishDetachedChanges()
    {
        PublishSelectionMode();
        PublishDetachedSortOrders();
        if (PublishDetachedSelectedKeys())
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SubscribeData()
    {
        if (!dataSubscribed && (DataView is { } view))
        {
            view.Changed += OnDataChanged;
            view.SortRequested += OnSortRequested;
            view.SortChanged += OnSortChanged;
            view.SortFailed += OnSortFailed;
            dataSubscribed = true;
        }
    }

    private void UnsubscribeData()
    {
        if (dataSubscribed && (DataView is { } view))
        {
            view.Changed -= OnDataChanged;
            view.SortRequested -= OnSortRequested;
            view.SortChanged -= OnSortChanged;
            view.SortFailed -= OnSortFailed;
        }

        dataSubscribed = false;
    }

    private void CancelPendingSort()
    {
        if ((DataView is { } view) && (view is not IGridDataViewLifetime { IsDisposed: true }))
        {
            view.CancelPendingSort();
        }
    }

    private void OnDataChanged(object? sender, GridDataChangedEventArgs e)
    {
        RequireUiThread();
        if (e.Kind == GridDataChangeKind.Reset)
        {
            lastResetVersion = DataView?.ResetVersion ?? 0;
            CurrentLayout = null;
            ResetPlatform();
            CancelInput();
        }
        else if (e.Kind != GridDataChangeKind.Selection)
        {
            CancelTargetInput();
        }

        if (e.Kind != GridDataChangeKind.Selection)
        {
            renderer?.ClearCache();
            InvalidateLayout();
        }

        PublishSelectionMode();
        NotifyDataProperties();
        InvalidateCanvas();
        if (e.SelectionChanged)
        {
            PublishSelectedKeys();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void NotifyDataProperties()
    {
        OnPropertyChanged(nameof(RowCount));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedItems));
        OnPropertyChanged(nameof(SelectionMode));
    }

    private void OnSortRequested(object? sender, GridSortRequestedEventArgs e) => SortRequested?.Invoke(this, e);

    private void OnSortChanged(object? sender, EventArgs e)
    {
        PublishSortOrders();
        SortChanged?.Invoke(this, e);
    }

    private void OnSortFailed(object? sender, GridSortFailedEventArgs e) => SortFailed?.Invoke(this, e);

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        CancelInput();
        InvalidateLayout();
    }

    private void OnUnloaded(object? sender, EventArgs e) => CancelInput(true);

    private void InvalidateCanvas()
    {
        if (Handler?.PlatformView is not null)
        {
            InvalidateSurface();
        }
    }

    private void InvalidateLayout()
    {
        layoutDirty = true;
        InvalidateCanvas();
    }

    private void EnsureLayout()
    {
        if (disposed || (Width <= 0) || (Height <= 0) || (!layoutDirty && (CurrentLayout is not null)))
        {
            return;
        }

        renderer ??= new GridRenderer(EffectiveStyle);
        var rowHeader = EffectiveStyle.RowHeadersVisible ? EffectiveStyle.RowHeaderWidth : 0;
        var widths = renderer.MeasureColumns(ArrangedColumns, Items, Math.Max(0, Width - rowHeader), AutoMeasureRowLimit, DataView);
        if ((resizeColumn >= 0) && (resizeColumn < widths.Length))
        {
            widths[resizeColumn] = previewWidth;
        }

        var replacement = new GridLayout(widths, Items.Count, EffectiveStyle.RowHeight ?? renderer.GetAutoHeight(CellLineCount), EffectiveStyle.ColumnHeadersVisible ? EffectiveStyle.HeaderHeight ?? renderer.GetAutoHeight(HeaderLineCount) : 0, rowHeader, Width, Height, Math.Clamp(FrozenColumnCount, 0, widths.Length));
        replacement.ScrollTo(ScrollX, ScrollY);
        CurrentLayout = replacement;
        layoutDirty = columnsDirty;
        if (pendingScroll is { } pending)
        {
            pendingScroll = null;
            pending(replacement);
        }
    }

    internal bool BeginChange()
    {
        if (disposed)
        {
            return false;
        }

        RequireUiThread();
        return true;
    }

    private void RequireUiThread()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (Dispatcher.IsDispatchRequired)
        {
            throw new InvalidOperationException("Grid mutations must run on the UI thread.");
        }
    }
}
