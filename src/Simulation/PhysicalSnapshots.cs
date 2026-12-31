namespace ProjectEngawa.Simulation;

public enum ItemPlaceKind
{
    Placed,
    Held,
    Worn
}

/// <summary>Identifies a fixture by authored room and furniture ids so it survives JSON.</summary>
public sealed record StationSnapshot(string RoomId, string ObjectId);

/// <summary>Where one item is. Only the fields belonging to its Kind may be set:
/// Placed uses RoomId, ObjectId, Slot and Stored; Held uses PersonId and Hand; Worn uses PersonId and WearSlot.</summary>
public sealed record ItemPlaceSnapshot(
    ItemPlaceKind Kind,
    string? RoomId = null,
    string? ObjectId = null,
    int? Slot = null,
    bool Stored = false,
    string? PersonId = null,
    Hand? Hand = null,
    WearSlot? WearSlot = null);

/// <summary>One surviving item. Vessels always record VolumeMl and record Liquid only while non-empty.
/// Eaten edible seeds are absent from the snapshot rather than listed.</summary>
public sealed record ItemSnapshot(
    string Id,
    string? Owner,
    ItemPlaceSnapshot? Place,
    int? VolumeMl = null,
    LiquidKind? Liquid = null);

/// <summary>Complete physical state of the world: surviving items, open cupboards and the revision.
/// Consumed items are the edible seeds missing from Items. Plain records keep the snapshot
/// round-trippable with default System.Text.Json options and detached from the live world.</summary>
public sealed record PhysicalSnapshot(
    long Revision,
    IReadOnlyList<ItemSnapshot> Items,
    IReadOnlyList<StationSnapshot> OpenStations);

public sealed partial class PhysicalWorld
{
    private static ItemPlaceSnapshot CapturePlace(ItemPlace place) => place switch
    {
        Held held => new ItemPlaceSnapshot(ItemPlaceKind.Held, PersonId: held.PersonId, Hand: held.Hand),
        Worn worn => new ItemPlaceSnapshot(ItemPlaceKind.Worn, PersonId: worn.PersonId, WearSlot: worn.Slot),
        Placed placed => new ItemPlaceSnapshot(ItemPlaceKind.Placed,
            RoomId: placed.Station.Definition.RoomId,
            ObjectId: placed.Station.Definition.ObjectId,
            Slot: placed.Slot,
            Stored: placed.Stored),
        _ => throw new InvalidOperationException($"Unknown item place '{place.GetType().Name}'.")
    };

    public PhysicalSnapshot Capture()
    {
        var capturedItems = items.Values
            .OrderBy(item => item.Id, StringComparer.Ordinal)
            .Select(item => new ItemSnapshot(
                item.Id,
                item.Owner,
                CapturePlace(item.Place),
                item.Contents?.VolumeMl,
                item.Contents?.Liquid))
            .ToArray();
        var capturedOpen = open
            .OrderBy(station => station.Definition.RoomId, StringComparer.Ordinal)
            .ThenBy(station => station.Definition.ObjectId, StringComparer.Ordinal)
            .Select(station => new StationSnapshot(station.Definition.RoomId, station.Definition.ObjectId))
            .ToArray();
        return new PhysicalSnapshot(Revision, capturedItems, capturedOpen);
    }

    /// <summary>Restores a snapshot onto a freshly built world with identical content. Everything is
    /// validated before anything changes: snapshots cannot add items, can only consume edible seeds,
    /// and must describe consistent, unoccupied places for people who are present.</summary>
    public void Restore(PhysicalSnapshot snapshot, IReadOnlyCollection<Person> people)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(people);
        static InvalidDataException Invalid(string message) => new(message);

        if (snapshot.Revision < 0) throw Invalid("Physical snapshot revision must not be negative.");
        if (snapshot.Items is null) throw Invalid("Physical snapshot must list its items.");
        if (snapshot.OpenStations is null) throw Invalid("Physical snapshot must list its open stations.");

        var personIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var person in people)
        {
            if (person is null) throw Invalid("People must not contain null entries.");
            if (string.IsNullOrWhiteSpace(person.Id)) throw Invalid("Every person must have an id.");
            if (!personIds.Add(person.Id)) throw Invalid($"People contain duplicate id '{person.Id}'.");
        }

        var stationsByKey = new Dictionary<(string RoomId, string ObjectId), Station>();
        foreach (var station in Stations)
        {
            stationsByKey[(station.Definition.RoomId, station.Definition.ObjectId)] = station;
        }

        Station Resolve(string? roomId, string? objectId, string owner)
        {
            if (string.IsNullOrWhiteSpace(roomId) || string.IsNullOrWhiteSpace(objectId))
            {
                throw Invalid($"{owner} must name a station by room and object.");
            }
            if (!stationsByKey.TryGetValue((roomId, objectId), out var station))
            {
                throw Invalid($"{owner} references unknown station '{roomId}/{objectId}'.");
            }
            return station;
        }

        var restoredItems = new Dictionary<string, PhysicalItem>(StringComparer.Ordinal);
        var occupied = new HashSet<(ItemPlaceKind Kind, string? PersonId, string? RoomId, string? ObjectId, int Slot, bool Stored)>();

        foreach (var entry in snapshot.Items)
        {
            if (entry is null) throw Invalid("Physical snapshot contains a null item.");
            if (string.IsNullOrWhiteSpace(entry.Id)) throw Invalid("Every item in a physical snapshot must have an id.");
            if (restoredItems.ContainsKey(entry.Id))
            {
                throw Invalid($"Item '{entry.Id}' appears more than once in the physical snapshot.");
            }
            // Restore targets fresh seed content, so anything not currently seeded cannot be resurrected or invented.
            if (!items.TryGetValue(entry.Id, out var seed))
            {
                throw Invalid($"Item '{entry.Id}' is not part of this world's seed content; snapshots cannot add items.");
            }
            if (entry.Owner is not null && string.IsNullOrWhiteSpace(entry.Owner))
            {
                throw Invalid($"Item '{entry.Id}' has a blank owner.");
            }
            // No ownership-transfer action exists yet. Carrying or borrowing an
            // object must never be enough to change its owner, even on load.
            if (entry.Owner != seed.Owner) throw Invalid($"Item '{entry.Id}' has a different owner.");
            if (entry.Place is not { } location)
            {
                throw Invalid($"Item '{entry.Id}' is present but has no place.");
            }

            var definition = seed.Definition;
            ItemPlace place;
            switch (location.Kind)
            {
                case ItemPlaceKind.Held:
                {
                    if (string.IsNullOrWhiteSpace(location.PersonId) || !personIds.Contains(location.PersonId))
                    {
                        throw Invalid($"Item '{entry.Id}' is held by a person who is not present.");
                    }
                    if (location.Hand is not { } heldHand || !Enum.IsDefined(heldHand))
                    {
                        throw Invalid($"Item '{entry.Id}' must name a valid hand.");
                    }
                    if (location.RoomId is not null || location.ObjectId is not null || location.Slot is not null ||
                        location.Stored || location.WearSlot is not null)
                    {
                        throw Invalid($"Item '{entry.Id}' mixes a held place with station or wearable fields.");
                    }
                    if (!occupied.Add((ItemPlaceKind.Held, location.PersonId, null, null, (int)heldHand, false)))
                    {
                        throw Invalid($"Item '{entry.Id}' shares a hand with another item.");
                    }
                    place = new Held(location.PersonId, heldHand);
                    break;
                }
                case ItemPlaceKind.Worn:
                {
                    if (string.IsNullOrWhiteSpace(location.PersonId) || !personIds.Contains(location.PersonId))
                    {
                        throw Invalid($"Item '{entry.Id}' is worn by a person who is not present.");
                    }
                    if (location.WearSlot is not { } wornSlot || !Enum.IsDefined(wornSlot))
                    {
                        throw Invalid($"Item '{entry.Id}' must name a valid wear slot.");
                    }
                    if (definition.Wear != wornSlot)
                    {
                        throw Invalid($"Item '{entry.Id}' cannot be worn in the {wornSlot} slot.");
                    }
                    if (location.RoomId is not null || location.ObjectId is not null || location.Slot is not null ||
                        location.Stored || location.Hand is not null)
                    {
                        throw Invalid($"Item '{entry.Id}' mixes a worn place with station or hand fields.");
                    }
                    if (!occupied.Add((ItemPlaceKind.Worn, location.PersonId, null, null, (int)wornSlot, false)))
                    {
                        throw Invalid($"Item '{entry.Id}' shares a wear slot with another item.");
                    }
                    place = new Worn(location.PersonId, wornSlot);
                    break;
                }
                case ItemPlaceKind.Placed:
                {
                    if (location.PersonId is not null || location.Hand is not null || location.WearSlot is not null)
                    {
                        throw Invalid($"Item '{entry.Id}' mixes a placed location with a person.");
                    }
                    var station = Resolve(location.RoomId, location.ObjectId, $"Item '{entry.Id}'");
                    if (location.Slot is not { } slot) throw Invalid($"Item '{entry.Id}' must name its slot.");
                    var capacity = location.Stored ? station.Definition.StorageSlots : station.Definition.SurfaceSlots;
                    if (slot < 0 || slot >= capacity)
                    {
                        var kind = location.Stored ? "storage" : "surface";
                        throw Invalid($"Item '{entry.Id}' slot {slot} is outside the {capacity} {kind} slot(s) of '{location.RoomId}/{location.ObjectId}'.");
                    }
                    if (!occupied.Add((ItemPlaceKind.Placed, null, location.RoomId, location.ObjectId, slot, location.Stored)))
                    {
                        throw Invalid($"Item '{entry.Id}' shares its slot with another item.");
                    }
                    place = new Placed(station, slot, location.Stored);
                    break;
                }
                default:
                    throw Invalid($"Item '{entry.Id}' has an unknown place kind '{location.Kind}'.");
            }

            Vessel? contents = null;
            if (definition.CapacityMl > 0)
            {
                if (entry.VolumeMl is not { } volume)
                {
                    throw Invalid($"Item '{entry.Id}' is a vessel and must record its volume.");
                }
                if (volume < 0 || volume > definition.CapacityMl)
                {
                    throw Invalid($"Item '{entry.Id}' volume {volume} ml is outside 0..{definition.CapacityMl} ml.");
                }
                if (volume == 0)
                {
                    if (entry.Liquid is not null) throw Invalid($"Empty item '{entry.Id}' cannot hold liquid.");
                    contents = new Vessel(definition.CapacityMl);
                }
                else
                {
                    if (entry.Liquid is not { } liquid || !Enum.IsDefined(liquid))
                    {
                        throw Invalid($"Item '{entry.Id}' must record a valid liquid for {volume} ml.");
                    }
                    contents = new Vessel(definition.CapacityMl).Fill().Remove(definition.CapacityMl - volume);
                }
            }
            else if (entry.VolumeMl is not null || entry.Liquid is not null)
            {
                throw Invalid($"Item '{entry.Id}' is not a vessel and cannot hold liquid.");
            }

            restoredItems.Add(entry.Id, new PhysicalItem(seed.Id, definition, entry.Owner, place, contents));
        }

        // Seeds missing from the snapshot were consumed. Only food may leave the world.
        var consumed = new List<string>();
        foreach (var existing in items.Values)
        {
            if (restoredItems.ContainsKey(existing.Id)) continue;
            if (!existing.Definition.Edible)
            {
                throw Invalid($"Item '{existing.Id}' is missing from the snapshot, but only edible items can be consumed.");
            }
            consumed.Add(existing.Id);
        }

        var restoredOpen = new HashSet<Station>();
        foreach (var entry in snapshot.OpenStations)
        {
            if (entry is null) throw Invalid("Physical snapshot contains a null open station.");
            var station = Resolve(entry.RoomId, entry.ObjectId, "Open station");
            if (station.Definition.StorageSlots == 0)
            {
                throw Invalid($"Station '{entry.RoomId}/{entry.ObjectId}' has no storage and cannot be open.");
            }
            if (!restoredOpen.Add(station))
            {
                throw Invalid($"Station '{entry.RoomId}/{entry.ObjectId}' is listed as open more than once.");
            }
        }

        // Everything checked out; apply as one atomic swap.
        foreach (var id in consumed) items.Remove(id);
        foreach (var item in restoredItems.Values) items[item.Id] = item;
        open.Clear();
        foreach (var station in restoredOpen) open.Add(station);
        Revision = snapshot.Revision;
    }
}
