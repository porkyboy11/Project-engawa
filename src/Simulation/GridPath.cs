namespace ProjectEngawa.Simulation;

/// <summary>
/// Deterministic bounded 8-way A*. Cardinal steps cost 1 and diagonal steps
/// cost sqrt(2); the octile heuristic is admissible and consistent.
/// At most <c>maxVisited</c> distinct tiles are expanded, counting start and goal.
/// </summary>
public static class GridPath
{
    private static readonly double DiagonalCost = Math.Sqrt(2.0);
    private static readonly (int X, int Y)[] Steps =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1)
    ];

    public static IReadOnlyList<GridPosition>? Find(
        GridPosition start,
        GridPosition goal,
        Func<GridPosition, bool> canEnter,
        int maxVisited = 1500)
    {
        ArgumentNullException.ThrowIfNull(canEnter);
        if (start == goal) return [];
        if (maxVisited <= 0) return null;

        var open = new PriorityQueue<GridPosition, (double F, double H, long Order)>();
        var gScore = new Dictionary<GridPosition, double> { [start] = 0 };
        var cameFrom = new Dictionary<GridPosition, GridPosition>();
        var closed = new HashSet<GridPosition>();
        long order = 0;
        var startH = Heuristic(start, goal);
        open.Enqueue(start, (startH, startH, order++));

        while (open.TryDequeue(out var current, out _))
        {
            if (!closed.Add(current)) continue;
            if (closed.Count > maxVisited) return null;
            if (current == goal) return Reconstruct(cameFrom, start, goal);

            foreach (var (dx, dy) in Steps)
            {
                if (!TryStep(current, dx, dy, out var next) || closed.Contains(next) || !canEnter(next)) continue;
                var diagonal = dx != 0 && dy != 0;
                if (diagonal &&
                    (!canEnter(new GridPosition(current.X + dx, current.Y)) ||
                     !canEnter(new GridPosition(current.X, current.Y + dy)))) continue;

                var tentativeG = gScore[current] + (diagonal ? DiagonalCost : 1.0);
                if (gScore.TryGetValue(next, out var knownG) && tentativeG >= knownG) continue;
                gScore[next] = tentativeG;
                cameFrom[next] = current;
                var h = Heuristic(next, goal);
                open.Enqueue(next, (tentativeG + h, h, order++));
            }
        }

        return null;
    }

    private static bool TryStep(GridPosition from, int dx, int dy, out GridPosition next)
    {
        long x = (long)from.X + dx, y = (long)from.Y + dy;
        if (x is < int.MinValue or > int.MaxValue || y is < int.MinValue or > int.MaxValue)
        {
            next = default;
            return false;
        }

        next = new GridPosition((int)x, (int)y);
        return true;
    }

    private static double Heuristic(GridPosition from, GridPosition goal)
    {
        long dx = Math.Abs((long)goal.X - from.X), dy = Math.Abs((long)goal.Y - from.Y);
        long min = Math.Min(dx, dy), max = Math.Max(dx, dy);
        return (max - min) + min * DiagonalCost;
    }

    private static IReadOnlyList<GridPosition> Reconstruct(
        Dictionary<GridPosition, GridPosition> cameFrom, GridPosition start, GridPosition goal)
    {
        var path = new List<GridPosition>();
        for (var at = goal; at != start; at = cameFrom[at]) path.Add(at);
        path.Reverse();
        return path;
    }
}
