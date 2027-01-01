namespace ProjectEngawa.Simulation;

/// <summary>Default physical behaviour of authored furniture templates. Furniture
/// without physical storage or a surface (beds, seats, objects and partitions)
/// has no fixture and is absent from the physical world.</summary>
public static class FurnitureCatalog
{
    public static FixtureDefinition? Fixture(string roomId, InteractiveObjectDefinition item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Id)) return null;
        FixtureDefinition? fixture = item.Template switch
        {
            "table" => new FixtureDefinition(roomId, item.Id, "Table", SurfaceSlots: 4),
            "kitchen_sink" => new FixtureDefinition(roomId, item.Id, "Kitchen sink", StorageSlots: 4, Tap: true),
            "counter" => new FixtureDefinition(roomId, item.Id, "Counter", SurfaceSlots: 4),
            "cupboard" => new FixtureDefinition(roomId, item.Id, "Cupboard", StorageSlots: 12),
            "wardrobe" => new FixtureDefinition(roomId, item.Id, "Wardrobe", StorageSlots: 8),
            "fountain" => new FixtureDefinition(roomId, item.Id, "Fountain", Tap: true),
            _ => null
        };
        return fixture is not null && !string.IsNullOrWhiteSpace(item.Label) ? fixture with { Name = item.Label.Trim() } : fixture;
    }

    public static bool Supports(string template) => template is
        "table" or "kitchen_sink" or "bed" or "futon" or "pot" or "partition" or
        "chair" or "bench" or "counter" or "cupboard" or "wardrobe" or "fountain";

    public static bool IsSeat(string template) => template is "chair" or "bench";
}
