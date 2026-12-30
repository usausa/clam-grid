namespace ClamGrid;

using System.Diagnostics.CodeAnalysis;

public partial class ClamGridView
{
    public static readonly BindableProperty SelectedKeysProperty = BindableProperty.Create(nameof(SelectedKeys), typeof(IReadOnlyList<object>), typeof(ClamGridView), defaultBindingMode: BindingMode.TwoWay, validateValue: static (_, value) => ValidateItems(value, nameof(SelectedKeys)), propertyChanged: OnSelectedKeysChanged);

    private object[]? requestedSelectedKeys;
    private bool selectedKeysPending;
    private bool applyingSelectedKeys;

    [AllowNull]
    public IReadOnlyList<object> SelectedKeys
    {
        get => (IReadOnlyList<object>?)GetValue(SelectedKeysProperty) ?? DataView?.SelectedKeys ?? Array.Empty<object>();
        set => SetValue(SelectedKeysProperty, value);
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

    private void ApplyRequestedSelectedKeys()
    {
        if ((ItemsSource is null) || (DataView is not { } view))
        {
            return;
        }

        if ((requestedSelectedKeys is { } keys) && (selectedKeysPending || (view.SelectedCount == 0)) && !keys.SequenceEqual(view.SelectedKeys, view.RowKeyComparer))
        {
            view.SetSelectedKeys(keys);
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
