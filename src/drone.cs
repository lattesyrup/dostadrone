internal class Drone
{
    public int Id { get; init; }
    public string Label { get; init; }
    public int MaxCapacity { get; init; }
    public double Speed { get; init; }
    public int MaxBatteryLifeMins { get; init; }
    public double BatteryLifeMins { get; private set; }
    public Stack<Order> OrderStack { get; }
    public DateTime LastUsed { get; private set; }

    public Drone(
        int id,
        string label,
        int max_capacity,
        double speed,
        int init_battery_life)
    {
        Id = id;
        Label = label;
        MaxCapacity = max_capacity;
        Speed = speed * 1000 / 60; // конвертация: км/ч -> м/мин
        MaxBatteryLifeMins = init_battery_life;
        BatteryLifeMins = MaxBatteryLifeMins;
        OrderStack = new();

        LastUsed = DateTime.Parse("24.10.2025 08:00:00");
    }

    public void AddOrder(Order addingOrder)
    {
        #region first order case

        if (OrderStack.Count == 0)
        {
            if (addingOrder.Weight <= MaxCapacity)
            {
                OrderStack.Push(addingOrder);
                // Убираем расчёт времени здесь - он будет в GenerateOperations
                return;
            }
            else
            {
                throw new Exception("Вес заказа превышает грузоподъёмность дрона");
            }
        }

        #endregion

        #region validations

        // Временно добавляем заказ для проверок
        var tempOrders = OrderStack.ToList();
        tempOrders.Add(addingOrder);

        // Проверяем общий вес
        double sumWeight = tempOrders.Sum(o => o.Weight);
        if (sumWeight > MaxCapacity)
            throw new Exception("Превышена грузоподъёмность дрона");

        // Проверяем батарею через оптимизированный маршрут
        var tempRoute = HubUtils.CalculateOptimalRoute(tempOrders);
        double totalFlightTime = CalculateTotalFlightTime(tempRoute);

        if (totalFlightTime > BatteryLifeMins)
            throw new Exception("Недостаточно заряда батареи");

        #endregion

        // Добавляем заказ и пересчитываем маршрут
        OrderStack.Push(addingOrder);
        var optimizedStack = HubUtils.CalculateOptimalRoute(OrderStack.ToList());

        // Очищаем и заполняем стек оптимизированным маршрутом
        OrderStack.Clear();
        foreach (var order in optimizedStack)
        {
            OrderStack.Push(order);
        }
    }

    private double CalculateTotalFlightTime(Stack<Order> route)
    {
        if (route == null || route.Count == 0)
            return 0;

        var routeList = route.ToList();
        double totalTime = 0;
        Point previousPoint = HubUtils.HUB_LOCATION;

        // Время взлёта-посадки: 10 минут на каждую точку + хаб
        totalTime += 10 * (routeList.Count + 1);

        // Время полёта между точками
        foreach (var order in routeList)
        {
            totalTime += HubUtils.CalculateDistance(previousPoint, order.Address) / Speed;
            previousPoint = order.Address;
        }

        // Возврат в хаб
        totalTime += HubUtils.CalculateDistance(previousPoint, HubUtils.HUB_LOCATION) / Speed;

        return totalTime;
    }

    public List<Operation> GenerateOperations()
    {
        List<Operation> result = [];
        
        // Если нет заказов, возвращаем пустой список
        if (OrderStack.Count == 0)
            return result;

        // Получаем оптимизированный маршрут (включая возврат в хаб)
        var optimizedRoute = HubUtils.CalculateOptimalRoute(OrderStack.ToList());
        
        // Преобразуем в список для удобства работы
        var routeList = optimizedRoute.ToList();
        
        // Если маршрут пустой или содержит только хаб, возвращаем пустой список
        if (routeList.Count == 0 || (routeList.Count == 1 && routeList[0] == null))
            return result;

        Point previousPoint = HubUtils.HUB_LOCATION;
        DateTime currentTime = LastUsed;
        double totalWeight = OrderStack.Select(o => o.Weight).Sum();

        // Обрабатываем каждую точку маршрута
        for (int i = 0; i < routeList.Count; i++)
        {
            Order currentOrder = routeList[i];
            Point currentPoint = currentOrder?.Address ?? HubUtils.HUB_LOCATION;
            
            // Пропускаем операции для хаба в середине маршрута (кроме начала и конца)
            if (i > 0 && i < routeList.Count - 1 && currentOrder == null)
                continue;

            // Операция взлёта (только если это не хаб)
            if (currentOrder != null)
            {
                result.Add(new(
                    Operation.OperationType.Takeoff,
                    Id,
                    currentTime,
                    currentTime.Add(TimeSpan.FromMinutes(5)),
                    new List<int> { currentOrder.Id },
                    previousPoint,
                    previousPoint,
                    totalWeight
                ));
                currentTime = currentTime.Add(TimeSpan.FromMinutes(5));
                BatteryLifeMins -= 5;
            }

            // Операция полёта к текущей точке
            double flightMinutes = HubUtils.CalculateDistance(previousPoint, currentPoint) / Speed;
            
            result.Add(new(
                Operation.OperationType.Flight,
                Id,
                currentTime,
                currentTime.Add(TimeSpan.FromMinutes(flightMinutes)),
                currentOrder != null ? new List<int> { currentOrder.Id } : new List<int>(),
                previousPoint,
                currentPoint,
                totalWeight
            ));
            currentTime = currentTime.Add(TimeSpan.FromMinutes(flightMinutes));
            BatteryLifeMins -= flightMinutes;

            // Операция посадки (только если это не хаб)
            if (currentOrder != null)
            {
                result.Add(new(
                    Operation.OperationType.Landing,
                    Id,
                    currentTime,
                    currentTime.Add(TimeSpan.FromMinutes(5)),
                    new List<int> { currentOrder.Id },
                    currentPoint,
                    currentPoint,
                    totalWeight
                ));
                currentTime = currentTime.Add(TimeSpan.FromMinutes(5));
                BatteryLifeMins -= 5;
                
                // Уменьшаем общий вес после доставки
                totalWeight -= currentOrder.Weight;
            }

            previousPoint = currentPoint;
        }

        // Обновляем время последнего использования
        LastUsed = currentTime;

        // Операция зарядки, если нужно
        if (BatteryLifeMins < MaxBatteryLifeMins)
        {
            double chargeHours = (MaxBatteryLifeMins - BatteryLifeMins) / 60.0; // переводим в часы
            
            result.Add(new(
                Operation.OperationType.Charge,
                Id,
                LastUsed,
                LastUsed.Add(TimeSpan.FromHours(chargeHours)),
                new List<int>(),
                HubUtils.HUB_LOCATION,
                HubUtils.HUB_LOCATION,
                0.0
            ));

            LastUsed = LastUsed.Add(TimeSpan.FromHours(chargeHours));
            BatteryLifeMins = MaxBatteryLifeMins;
        }

        // Очищаем стек заказов после генерации операций
        OrderStack.Clear();

        return result;
    }
    public override string ToString()
    {
        return $"""
                dro№{Id} "{Label}", w < {MaxCapacity}kg,
                {Speed} m/min, battery {BatteryLifeMins} / {MaxBatteryLifeMins},
                last used: {LastUsed}
                """;
    }
}