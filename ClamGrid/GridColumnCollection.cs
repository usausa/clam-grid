namespace ClamGrid;

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

public sealed class GridColumnCollection : Collection<GridColumn>
{
    private readonly WeakReference<GridColumnCollection> reference;
    private bool watching = true;

    public event EventHandler? Changed;

    internal ClamGridView? Owner { get; set; }

    public GridColumnCollection()
    {
        reference = new WeakReference<GridColumnCollection>(this);
    }

    public void ReplaceAll(IEnumerable<GridColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        var replacement = columns.ToArray();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var column in replacement)
        {
            ArgumentNullException.ThrowIfNull(column);
            ArgumentException.ThrowIfNullOrWhiteSpace(column.Key, nameof(columns));
            if (!keys.Add(column.Key))
            {
                throw new ArgumentException("Column keys must be unique.", nameof(columns));
            }
        }

        UnwatchAll();
        Items.Clear();
        foreach (var column in replacement)
        {
            Items.Add(column);
            Watch(column);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void StartWatching()
    {
        watching = true;
        foreach (var column in this)
        {
            Watch(column);
        }
    }

    internal void StopWatching()
    {
        UnwatchAll();
        watching = false;
    }

    internal void ValidateKeys()
    {
        for (var i = 0; i < Count; i++)
        {
            ValidateKey(this[i].Key, i, nameof(GridColumn.Key));
        }
    }

    internal void ValidateKeyChange(GridColumn column, string? key)
    {
        Owner?.BeginChange();
        ValidateKey(key, IndexOf(column), nameof(GridColumn.Key));
        Owner?.ValidateValueAccessor(column, key);
    }

    protected override void InsertItem(int index, GridColumn item)
    {
        Validate(item, -1);
        base.InsertItem(index, item);
        Watch(item);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    protected override void SetItem(int index, GridColumn item)
    {
        Validate(item, index);
        Unwatch(this[index]);
        base.SetItem(index, item);
        Watch(item);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    protected override void RemoveItem(int index)
    {
        Unwatch(this[index]);
        base.RemoveItem(index);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    protected override void ClearItems()
    {
        UnwatchAll();
        base.ClearItems();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Watch(GridColumn column)
    {
        if (watching)
        {
            column.AddCollection(reference);
        }
    }

    private void Unwatch(GridColumn column) => column.RemoveCollection(reference);

    private void UnwatchAll()
    {
        foreach (var column in this)
        {
            Unwatch(column);
        }
    }

    private void Validate(GridColumn item, int replacedIndex)
    {
        ArgumentNullException.ThrowIfNull(item);
        ValidateKey(item.Key, replacedIndex, nameof(item));
    }

    private void ValidateKey([NotNull] string? key, int replacedIndex, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, name);
        for (var i = 0; i < Count; i++)
        {
            if ((i != replacedIndex) && String.Equals(this[i].Key, key, StringComparison.Ordinal))
            {
                throw new ArgumentException("Column keys must be unique.", name);
            }
        }
    }
}
