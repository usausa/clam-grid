namespace ClamGrid;

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

public sealed class GridDataView<T> : IReadOnlyList<T>, IGridDataView, INotifyCollectionChanged, IDisposable, IGridDataViewLifetime
    where T : class
{
    private readonly int ownerThread = Environment.CurrentManagedThreadId;
    private readonly Func<T, object?>? keySelector;
    private readonly Dictionary<string, Func<T, T, bool, int>> comparers = [with(StringComparer.Ordinal)];
    private readonly HashSet<INotifyPropertyChanged> observedItems = [with(ReferenceEqualityComparer.Instance)];
    private readonly HashSet<object> selected;
    private Dictionary<T, object> keysByItem = [with(ReferenceEqualityComparer.Instance)];
    private IEnumerable source;
    // Every source row in display order, rows hidden by the filter included
    private T[] allRows = [];
    private T[] items = [];
    private object[] keys = [];
    private Dictionary<object, int> indices;
    private HashSet<GridRepeatedRow> repeatedRows = [];
    private GridSortCallback<T>? sortCallback;
    private HashSet<string> callbackKeys = [with(StringComparer.Ordinal)];
    private bool connected;
    private bool disposed;
    private bool sorting;
    private bool synchronizing;
    private bool publishing;
    private GridDataChangeKind? pendingChange;
    private T? pendingItem;
    private bool pendingReset;
    private bool sourcePending;
    private bool rebuildPending;
    private (Func<T, T, bool, int> Comparison, bool Descending)[]? rowComparisons;

    public event PropertyChangedEventHandler? PropertyChanged;

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public event EventHandler<GridDataChangedEventArgs>? Changed;

    public event EventHandler? SelectionChanged;

    public event EventHandler<GridSortRequestedEventArgs>? SortRequested;

    public event EventHandler? SortChanged;

    public event EventHandler<GridSortFailedEventArgs>? SortFailed;

    public int Count => items.Length;

    // Rows in the source before the filter is applied
    public int SourceCount => allRows.Length;

    public T this[int index] => items[index];

    public IReadOnlyList<object> Items { get; private set; } = Array.Empty<object>();

    public IEqualityComparer<object> RowKeyComparer { get; }

    public long Version { get; private set; }

    public long ResetVersion { get; private set; }

    public int SelectedCount => selected.Count;

    public IReadOnlyList<object> SelectedItems => Array.AsReadOnly(items.Where((_, index) => selected.Contains(keys[index])).Cast<object>().ToArray());

    public IReadOnlyList<object> SelectedKeys => Array.AsReadOnly(keys.Where(selected.Contains).ToArray());

    public IReadOnlyList<GridSortOrder> SortOrders { get; private set; } = Array.Empty<GridSortOrder>();

    bool IGridDataViewLifetime.IsDisposed => disposed;

    bool IGridDataViewLifetime.CanAccess => !disposed && (Environment.CurrentManagedThreadId == ownerThread);

    public GridSelectionMode SelectionMode
    {
        get;
        set
        {
            RequireMutation();
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            if (field == value)
            {
                return;
            }

            field = value;
            var next = keys.Where(selected.Contains).Take(value == GridSelectionMode.None ? 0 : value == GridSelectionMode.SingleToggle ? 1 : Count);
            ApplySelection(new HashSet<object>(next, RowKeyComparer), true);
        }
    }

    // Rows the predicate rejects are hidden and lose their selection; it runs again on every source change, and for the changed row on a row change
    public Func<T, bool>? Filter
    {
        get;
        set
        {
            RequireMutation();
            var previous = field;
            field = value;
            Version++;
            var version = Version;
            try
            {
                Synchronize(GridDataChangeKind.Filter);
            }
            catch when (Version == version)
            {
                // Nothing was committed, so the previous filter stays in effect
                field = previous;
                throw;
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Filter)));
        }
    }

    public GridDataView(IEnumerable source, Func<T, object?>? keySelector = null)
        : this(source, keySelector, true)
    {
    }

    internal GridDataView(IEnumerable source, Func<T, object?>? keySelector, bool connect)
    {
        ArgumentNullException.ThrowIfNull(source);
        this.source = source;
        this.keySelector = keySelector;
        RowKeyComparer = keySelector is null ? ReferenceEqualityComparer.Instance : EqualityComparer<object>.Default;
        indices = [with(RowKeyComparer)];
        selected = [with(RowKeyComparer)];
        SelectionMode = GridSelectionMode.MultipleToggle;
        Synchronize(GridDataChangeKind.Reset);
        if (connect)
        {
            Connect();
        }
    }

    //--------------------------------------------------------------------------------
    // Selection
    //--------------------------------------------------------------------------------

    public object GetRowKey(int rowIndex) => keys[rowIndex];

    public int IndexOfKey(object key) => indices.GetValueOrDefault(ResolveKey(key), -1);

    public bool IsSelected(int rowIndex) => (rowIndex >= 0) && (rowIndex < Count) && selected.Contains(keys[rowIndex]);

    public bool SetSelected(int rowIndex, bool value)
    {
        RequireMutation();
        if ((rowIndex < 0) || (rowIndex >= Count) || ((SelectionMode == GridSelectionMode.None) && value))
        {
            return false;
        }

        var next = new HashSet<object>(selected, RowKeyComparer);
        if (value)
        {
            if (SelectionMode == GridSelectionMode.SingleToggle)
            {
                next.Clear();
            }

            next.Add(keys[rowIndex]);
        }
        else
        {
            next.Remove(keys[rowIndex]);
        }

        ApplySelection(next);
        return true;
    }

    public bool TryToggleSelection(int rowIndex, out bool isSelected)
    {
        isSelected = false;
        if ((SelectionMode == GridSelectionMode.None) || !SetSelected(rowIndex, !IsSelected(rowIndex)))
        {
            return false;
        }

        isSelected = IsSelected(rowIndex);
        return true;
    }

    public bool SetSelectedKeys(IEnumerable<object> rowKeys)
    {
        RequireAccess();
        ArgumentNullException.ThrowIfNull(rowKeys);
        if (sorting || synchronizing || publishing)
        {
            return false;
        }

        var requested = new HashSet<object>(RowKeyComparer);
        foreach (var key in rowKeys)
        {
            ArgumentNullException.ThrowIfNull(key);
            requested.Add(ResolveKey(key));
        }

        var next = new HashSet<object>(RowKeyComparer);
        if (SelectionMode != GridSelectionMode.None)
        {
            foreach (var key in keys.Where(requested.Contains))
            {
                next.Add(key);
                if (SelectionMode == GridSelectionMode.SingleToggle)
                {
                    break;
                }
            }
        }

        ApplySelection(next);
        return true;
    }

    public void SelectAll() => UpdateSelection(static _ => true);

    public void ClearSelection() => UpdateSelection(static _ => false);

    public void UpdateSelection(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        RequireMutation();
        var version = Version;
        var snapshotItems = items;
        var snapshotKeys = keys;
        var next = new HashSet<object>(RowKeyComparer);
        if (SelectionMode != GridSelectionMode.None)
        {
            for (var i = 0; i < snapshotItems.Length; i++)
            {
                if (predicate(snapshotItems[i]))
                {
                    next.Add(snapshotKeys[i]);
                    if (SelectionMode == GridSelectionMode.SingleToggle)
                    {
                        break;
                    }
                }
            }
        }

        if (version != Version)
        {
            throw new InvalidOperationException("Selection predicates must not mutate the source.");
        }

        ApplySelection(next);
    }

    //--------------------------------------------------------------------------------
    // Sort
    //--------------------------------------------------------------------------------

    public void RegisterComparer(string key, Func<T, T, bool, int> comparison)
    {
        RequireMutation();
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(comparison);
        comparers[key] = comparison;
        rowComparisons = null;
        Version++;
    }

    public void RegisterSort<TValue>(string key, Func<T, TValue> selector, IComparer<TValue>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(selector);
        comparer ??= Comparer<TValue>.Default;
        RegisterComparer(key, (left, right, descending) => descending ? comparer.Compare(selector(right), selector(left)) : comparer.Compare(selector(left), selector(right)));
    }

    // Delegates sorting for the given keys (hidden ones included) to the callback from the next sort or data sync
    public void SetSortCallback(IEnumerable<string> sortKeys, GridSortCallback<T> callback)
    {
        RequireMutation();
        ArgumentNullException.ThrowIfNull(sortKeys);
        ArgumentNullException.ThrowIfNull(callback);
        var nextKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in sortKeys)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            nextKeys.Add(key);
        }

        if (SortOrders.Any(order => !nextKeys.Contains(order.Key)))
        {
            throw new ArgumentException("The callback must support all active sort keys. Clear sort orders before changing supported keys.", nameof(sortKeys));
        }

        callbackKeys = nextKeys;
        sortCallback = callback;
        Version++;
    }

    // Returns to the standard sort with the registered comparers, which must cover every current sort key
    public void ClearSortCallback()
    {
        RequireMutation();
        if (sortCallback is null)
        {
            return;
        }

        if (SortOrders.Any(order => !comparers.ContainsKey(order.Key)))
        {
            throw new InvalidOperationException("Register comparers for all active keys or clear sort orders before returning to the default sort.");
        }

        sortCallback = null;
        callbackKeys.Clear();
        Version++;
    }

    public bool CanSort(string key) => sortCallback is null ? comparers.ContainsKey(key) : callbackKeys.Contains(key);

    public GridSortResult SortBy(string key)
    {
        RequireAccess();
        if (!CanSort(key))
        {
            return new GridSortResult(GridSortStatus.Rejected, Array.AsReadOnly([key]));
        }

        return SortBy(key, GridSortCycle.AscendingDescending);
    }

    // Repeated sorts on the primary key follow the cycle; any other key becomes the primary key in the first direction
    public GridSortResult SortBy(string key, GridSortCycle cycle)
    {
        RequireAccess();
        if (!CanSort(key))
        {
            return new GridSortResult(GridSortStatus.Rejected, Array.AsReadOnly([key]));
        }

        var first = cycle is GridSortCycle.DescendingAscending or GridSortCycle.DescendingAscendingNone;
        var rest = SortOrders.Where(order => order.Key != key);
        var primary = (SortOrders.Count > 0) && (SortOrders[0].Key == key) ? SortOrders[0] : null;
        if (primary is null)
        {
            return RestoreSortOrders(rest.Prepend(new GridSortOrder(key, first)));
        }

        if (primary.Descending == first)
        {
            return RestoreSortOrders(rest.Prepend(new GridSortOrder(key, !first)));
        }

        var clears = cycle is GridSortCycle.AscendingDescendingNone or GridSortCycle.DescendingAscendingNone;
        return RestoreSortOrders(clears ? rest : rest.Prepend(new GridSortOrder(key, first)));
    }

    public GridSortResult RestoreSortOrders(IEnumerable<GridSortOrder> orders)
    {
        RequireAccess();
        ArgumentNullException.ThrowIfNull(orders);
        if (sorting || synchronizing || publishing)
        {
            return new GridSortResult(GridSortStatus.Rejected, Array.Empty<string>());
        }

        var known = new List<GridSortOrder>();
        var ignored = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var order in orders)
        {
            ArgumentNullException.ThrowIfNull(order);
            if (seen.Add(order.Key))
            {
                if (CanSort(order.Key))
                {
                    known.Add(order);
                }
                else
                {
                    ignored.Add(order.Key);
                }
            }
        }

        var nextOrders = Array.AsReadOnly(known.ToArray());
        var ignoredKeys = Array.AsReadOnly(ignored.ToArray());
        sorting = true;
        var version = Version;
        try
        {
            var request = new GridSortRequestedEventArgs(nextOrders);
            SortRequested?.Invoke(this, request);
            if (request.Cancel)
            {
                return new GridSortResult(GridSortStatus.Canceled, ignoredKeys);
            }

            if (version != Version)
            {
                return new GridSortResult(GridSortStatus.Superseded, ignoredKeys);
            }

            T[] ordered;
            var readsSource = sourcePending || (nextOrders.Count == 0);
            try
            {
                // Clearing the sort reads the source again to restore its order
                ordered = SortItems(readsSource ? SnapshotSource() : allRows, nextOrders);
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                SortFailed?.Invoke(this, new GridSortFailedEventArgs(error));
                return new GridSortResult(GridSortStatus.Failed, ignoredKeys, error);
            }

            var replacement = ApplyFilter(ordered);
            if (version != Version)
            {
                return new GridSortResult(GridSortStatus.Superseded, ignoredKeys);
            }

            sourcePending &= !readsSource;
            Commit(ordered, replacement, GridDataChangeKind.Sort, nextOrders);
            return new GridSortResult(GridSortStatus.Applied, ignoredKeys);
        }
        finally
        {
            sorting = false;
            DrainChanges();
        }
    }

    public void CancelPendingSort()
    {
        RequireAccess();
        Version++;
    }

    //--------------------------------------------------------------------------------
    // Source
    //--------------------------------------------------------------------------------

    public void Refresh()
    {
        RequireMutation();
        Version++;
        Synchronize(GridDataChangeKind.Refresh);
    }

    public void SetSource(IEnumerable value)
    {
        RequireMutation();
        ArgumentNullException.ThrowIfNull(value);
        var previous = source;
        ReplaceSource(value);
        Version++;
        var version = Version;
        try
        {
            Synchronize(GridDataChangeKind.Reset);
        }
        catch when (Version == version)
        {
            ReplaceSource(previous);
            throw;
        }
    }

    public void Suspend()
    {
        RequireAccess();
        Version++;
        Disconnect();
    }

    public void Resume()
    {
        RequireMutation();
        if (connected)
        {
            return;
        }

        // Notifications may have been missed while disconnected, including Reset
        ObserveSource();
        connected = true;
        try
        {
            if (!Synchronize(GridDataChangeKind.Reset) && connected)
            {
                ObserveItems();
            }
        }
        catch
        {
            Disconnect();
            throw;
        }
    }

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Dispose()
    {
        if (!disposed)
        {
            RequireAccess();
            Disconnect();
            disposed = true;
            Version++;
        }
    }

    //--------------------------------------------------------------------------------
    // Internal
    //--------------------------------------------------------------------------------

    private static T[] Snapshot(IEnumerable value)
    {
        var result = new List<T>();
        foreach (var item in value)
        {
            if ((item is not T typed) || item.GetType().IsValueType)
            {
                throw new ArgumentException("Rows must be non-null instances of the declared reference type.", nameof(value));
            }

            result.Add(typed);
        }

        return result.ToArray();
    }

    private T[] SnapshotSource() => Snapshot(source);

    private T[] ApplyFilter(T[] rows) => Filter is { } filter ? rows.Where(filter).ToArray() : rows;

    private object ResolveKey(object key) => (key is GridRepeatedRow row) && repeatedRows.TryGetValue(row, out var current) ? current : key;

    private object[] ValidateKeys(T[] rows)
    {
        if (keySelector is null)
        {
            return [];
        }

        var result = new object[rows.Length];
        var seen = new HashSet<object>(RowKeyComparer);
        for (var i = 0; i < rows.Length; i++)
        {
            var key = keySelector(rows[i]);
            if ((key is null) || !seen.Add(key))
            {
                throw new ArgumentException("Row keys must be non-null and unique.");
            }

            if (keysByItem.TryGetValue(rows[i], out var previous) && !RowKeyComparer.Equals(previous, key))
            {
                throw new InvalidOperationException("Row keys are immutable. Replace the row object when its identity changes.");
            }

            result[i] = key;
        }

        return result;
    }

    private T[] SortItems(T[] rows, IReadOnlyList<GridSortOrder> orders)
    {
        ValidateKeys(rows);
        if (orders.Count == 0)
        {
            return rows;
        }

        if (sortCallback is { } callback)
        {
            return SortWithCallback(rows, orders, callback);
        }

        var comparisons = CreateComparisons(orders);
        var positions = Enumerable.Range(0, rows.Length).ToArray();
        Array.Sort(positions, (left, right) =>
        {
            foreach (var entry in comparisons)
            {
                var result = entry.Comparison(rows[left], rows[right], entry.Descending);
                if (result != 0)
                {
                    return result;
                }
            }

            return left.CompareTo(right);
        });
        return positions.Select(index => rows[index]).ToArray();
    }

    private (Func<T, T, bool, int> Comparison, bool Descending)[] CreateComparisons(IEnumerable<GridSortOrder> orders) =>
        orders.Select(order => (comparers[order.Key], order.Descending)).ToArray();

#pragma warning disable CA1031
    private static T[] SortWithCallback(T[] rows, IReadOnlyList<GridSortOrder> orders, GridSortCallback<T> callback)
    {
        try
        {
            var remaining = new HashSet<T>(rows, ReferenceEqualityComparer.Instance);
            var repeats = remaining.Count == rows.Length ? null : CountRepeats(rows);
            var result = new T[rows.Length];
            var input = Array.AsReadOnly(rows.ToArray());
            var output = callback(input, orders) ?? throw new InvalidOperationException("Sort callbacks must return a sequence.");
            var index = 0;
            foreach (var row in output)
            {
                if ((index >= result.Length) || (!remaining.Remove(row) && !TakeRepeat(repeats, row)))
                {
                    throw new InvalidOperationException("Sort callbacks must return each input row exactly once, without replacements or extra rows.");
                }

                result[index++] = row;
            }

            if (index != rows.Length)
            {
                throw new InvalidOperationException("Sort callbacks must not omit input rows.");
            }

            return result;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Like an Array.Sort comparer, user exceptions are forwarded to the common failure notification
            throw new InvalidOperationException("The sort callback failed or returned an invalid row sequence.", error);
        }
    }
#pragma warning restore CA1031

    private static Dictionary<T, int> CountRepeats(ReadOnlySpan<T> rows)
    {
        var seen = new HashSet<T>(ReferenceEqualityComparer.Instance);
        var repeats = new Dictionary<T, int>(ReferenceEqualityComparer.Instance);
        foreach (var row in rows)
        {
            if (!seen.Add(row))
            {
                repeats[row] = repeats.GetValueOrDefault(row) + 1;
            }
        }

        return repeats;
    }

    private static bool TakeRepeat(Dictionary<T, int>? repeats, T row)
    {
        if ((repeats is null) || !repeats.TryGetValue(row, out var count) || (count == 0))
        {
            return false;
        }

        repeats[row] = count - 1;
        return true;
    }

    private void ApplySelection(HashSet<object> next, bool modeChanged = false)
    {
        var changed = !selected.SetEquals(next);
        selected.Clear();
        selected.UnionWith(next);
        if (changed || modeChanged)
        {
            Publish(new GridDataChangedEventArgs(GridDataChangeKind.Selection, false, changed));
        }
    }

    private bool Synchronize(GridDataChangeKind kind)
    {
        synchronizing = true;
        var committed = false;
        try
        {
            var version = Version;
            // Row and filter changes reuse the rows in display order, so ties of the previous sort keep their order
            var ordered = allRows;
            var readsSource = kind is not (GridDataChangeKind.Item or GridDataChangeKind.Filter);
            var sorted = false;
            if (sourcePending && !readsSource)
            {
                sorted = TrySortPendingSource(ref ordered);
                readsSource = sorted;
            }

            if (!sorted)
            {
                ordered = readsSource ? SnapshotSource() : allRows;
                ValidateKeys(ordered);
                sorted = (kind == GridDataChangeKind.Filter) || TrySort(ref ordered);
            }

            if (sorted)
            {
                var replacement = ApplyFilter(ordered);
                if (version == Version)
                {
                    sourcePending &= !readsSource;
                    Commit(ordered, replacement, kind);
                    committed = true;
                }
            }

            if (readsSource && !committed)
            {
                KeepSourceChange(kind);
            }
        }
        finally
        {
            synchronizing = false;
            rebuildPending |= !committed;
        }

        DrainChanges();
        return committed;
    }

    // Preserve the last committed view until a valid Refresh succeeds
    private bool TrySort(ref T[] rows)
    {
        if (SortOrders.Count == 0)
        {
            return true;
        }

        try
        {
            rows = SortItems(rows, SortOrders);
            return true;
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException)
        {
            SortFailed?.Invoke(this, new GridSortFailedEventArgs(error));
            return false;
        }
    }

    private bool TrySortPendingSource(ref T[] rows)
    {
        try
        {
            var snapshot = SnapshotSource();
            ValidateKeys(snapshot);
            rows = SortItems(snapshot, SortOrders);
            return true;
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private void KeepSourceChange(GridDataChangeKind kind)
    {
        sourcePending = true;
        if (pendingChange is { } pending)
        {
            pendingChange = pending == GridDataChangeKind.Item ? kind : pending;
            pendingReset |= kind == GridDataChangeKind.Reset;
        }
    }

    // Ordered holds every row in display order and replacement the rows the filter keeps
    private void Commit(T[] ordered, T[] replacement, GridDataChangeKind kind, IReadOnlyList<GridSortOrder>? orders = null)
    {
        var nextIndices = new Dictionary<object, int>(replacement.Length, RowKeyComparer);
        var nextKeys = keySelector is null ? CreateReferenceKeys(replacement, nextIndices) : CreateSelectorKeys(ordered, replacement, nextIndices);
        var keep = new HashSet<object>(RowKeyComparer);
        foreach (var key in nextKeys)
        {
            if (selected.Contains(key))
            {
                keep.Add(key);
            }
        }

        var orderChanged = !items.SequenceEqual(replacement, ReferenceEqualityComparer.Instance);
        var selectionChanged = !selected.SetEquals(keep);
        allRows = ordered;
        items = replacement;
        Items = Array.AsReadOnly(replacement);
        keys = nextKeys;
        indices = nextIndices;
        rebuildPending = false;
        selected.Clear();
        selected.UnionWith(keep);
        if (orders is not null)
        {
            SortOrders = orders;
            rowComparisons = null;
        }

        Version++;
        if (kind == GridDataChangeKind.Reset)
        {
            ResetVersion = Version;
        }

        if (connected)
        {
            ObserveItems();
        }

        Publish(new GridDataChangedEventArgs(kind, orderChanged, selectionChanged));
    }

    private object[] CreateSelectorKeys(T[] ordered, T[] replacement, Dictionary<object, int> nextIndices)
    {
        var orderedKeys = ValidateKeys(ordered);
        var nextKeysByItem = new Dictionary<T, object>(ordered.Length, ReferenceEqualityComparer.Instance);
        for (var i = 0; i < ordered.Length; i++)
        {
            nextKeysByItem.Add(ordered[i], orderedKeys[i]);
        }

        var result = new object[replacement.Length];
        for (var i = 0; i < replacement.Length; i++)
        {
            var key = nextKeysByItem[replacement[i]];
            result[i] = key;
            nextIndices.Add(key, i);
        }

        keysByItem = nextKeysByItem;
        return result;
    }

    private object[] CreateReferenceKeys(T[] rows, Dictionary<object, int> nextIndices)
    {
        var result = new object[rows.Length];
        var nextRepeatedRows = new HashSet<GridRepeatedRow>();
        Dictionary<T, int>? numbers = null;
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (nextIndices.TryAdd(row, i))
            {
                result[i] = row;
                continue;
            }

            numbers ??= [with(ReferenceEqualityComparer.Instance)];
            var number = numbers.GetValueOrDefault(row, 1) + 1;
            numbers[row] = number;
            var key = new GridRepeatedRow(row, number);
            if (repeatedRows.TryGetValue(key, out var current))
            {
                key = current;
            }

            nextRepeatedRows.Add(key);
            nextIndices.Add(key, i);
            result[i] = key;
        }

        repeatedRows = nextRepeatedRows;
        return result;
    }

    private void Publish(GridDataChangedEventArgs args)
    {
        publishing = true;
        try
        {
            // All state is committed before any notification can inspect it
            Changed?.Invoke(this, args);
            if (args.Kind != GridDataChangeKind.Selection)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SourceCount)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Items)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
                if (args.OrderChanged || (args.Kind == GridDataChangeKind.Reset))
                {
                    CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
                }
            }

            if (args.SelectionChanged || args.OrderChanged)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedCount)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedItems)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedKeys)));
            }

            if (args.SelectionChanged)
            {
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }

            if (args.Kind == GridDataChangeKind.Selection)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionMode)));
            }

            if (args.Kind == GridDataChangeKind.Sort)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SortOrders)));
                SortChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            publishing = false;
        }

        DrainChanges();
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RequireAccess();
        Version++;
        pendingReset |= e.Action == NotifyCollectionChangedAction.Reset;
        pendingChange = e.Action switch
        {
            NotifyCollectionChangedAction.Add => GridDataChangeKind.Add,
            NotifyCollectionChangedAction.Remove => GridDataChangeKind.Remove,
            NotifyCollectionChangedAction.Move => GridDataChangeKind.Move,
            NotifyCollectionChangedAction.Replace => GridDataChangeKind.Replace,
            _ => GridDataChangeKind.Reset
        };

        DrainChanges();
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        RequireAccess();
        Version++;
        pendingItem = pendingChange is null ? sender as T : null;
        pendingChange ??= GridDataChangeKind.Item;
        DrainChanges();
    }

    private void DrainChanges()
    {
        if (sorting || synchronizing || publishing || disposed)
        {
            return;
        }

        if (pendingChange is { } kind)
        {
            var reset = pendingReset;
            var item = kind == GridDataChangeKind.Item ? pendingItem : null;
            pendingChange = null;
            pendingItem = null;
            pendingReset = false;
            if ((item is null) || !TryUpdateItem(item))
            {
                Synchronize(reset ? GridDataChangeKind.Reset : kind);
            }
        }
    }

    private bool TryUpdateItem(T item)
    {
        if (sourcePending || rebuildPending || (repeatedRows.Count > 0) || ((sortCallback is not null) && (SortOrders.Count > 0)) || !TryFindPlace(item, out var row, out var shown))
        {
            return false;
        }

        var filtered = !ReferenceEquals(allRows, items);
        allRows = MoveItem(allRows, row);
        items = filtered ? MoveItem(items, shown) : allRows;
        if (shown.From != shown.To)
        {
            Items = Array.AsReadOnly(items);
            keys = MoveItem(keys, shown);
            for (var i = Math.Min(shown.From, shown.To); i <= Math.Max(shown.From, shown.To); i++)
            {
                indices[keys[i]] = i;
            }
        }

        Version++;
        Publish(new GridDataChangedEventArgs(GridDataChangeKind.Item, shown.From != shown.To, false));
        return true;
    }

    private bool TryFindPlace(T item, out (int From, int To) row, out (int From, int To) shown)
    {
        row = default;
        shown = default;
        synchronizing = true;
        try
        {
            var version = Version;
            var key = keySelector is null ? item : keysByItem.GetValueOrDefault(item);
            if ((key is null) || ((keySelector is not null) && !RowKeyComparer.Equals(key, keySelector(item))))
            {
                return false;
            }

            var index = indices.GetValueOrDefault(key, -1);
            if ((Filter is { } filter) && (filter(item) != (index >= 0)))
            {
                return false;
            }

            if (SortOrders.Count == 0)
            {
                shown = (index, index);
                row = shown;
                return version == Version;
            }

            var filtered = !ReferenceEquals(allRows, items);
            var position = filtered ? Array.FindIndex(allRows, x => ReferenceEquals(x, item)) : index;
            if (filtered && (keySelector is null) && (Array.FindLastIndex(allRows, x => ReferenceEquals(x, item)) != position))
            {
                return false;
            }

            rowComparisons ??= CreateComparisons(SortOrders);
            var above = new RowComparer(rowComparisons, -1);
            if (!AreOtherRowsOrdered(position, above))
            {
                return false;
            }

            var below = new RowComparer(rowComparisons, 1);
            shown = (index, FindPlace(items, index, above, below));
            row = filtered ? (position, FindPlace(allRows, position, above, below)) : shown;
            return version == Version;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        finally
        {
            synchronizing = false;
        }
    }

    private bool AreOtherRowsOrdered(int index, RowComparer above)
    {
        var previous = index == 0 ? 1 : 0;
        for (var i = previous + 1; i < allRows.Length; i++)
        {
            if (i == index)
            {
                continue;
            }

            if (~Array.BinarySearch(allRows, previous, 1, allRows[i], above) == previous)
            {
                return false;
            }

            previous = i;
        }

        return true;
    }

    private static int FindPlace(T[] rows, int index, RowComparer above, RowComparer below)
    {
        if (index < 0)
        {
            return index;
        }

        var row = rows[index];
        if ((index > 0) && (~Array.BinarySearch(rows, index - 1, 1, row, above) < index))
        {
            return ~Array.BinarySearch(rows, 0, index - 1, row, above);
        }

        return ~Array.BinarySearch(rows, index + 1, rows.Length - index - 1, row, below) - 1;
    }

    private static TItem[] MoveItem<TItem>(TItem[] source, (int From, int To) place)
    {
        var (from, to) = place;
        if (from == to)
        {
            return source;
        }

        var result = new TItem[source.Length];
        source.CopyTo(result, 0);
        if (from < to)
        {
            Array.Copy(source, from + 1, result, from, to - from);
        }
        else
        {
            Array.Copy(source, to, result, to + 1, from - to);
        }

        result[to] = source[from];
        return result;
    }

    internal void Connect()
    {
        ObserveSource();
        connected = true;
        ObserveItems();
    }

    private void ObserveSource()
    {
        if (source is INotifyCollectionChanged notifier)
        {
            notifier.CollectionChanged += OnSourceChanged;
        }
    }

    private void ReplaceSource(IEnumerable value)
    {
        if (connected && (source is INotifyCollectionChanged notifier))
        {
            notifier.CollectionChanged -= OnSourceChanged;
        }

        source = value;
        if (connected)
        {
            ObserveSource();
        }
    }

    // Hidden rows are observed too, so a change can bring them back through the filter
    private void ObserveItems()
    {
        var current = new HashSet<INotifyPropertyChanged>(allRows.OfType<INotifyPropertyChanged>(), ReferenceEqualityComparer.Instance);
        foreach (var item in observedItems.Where(item => !current.Contains(item)).ToArray())
        {
            item.PropertyChanged -= OnItemChanged;
            observedItems.Remove(item);
        }

        foreach (var item in current)
        {
            if (observedItems.Add(item))
            {
                item.PropertyChanged += OnItemChanged;
            }
        }
    }

    private void Disconnect()
    {
        if (connected && (source is INotifyCollectionChanged notifier))
        {
            notifier.CollectionChanged -= OnSourceChanged;
        }

        foreach (var item in observedItems)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        observedItems.Clear();
        connected = false;
    }

    void IGridDataViewLifetime.RequireMutation() => RequireMutation();

    private void RequireMutation()
    {
        RequireAccess();
        if (publishing || sorting || synchronizing)
        {
            throw new InvalidOperationException("Reentrant view mutations are not supported; defer them until the notification returns.");
        }
    }

    void IGridDataViewLifetime.RequireAccess() => RequireAccess();

    private void RequireAccess()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (Environment.CurrentManagedThreadId != ownerThread)
        {
            throw new InvalidOperationException("Use the thread that created the data view; dispatch background results to that thread.");
        }
    }

    private sealed class RowComparer((Func<T, T, bool, int> Comparison, bool Descending)[] comparisons, int tie) : IComparer<T>
    {
        public int Compare(T? x, T? y)
        {
            foreach (var entry in comparisons.AsSpan())
            {
                var result = entry.Comparison(x!, y!, entry.Descending);
                if (result != 0)
                {
                    return result;
                }
            }

            return tie;
        }
    }
}
