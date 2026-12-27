namespace Example.Models;

public enum StockState
{
    Ordered,
    Low,
    Enough,
    Out
}

public sealed class InventoryRow
{
    private const int TrendLength = 22;

    private static readonly string[] Products = ["マウス", "キーボード", "USB-Cハブ", "27型モニター", "SSD 1TB", "ヘッドセット", "Webカメラ", "PCスタンド", "LANアダプター", "充電ケーブル"];

    private static readonly string[] Warehouses = ["東京倉庫", "大阪倉庫", "名古屋倉庫"];

    private static readonly (StockState State, double Level)[] Stocks =
    [
        (StockState.Ordered, 0.25),
        (StockState.Low, 0.375),
        (StockState.Enough, 1),
        (StockState.Out, 0),
        (StockState.Enough, 0.75),
        (StockState.Low, 0.2)
    ];

    private readonly double[] trend;

    public int Id { get; }

    public string Name { get; }

    public StockState State { get; }

    public double Level { get; }

    public InventoryRow(int id)
    {
        var product = id % Products.Length;
        Id = id;
        Name = $"{Products[product]}\n{Warehouses[id / Products.Length]} / P{product + 1:D3}";
        (State, Level) = Stocks[id % Stocks.Length];
        trend = [.. Enumerable.Range(0, TrendLength).Select(x => 20 + (5 * Math.Sin((x * 0.8) + id)) + (3 * Math.Sin((x * 2.3) + (id * 1.7))) + (x * 0.25))];
    }

    public double[] GetTrend() => trend;

    public static InventoryRow[] CreateRows() => [.. Enumerable.Range(0, Products.Length * Warehouses.Length).Select(static x => new InventoryRow(x))];
}
