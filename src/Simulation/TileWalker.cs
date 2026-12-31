namespace ProjectEngawa.Simulation;

/// <summary>
/// Grid-locked walker that interpolates between tile centres. Each step takes
/// the same physical time per tile for cardinal and diagonal movement.
/// </summary>
public sealed class TileWalker
{
    public const double TilesPerSecond = 4.0;

    private const double ProgressEpsilon = 1e-9;
    private static readonly double CardinalStepSeconds = 1.0 / TilesPerSecond;
    private static readonly double DiagonalStepSeconds = Math.Sqrt(2.0) / TilesPerSecond;

    private readonly Func<GridPosition, bool> canEnter;
    private double stepElapsed;
    private double stepDuration;
    private double completedDistance;

    public TileWalker(GridPosition start, Func<GridPosition, bool> canEnter)
    {
        ArgumentNullException.ThrowIfNull(canEnter);

        this.canEnter = canEnter;
        Tile = start;
        Target = start;
        X = start.X;
        Y = start.Y;
    }

    /// <summary>The last tile the walker fully entered.</summary>
    public GridPosition Tile { get; private set; }

    /// <summary>The tile of the in-progress step, or <see cref="Tile"/> when idle.</summary>
    public GridPosition Target { get; private set; }

    /// <summary>Interpolated horizontal cell coordinate.</summary>
    public double X { get; private set; }

    /// <summary>Interpolated vertical cell coordinate.</summary>
    public double Y { get; private set; }

    public bool Moving { get; private set; }

    /// <summary>
    /// Path length in tiles, including partial steps but never a snap-back via Stop.
    /// </summary>
    public double DistanceTravelled => completedDistance + stepElapsed * TilesPerSecond;

    /// <summary>
    /// Direction of the most recent step that actually started. Starts at
    /// (0, 0) and persists while idle, blocked or stopped.
    /// </summary>
    public GridPosition LastDirection { get; private set; }

    /// <summary>
    /// Advances the walker by <paramref name="seconds"/> while input
    /// (<paramref name="dx"/>, <paramref name="dy"/>) is held. Releasing input
    /// (0, 0) completes a step that has already started. A change of direction
    /// takes effect once the in-progress step reaches its target tile.
    /// </summary>
    public void Advance(double seconds, int dx, int dy)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Elapsed time must be finite and non-negative.");
        }

        if (dx is < -1 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(dx), dx, "Horizontal direction must be -1, 0 or 1.");
        }

        if (dy is < -1 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(dy), dy, "Vertical direction must be -1, 0 or 1.");
        }

        var released = dx == 0 && dy == 0;
        if (released && !Moving) return;

        if (Moving)
        {
            stepElapsed += seconds;
        }
        else
        {
            if (seconds <= 0 || !TryStartStep(dx, dy))
            {
                return;
            }

            stepElapsed = seconds;
        }

        while (Moving && stepElapsed + ProgressEpsilon >= stepDuration)
        {
            var leftover = Math.Max(0.0, stepElapsed - stepDuration);
            CompleteStep();

            if (released || leftover <= ProgressEpsilon || !TryStartStep(dx, dy))
            {
                return;
            }

            stepElapsed = leftover;
        }

        if (Moving)
        {
            var progress = Math.Clamp(stepElapsed / stepDuration, 0.0, 1.0);
            X = Tile.X + (Target.X - Tile.X) * progress;
            Y = Tile.Y + (Target.Y - Tile.Y) * progress;
        }
    }

    /// <summary>
    /// Cancels any in-progress step and snaps back to the last completed tile.
    /// </summary>
    public void Stop()
    {
        completedDistance = DistanceTravelled;
        Moving = false;
        Target = Tile;
        stepElapsed = 0;
        stepDuration = 0;
        X = Tile.X;
        Y = Tile.Y;
    }

    private bool TryStartStep(int dx, int dy)
    {
        var diagonal = dx != 0 && dy != 0;
        if (diagonal)
        {
            // Both orthogonal neighbours must be open so the walker never cuts a corner.
            if (!canEnter(new GridPosition(Tile.X + dx, Tile.Y)) ||
                !canEnter(new GridPosition(Tile.X, Tile.Y + dy)))
            {
                return false;
            }
        }

        var destination = new GridPosition(Tile.X + dx, Tile.Y + dy);
        if (!canEnter(destination))
        {
            return false;
        }

        Target = destination;
        Moving = true;
        LastDirection = new GridPosition(dx, dy);
        stepDuration = diagonal ? DiagonalStepSeconds : CardinalStepSeconds;
        return true;
    }

    private void CompleteStep()
    {
        completedDistance += stepDuration * TilesPerSecond;
        Tile = Target;
        X = Tile.X;
        Y = Tile.Y;
        Target = Tile;
        Moving = false;
        stepElapsed = 0;
        stepDuration = 0;
    }
}
