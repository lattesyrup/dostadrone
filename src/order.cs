public class Order(
    int id,
    int cost,
    double x,
    double y,
    double weight,
    DateTime timeStart,
    DateTime timeEnd
    )
{
    public int Id { get; init; } = id;
    public int Cost { get; init; } = cost;
    public Point Address { get; init; } = new Point(x, y);
    public double Weight { get; init; } = weight;
    public DateTime TimeWindowStart { get; init; } = timeStart;
    public DateTime TimeWindowEnd { get; init; } = timeEnd;
    public TimeSpan TimeWindowLength { get; init; } = timeEnd.Subtract(timeStart);

    public double DistanceFromHub
    {
        get => HubUtils.CalculateDistance(HubUtils.HUB_LOCATION, Address);
    }

    public override string ToString()
    {
        return $"""
                ord№{Id}, ${Cost}, {Address}
                {TimeWindowStart}, {TimeWindowEnd}
                """;
    }
}