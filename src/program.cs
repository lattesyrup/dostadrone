using System.Globalization;

List<Order> orders = new();
List<Drone> drones = new();

using (StreamReader sr = new("C:\\Users\\user\\Documents\\hackaton\\test\\order.csv"))
{
    string line;
    sr.ReadLine();
    while ((line = sr.ReadLine()) != null)
    {
        string[] buffer = line.Split(',');
        orders.Add(new(
            int.Parse(buffer[0]),
            int.Parse(buffer[1]),
            double.Parse(buffer[2], CultureInfo.InvariantCulture),
            double.Parse(buffer[3], CultureInfo.InvariantCulture),
            double.Parse(buffer[4], CultureInfo.InvariantCulture),
            DateTime.Parse(buffer[5]),
            DateTime.Parse(buffer[6])
        ));
    }
}

orders = orders.OrderBy(o => o.TimeWindowStart)
               .ThenBy(o => o.TimeWindowEnd)
               .ThenByDescending(o => o.Cost)
               .ThenBy(o => o.DistanceFromHub)
               .ToList();

Console.WriteLine("orders[0]:");
Console.WriteLine(orders[0] + "\n");

using (StreamReader sr = new("C:\\Users\\user\\Documents\\hackaton\\test\\drone.csv"))
{
    string line;
    sr.ReadLine();
    while ((line = sr.ReadLine()) != null)
    {
        string[] buffer = line.Split(',');
        drones.Add(new(
            int.Parse(buffer[0]),
            buffer[1],
            int.Parse(buffer[2]),
            int.Parse(buffer[3]),
            int.Parse(buffer[4])
        ));
    }
}

drones = drones.OrderByDescending(o => o.MaxCapacity)
               .ThenByDescending(o => o.Speed)
               .ToList();

Console.WriteLine("drones[0]:");
Console.WriteLine(drones[0] + "\n");

// --- //

List<Operation> allOperations = new();

int orderCount = orders.Count;
int prevCycleOrderCount;
do {
    prevCycleOrderCount = orderCount;
    foreach (Drone d in drones)
    {
        try
        {
            foreach (Order o in orders)
            {
                d.AddOrder(o);
                orders.Remove(o);
            }
        }
        catch (Exception)
        {
            allOperations.AddRange(d.GenerateOperations());
            Console.WriteLine($"now there are {allOperations.Count} operations!");
        }
    }
    orderCount = orders.Count;
} while (orderCount > 0 && prevCycleOrderCount != orderCount);

Console.WriteLine($"{orderCount} orders not delivered lol");

// --- //

Stack<Operation> operationStack = new(
    allOperations.OrderBy(o => o.PlanTimeStart)
    .ThenBy(o => o.DroneId)
    .Reverse()
);

using (StreamWriter sw = new("C:\\Users\\user\\Documents\\hackaton\\test\\plan.csv"))
{
    sw.WriteLine("id,operation_type,drone_id,plan_time_start,plan_time_end,order_ids,x_start,y_start,x_end,y_end,sum_capacity");
    while (operationStack.Count > 0)
        sw.WriteLine(operationStack.Pop());
}