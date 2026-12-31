using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class WorldContentValidatorTests
{
    [Fact]
    public void ValidRoomWithInteractionPointPasses()
    {
        var room = new RoomDefinition(
            "kitchen",
            8,
            6,
            [new InteractiveObjectDefinition("sink", new(5, 2), new(4, 2))]);

        Assert.Empty(room.Validate());
    }

    [Fact]
    public void DuplicateObjectIdsAreRejected()
    {
        var room = new RoomDefinition(
            "kitchen",
            8,
            6,
            [
                new InteractiveObjectDefinition("sink", new(5, 2), new(4, 2)),
                new InteractiveObjectDefinition("sink", new(1, 1), new(1, 2))
            ]);

        Assert.Contains(room.Validate(), error => error.Contains("duplicate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ObjectOutsideRoomIsRejected()
    {
        var room = new RoomDefinition(
            "kitchen",
            8,
            6,
            [new InteractiveObjectDefinition("fridge", new(7, 5), new(7, 4), 2, 1)]);

        Assert.Contains(room.Validate(), error => error.Contains("does not fit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void OverlappingFootprintsAndInteractionPointsAreRejected()
    {
        var room = new RoomDefinition(
            "kitchen",
            8,
            6,
            [
                new InteractiveObjectDefinition("sink", new(2, 2), new(2, 3), 2, 1),
                new InteractiveObjectDefinition("fridge", new(3, 2), new(2, 2), 1, 1)
            ]);

        var errors = room.Validate();
        Assert.Contains(errors, error => error.Contains("overlap", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void LaterFurnitureCannotBlockAnEarlierInteractionPoint()
    {
        var room = new RoomDefinition("kitchen", 8, 6, [
            new InteractiveObjectDefinition("sink", new(2, 2), new(2, 3)),
            new InteractiveObjectDefinition("pot", new(2, 3), new(2, 4))
        ]);

        Assert.Contains(room.Validate(), error => error.Contains("'sink' interaction point overlaps 'pot'"));
    }

    [Fact]
    public void NullRoomOrObjectProducesUsefulValidationFailure()
    {
        Assert.Throws<ArgumentNullException>(() => WorldContentValidator.ThrowIfInvalid(null));
        var room = new RoomDefinition("kitchen", 8, 6, [null]);

        Assert.Contains(room.Validate(), error => error.Contains("null object", StringComparison.OrdinalIgnoreCase));
    }
}
