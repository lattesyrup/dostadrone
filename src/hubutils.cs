public static class HubUtils
{
    public static Point HUB_LOCATION = new(
        45.077774,
        39.003718
    );

    /// <summary>
    /// Изначально точки даны в градусах - так, как копируются с карт.
    /// Метод вычисляет расстояние между точками в метрах.
    /// 
    /// Допускаем, что в масштабах города можно пренебречь
    /// искривлениями земного шара.
    /// </summary>
    public static double CalculateDistance(Point start, Point dest)
    {
        double dx2 = Math.Pow(dest.X - start.X, 2);
        double dy2 = Math.Pow(dest.Y - start.Y, 2);

        // теорема Пифагора
        double result = Math.Sqrt(dx2 + dy2) * 111111;
        return result;
    }

    //// <summary>
    /// Рассчитывает оптимальный маршрут через все точки с началом и концом в хабе
    /// </summary>
    /// <typeparam name="T">Тип объектов с координатами</typeparam>
    /// <param name="items">Список объектов (без хаба)</param>
    /// <param name="pointSelector">Функция для извлечения координат из объекта</param>
    /// <returns>Стек объектов в порядке посещения</returns>
    public static Stack<T> CalculateOptimalRoute<T>(
        List<T> items, 
        Func<T, Point> pointSelector)
    {
        if (items == null || items.Count == 0)
            return new Stack<T>();

        var hubWrapper = new HubWrapper<T>(HUB_LOCATION);
        var allItems = new List<ItemWithPoint<T>> { hubWrapper };
        
        allItems.AddRange(items.Select(item => 
            new ItemWithPoint<T>(item, pointSelector(item))));

        int n = allItems.Count;
        double[,] distanceMatrix = BuildDistanceMatrix(allItems);

        List<int> routeIndices = BuildNearestNeighborRoute(distanceMatrix);

        routeIndices = OptimizeRouteWith2Opt(routeIndices, distanceMatrix);

        var resultItems = new List<T>();
        for (int i = 0; i < routeIndices.Count - 1; i++)
        {
            var itemWithPoint = allItems[routeIndices[i]];
            if (!itemWithPoint.IsHub)
            {
                resultItems.Add(itemWithPoint.Item);
            }
        }

        var stack = new Stack<T>();
        for (int i = resultItems.Count - 1; i >= 0; i--)
        {
            stack.Push(resultItems[i]);
        }

        return stack;
    }

    public static Stack<Order> CalculateOptimalRoute(List<Order> orders)
    {
        return CalculateOptimalRoute(orders, order => order.Address);
    }

    private class ItemWithPoint<T>
    {
        public T Item { get; }
        public Point Point { get; }
        public bool IsHub { get; set; }

        public ItemWithPoint(T item, Point point)
        {
            Item = item;
            Point = point;
            IsHub = false;
        }
    }

    private class HubWrapper<T> : ItemWithPoint<T>
    {
        public HubWrapper(Point hubPoint) : base(default(T), hubPoint)
        {
            IsHub = true;
        }
    }

    private static double[,] BuildDistanceMatrix<T>(List<ItemWithPoint<T>> items)
    {
        int n = items.Count;
        double[,] matrix = new double[n, n];

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (i == j)
                    matrix[i, j] = 0;
                else
                    matrix[i, j] = CalculateDistance(items[i].Point, items[j].Point);
            }
        }

        return matrix;
    }

    private static List<int> BuildNearestNeighborRoute(double[,] distanceMatrix)
    {
        int n = distanceMatrix.GetLength(0);
        var route = new List<int> { 0 }; // Начинаем с хаба (индекс 0)
        var visited = new bool[n];
        visited[0] = true;

        for (int i = 1; i < n; i++)
        {
            int current = route[route.Count - 1];
            int next = -1;
            double minDistance = double.MaxValue;

            // Ищем ближайшего непосещенного соседа
            for (int j = 0; j < n; j++)
            {
                if (!visited[j] && distanceMatrix[current, j] < minDistance)
                {
                    minDistance = distanceMatrix[current, j];
                    next = j;
                }
            }

            if (next != -1)
            {
                route.Add(next);
                visited[next] = true;
            }
        }

        // Замыкаем маршрут, возвращаясь в хаб
        route.Add(0);
        return route;
    }

    private static List<int> OptimizeRouteWith2Opt(List<int> route, double[,] distanceMatrix)
    {
        int n = route.Count;
        bool improved = true;
        int maxIterations = 100;
        int iteration = 0;

        while (improved && iteration < maxIterations)
        {
            improved = false;
            iteration++;

            for (int i = 1; i < n - 2; i++)
            {
                for (int j = i + 1; j < n - 1; j++)
                {
                    if (Try2OptSwap(route, distanceMatrix, i, j))
                    {
                        improved = true;
                    }
                }
            }
        }

        return route;
    }

    private static bool Try2OptSwap(List<int> route, double[,] distanceMatrix, int i, int j)
    {
        double currentDistance = 
            distanceMatrix[route[i - 1], route[i]] +
            distanceMatrix[route[j], route[j + 1]];

        double newDistance = 
            distanceMatrix[route[i - 1], route[j]] +
            distanceMatrix[route[i], route[j + 1]];

        if (newDistance < currentDistance)
        {
            ReverseSegment(route, i, j);
            return true;
        }

        return false;
    }

    private static void ReverseSegment(List<int> route, int i, int j)
    {
        while (i < j)
        {
            (route[i], route[j]) = (route[j], route[i]);
            i++;
            j--;
        }
    }
}