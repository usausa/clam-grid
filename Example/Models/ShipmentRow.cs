namespace Example.Models;

public enum ShipmentKind
{
    Normal,
    Chilled,
    Urgent
}

public sealed class ShipmentRow
{
    private const int Count = 24;

    private static readonly string[] Destinations = ["🏬 新宿ストア", "🏭 横浜工場", "🏢 丸の内支店", "☕ 港北カフェ", "🏥 中央診療所", "🏨 みなとホテル", "📚 西口書店", "🍞 山手ベーカリー"];

    private static readonly int[] Stages = [3, 2, 1, 2, 0, 3];

    public int Id { get; }

    public string Destination { get; }

    public ShipmentKind Kind { get; }

    public TimeOnly Departure { get; }

    public int Stage { get; }

    public bool Inspected { get; set; }

    public ShipmentRow(int id)
    {
        var slot = id / 3;
        Id = id;
        Destination = $"{Destinations[id % Destinations.Length]}\nS-{1201 + id}";
        Kind = (ShipmentKind)(id % 3);
        Departure = new TimeOnly(8, 0).AddMinutes(slot * 20);
        Stage = Stages[id % Stages.Length];
        Inspected = Stage > 0;
    }

    public static ShipmentRow[] CreateRows() => [.. Enumerable.Range(0, Count).Select(static x => new ShipmentRow(x))];
}
