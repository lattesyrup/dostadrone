using System.Globalization;

internal class Operation(Operation.OperationType type,
                         int droneId,
                         DateTime planTimeStart,
                         DateTime planTimeEnd,
                         List<int> orderIDs,
                         Point startPoint,
                         Point endPoint,
                         double sumCapacity)
{
    public enum OperationType
    {
        Takeoff,
        Flight,
        Landing,
        Charge
    }

    private static int new_id = 1;
    public OperationType Type { get; init; } = type;
    public int DroneId { get; init; } = droneId;
    public DateTime PlanTimeStart { get; init; } = planTimeStart;
    public DateTime PlanTimeEnd { get; init; } = planTimeEnd;
    public List<int> OrderIds { get; } = orderIDs;
    public Point StartPoint { get; init; } = startPoint;
    public Point EndPoint { get; init; } = endPoint;
    public double SumCapacity { get; init; } = sumCapacity;

    public override string ToString()
    {
        string[] buffer = new string[11];
        buffer[0] = $"{new_id++}";
        buffer[1] = Type switch
        {
            OperationType.Takeoff => "Взлёт",
            OperationType.Flight => "Полёт",
            OperationType.Landing => "Посадка",
            OperationType.Charge => "Зарядка"
        };
        buffer[2] = $"{DroneId}";
        (buffer[3], buffer[4]) = ($"{PlanTimeStart}",$"{PlanTimeEnd}");
        buffer[5] = string.Join(";", OrderIds.Select(o => o.ToString()));
        (buffer[6], buffer[7]) = (StartPoint.X.ToString(CultureInfo.InvariantCulture), StartPoint.Y.ToString(CultureInfo.InvariantCulture));
        (buffer[8], buffer[9]) = (EndPoint.X.ToString(CultureInfo.InvariantCulture), EndPoint.Y.ToString(CultureInfo.InvariantCulture));
        buffer[10] = SumCapacity.ToString(CultureInfo.InvariantCulture);

        return string.Join(",", buffer);
    }
}