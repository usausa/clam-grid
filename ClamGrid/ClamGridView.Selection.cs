namespace ClamGrid;

using System.Diagnostics.CodeAnalysis;

public partial class ClamGridView
{
    public static readonly BindableProperty SelectedKeysProperty = BindableProperty.Create(nameof(SelectedKeys), typeof(IReadOnlyList<object>), typeof(ClamGridView), defaultBindingMode: BindingMode.TwoWay, validateValue: static (bindable, value) => ValidateItems(value, nameof(SelectedKeys)) && ((ClamGridView)bindable).PrepareSelectedKeys(value), propertyChanged: OnSelectedKeysChanged);

    private object[]? requestedSelectedKeys;
    private bool selectedKeysPending;
    private bool applyingSelectedKeys;

    [AllowNull]
    public IReadOnlyList<object> SelectedKeys
    {
        get => (IReadOnlyList<object>?)GetValue(SelectedKeysProperty) ?? DataView?.SelectedKeys ?? Array.Empty<object>();
        set => SetValue(SelectedKeysProperty, value);
    }

    private bool PrepareSelectedKeys(object? value)
    {
        if (BeginChange() && (DataView is IGridDataViewLifetime { CanAccess: false } lifetime) && (value is IEnumerable<object> keys) && !keys.SequenceEqual(DataView.SelectedKeys, DataView.RowKeyComparer))
        {
            lifetime.RequireAccess();
        }

        return true;
    }

    private static void OnSelectedKeysChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var grid = (ClamGridView)bindable;
        if (grid.applyingSelectedKeys || !grid.BeginChange())
        {
            return;
        }

        grid.requestedSelectedKeys = (newValue as IEnumerable<object>)?.ToArray();
        grid.selectedKeysPending = grid.requestedSelectedKeys is not null;
        if (grid.selectedKeysPending)
        {
            grid.ApplyRequestedSelectedKeys();
        }
    }

    [MemberNotNullWhen(true, nameof(requestedSelectedKeys))]
    private bool NeedsSelectedKeys(IGridDataView view) =>
        (requestedSelectedKeys is { } keys) && (selectedKeysPending || (view.SelectedCount == 0)) && !keys.SequenceEqual(view.SelectedKeys, view.RowKeyComparer);

    private void ApplyRequestedSelectedKeys()
    {
        if ((ItemsSource is null) || (DataView is not { } view))
        {
            return;
        }

        if (NeedsSelectedKeys(view))
        {
            view.SetSelectedKeys(requestedSelectedKeys);
        }

        if ((requestedSelectedKeys is not null) || (view.SelectedCount > 0))
        {
            PublishSelectedKeys();
        }
    }

    private bool PublishDetachedSelectedKeys()
    {
        if ((ItemsSource is null) || (DataView is not { } view) || (requestedSelectedKeys ?? []).SequenceEqual(view.SelectedKeys, view.RowKeyComparer))
        {
            return false;
        }

        PublishSelectedKeys();
        return true;
    }

    private void PublishSelectedKeys()
    {
        if (DataView is not { } view)
        {
            return;
        }

        requestedSelectedKeys = view.SelectedKeys.ToArray();
        selectedKeysPending = false;
        if ((GetValue(SelectedKeysProperty) is IReadOnlyList<object> current) && current.SequenceEqual(view.SelectedKeys, view.RowKeyComparer))
        {
            return;
        }

        applyingSelectedKeys = true;
        try
        {
            SetValueFromRenderer(SelectedKeysProperty, view.SelectedKeys);
        }
        finally
        {
            applyingSelectedKeys = false;
        }
    }
}
