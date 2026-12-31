using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

/// <summary>Godot-only presentation. The sprite's position is the point where the feet touch the ground.</summary>
internal sealed class CharacterSprite
{
    // Row-major, not one row per action: the six-frame walks cross row boundaries.
    private enum Facing { Down, Up, Left, Right }
    private const int Cell = 48, IdleFrames = 4, WalkFrames = 6;
    private const double TilesPerStride = 2;
    private readonly Sprite2D sprite;
    private readonly bool animated;
    private double lastDistance, stride, idleSeconds;

    public CharacterSprite(Sprite2D sprite, int appearance, Texture2D? sheet)
    {
        this.sprite = sprite;
        sprite.Centered = true;
        sprite.Offset = new(0, -12); // Built-in traveller: 16 x 24.
        if (sheet is null && appearance is >= 1 and <= 10)
        {
            var path = $"res://assets/third_party/memao/characters/{appearance:000}.png";
            if (ResourceLoader.Exists(path)) sheet = GD.Load<Texture2D>(path);
        }
        if (sheet is null) return;
        if (sheet.GetWidth() != 8 * Cell || sheet.GetHeight() % Cell != 0 || sheet.GetHeight() < 5 * Cell)
        {
            GD.PushWarning("Expected eight columns and at least five rows of 48px frames. Using traveller.");
            return;
        }

        animated = true;
        sprite.Texture = sheet;
        sprite.Hframes = 8;
        sprite.Vframes = sheet.GetHeight() / Cell;
        sprite.Offset = new(0, Cell / 2 - 41); // The last seven rows are below the foot line.
    }

    public void Advance(FreeWalker walker, double delta)
    {
        var distance = walker.DistanceTravelled - lastDistance;
        lastDistance = walker.DistanceTravelled;
        var walking = distance > 0;
        stride = walking ? (stride + distance / TilesPerStride) % 1 : 0;
        idleSeconds = walking ? 0 : (idleSeconds + delta) % 1;
        // Looking is intent; walking is what collision permitted. A character
        // should still turn towards a cabinet they are trying to reach.
        var direction = walker.FacingDirection.X != 0 || walker.FacingDirection.Y != 0
            ? walker.FacingDirection : walker.LastDirection;
        if (!animated)
        {
            if (direction.X != 0) sprite.FlipH = direction.X < 0;
            sprite.Offset = new(0, -12 - (float)Math.Round(Math.Abs(Math.Sin(stride * Math.Tau)) * 1.5));
            return;
        }

        var facing = direction switch
        {
            { X: < 0 } => Facing.Left,
            { X: > 0 } => Facing.Right,
            { Y: < 0 } => Facing.Up,
            _ => Facing.Down
        };
        sprite.Frame = walking
            ? 4 * IdleFrames + (int)facing * WalkFrames + (int)(stride * WalkFrames)
            : (int)facing * IdleFrames + (int)(idleSeconds * IdleFrames);
    }
}
