namespace ClamGrid;

internal interface IGridDataViewLifetime
{
    bool IsDisposed { get; }

    bool CanAccess { get; }

    void RequireAccess();

    void RequireMutation();
}
