public readonly struct Point
{
    public double X { get; }
    public double Y { get; }

    public Point(double x, double y)
    => (X, Y) = (x, y);

    public override string ToString()
    => $"({X}, {Y})";
}