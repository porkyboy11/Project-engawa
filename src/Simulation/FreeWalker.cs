namespace ProjectEngawa.Simulation;

/// <summary>Continuous movement in tile units. Tile (x,y) spans [x,x+1) by [y,y+1).</summary>
public sealed class FreeWalker
{
    public const double HalfSize = .25;
    private const double Epsilon = 1e-10;
    private readonly Func<GridPosition, bool> canEnter;
    public double Speed { get; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public GridPosition Tile => new((int)Math.Floor(X), (int)Math.Floor(Y));
    /// <summary>The direction the person most recently tried to face, even into a wall.</summary>
    public GridPosition FacingDirection { get; private set; }
    public GridPosition LastDirection { get; private set; }
    public double DistanceTravelled { get; private set; }

    public FreeWalker(GridPosition start, Func<GridPosition, bool> canEnter, double speed = 4)
    {
        ArgumentNullException.ThrowIfNull(canEnter);
        if (!double.IsFinite(speed) || speed <= 0) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!canEnter(start)) throw new ArgumentException("Starting tile must be open.", nameof(start));
        this.canEnter = canEnter;
        Speed = speed;
        X = start.X + .5;
        Y = start.Y + .5;
    }

    public void Advance(double seconds, int dx, int dy)
    {
        if (!double.IsFinite(seconds * Speed) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (dx is < -1 or > 1) throw new ArgumentOutOfRangeException(nameof(dx));
        if (dy is < -1 or > 1) throw new ArgumentOutOfRangeException(nameof(dy));
        if (dx == 0 && dy == 0) return;
        FacingDirection = new(dx, dy);

        var remaining = seconds * Speed / (dx != 0 && dy != 0 ? Math.Sqrt(2) : 1);
        while (remaining > Epsilon)
        {
            // Split at both leading AND trailing edges. Never skip a thin wall, and
            // resume a blocked component as soon as the feet clear its corner.
            var step = Math.Min(remaining, Math.Min(NextEdge(X, dx), NextEdge(Y, dy)));
            var mx = dx;
            var my = dy;
            // Overlap is constant between edge events. The endpoint alone could
            // miss a wall if the trailing edge has just cleared it at that instant.
            var probeX = X + step * dx / 2;
            var probeY = Y + step * dy / 2;
            if (!Fits(probeX, probeY))
            {
                if (dx == 0 || dy == 0) return;
                var horizontal = Fits(probeX, Y);
                var vertical = Fits(X, probeY);
                // Stop in a closed corner or when aimed exactly at a protruding one.
                if (horizontal == vertical) return;
                if (!horizontal) mx = 0;
                if (!vertical) my = 0;
            }
            X += step * mx;
            Y += step * my;
            LastDirection = new(mx, my);
            DistanceTravelled += mx != 0 && my != 0 ? step * Math.Sqrt(2) : step;
            remaining -= step;
        }
    }

    private static double NextEdge(double centre, int direction)
    {
        if (direction == 0) return double.PositiveInfinity;
        var forward = centre * direction;
        // Rounding just short of a boundary must not create zero-length steps.
        static double ToBoundary(double edge) => Math.Floor(edge + Epsilon) + 1 - edge;
        return Math.Min(ToBoundary(forward - HalfSize), ToBoundary(forward + HalfSize));
    }

    private bool Fits(double x, double y)
    {
        // Touching a tile boundary is fine; only check tiles with actual overlap.
        for (var row = (int)Math.Floor(y - HalfSize + Epsilon); row < y + HalfSize - Epsilon; row++)
            for (var col = (int)Math.Floor(x - HalfSize + Epsilon); col < x + HalfSize - Epsilon; col++)
                if (!canEnter(new(col, row))) return false;
        return true;
    }
}
