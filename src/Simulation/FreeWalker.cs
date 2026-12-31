namespace ProjectEngawa.Simulation;

/// <summary>Exact body state of a walker. Tile is derived from X and Y and deliberately not stored.
/// Speed is the walker's fixed setting, recorded so a snapshot cannot be restored onto a body with
/// different movement settings.</summary>
public sealed record WalkerSnapshot(
    double Speed,
    double X,
    double Y,
    GridPosition FacingDirection,
    GridPosition LastDirection,
    double DistanceTravelled);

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

    public WalkerSnapshot Capture() => new(Speed, X, Y, FacingDirection, LastDirection, DistanceTravelled);

    /// <summary>Restores an exact captured body onto this walker. The snapshot must match this walker's
    /// fixed speed and describe a position its collision rules allow; nothing changes on failure.</summary>
    public void Restore(WalkerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        static InvalidDataException Invalid(string message) => new(message);
        static bool IsStep(GridPosition direction) =>
            direction.X is >= -1 and <= 1 && direction.Y is >= -1 and <= 1;

        if (!double.IsFinite(snapshot.Speed) || snapshot.Speed != Speed)
            throw Invalid($"Walker speed {snapshot.Speed} does not match this walker's speed {Speed}.");
        if (!double.IsFinite(snapshot.X) || !double.IsFinite(snapshot.Y) ||
            snapshot.X < int.MinValue + HalfSize || snapshot.X > int.MaxValue - HalfSize ||
            snapshot.Y < int.MinValue + HalfSize || snapshot.Y > int.MaxValue - HalfSize)
            throw Invalid("Walker position must be finite and inside the walkable grid.");
        if (!IsStep(snapshot.FacingDirection) || !IsStep(snapshot.LastDirection))
            throw Invalid("Walker directions must have components of -1, 0 or 1.");
        if (!double.IsFinite(snapshot.DistanceTravelled) || snapshot.DistanceTravelled < 0)
            throw Invalid("Walker distance must be finite and non-negative.");
        var moved = snapshot.LastDirection != default;
        if (moved != snapshot.DistanceTravelled > 0)
            throw Invalid("Walker distance and last direction disagree.");
        if (snapshot.FacingDirection == default && moved)
            throw Invalid("Walker cannot have moved without ever facing a direction.");
        if (!Fits(snapshot.X, snapshot.Y))
            throw Invalid("Walker position is not open.");

        X = snapshot.X;
        Y = snapshot.Y;
        FacingDirection = snapshot.FacingDirection;
        LastDirection = snapshot.LastDirection;
        DistanceTravelled = snapshot.DistanceTravelled;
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
