namespace ClamGrid.Tests;

internal static class GridAllocation
{
    private const int Attempts = 8;

    public static long Measure<TState>(TState state, Action<TState> action)
    {
        var allocated = Int64.MaxValue;
        action(state);
        for (var attempt = 0; (attempt < Attempts) && (allocated > 0); attempt++)
        {
            action(state);
            var before = GC.GetAllocatedBytesForCurrentThread();
            action(state);
            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        return allocated;
    }
}
