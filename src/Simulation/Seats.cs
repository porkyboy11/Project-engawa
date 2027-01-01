namespace ProjectEngawa.Simulation;

/// <summary>One authored chair or bench. Its interaction marker is the standing
/// position and its occupied furniture cell is the visual anchor. A bench is two
/// tiles wide but still offers a single seat, anchored to the cell next to its
/// assigned interaction point.</summary>
internal sealed record Seat(House House, InteractiveObjectDefinition Furniture)
{
    public string RoomId => House.Room.Id;
    public string ObjectId => Furniture.Id;
    public GridPosition InteractionTile => House.World(Furniture.InteractionPoint);
    public GridPosition Place
    {
        get
        {
            var point = Furniture.InteractionPoint;
            var x = Math.Clamp(point.X, Furniture.Position.X, Furniture.Position.X + Furniture.Width - 1);
            var y = Math.Clamp(point.Y, Furniture.Position.Y, Furniture.Position.Y + Furniture.Height - 1);
            return House.World(new GridPosition(x, y));
        }
    }
}

/// <summary>Live seat occupancy for one physical world. Seats are separate from
/// the hand link: sitting never consumes a hand or changes walking companions.</summary>
internal sealed class SeatBook
{
    private readonly List<Seat> seats = [];
    private readonly Dictionary<Seat, string> occupants = [];

    public SeatBook(CoastalMap map)
    {
        foreach (var house in map.FurnishingAreas)
        foreach (var furniture in house.Room.Objects.OfType<InteractiveObjectDefinition>())
        {
            if (IsSeat(furniture)) seats.Add(new Seat(house, furniture));
        }
    }

    public static bool IsSeat(InteractiveObjectDefinition furniture) =>
        furniture.Template == "chair" && furniture.Width == 1 && furniture.Height == 1 ||
        furniture.Template == "bench" && (furniture.Width == 2 && furniture.Height == 1 ||
            furniture.Width == 1 && furniture.Height == 2);

    public IReadOnlyList<Seat> All => seats;
    public IReadOnlyList<Seat> InRoom(string roomId) =>
        seats.Where(s => s.RoomId == roomId).ToArray();
    public Seat? Find(string roomId, string objectId) =>
        seats.FirstOrDefault(s => s.RoomId == roomId && s.ObjectId == objectId);
    public Seat? AtInteraction(GridPosition tile) =>
        seats.FirstOrDefault(s => s.InteractionTile == tile);

    public bool HasSeatFor(GridPosition tile, string personId)
    {
        foreach (var seat in seats)
        {
            if (seat.InteractionTile != tile) continue;
            if (!occupants.TryGetValue(seat, out var occupant) || occupant == personId) return true;
        }
        return false;
    }

    public bool TryClaim(Seat seat, string personId)
    {
        if (!seats.Contains(seat) || occupants.ContainsKey(seat)) return false;
        occupants.Add(seat, personId);
        return true;
    }

    public bool TryClaimAt(GridPosition tile, string personId, out Seat? seat)
    {
        foreach (var candidate in seats)
        {
            if (candidate.InteractionTile != tile) continue;
            if (!occupants.ContainsKey(candidate))
            {
                occupants.Add(candidate, personId);
                seat = candidate;
                return true;
            }
        }
        seat = null;
        return false;
    }

    public bool OwnedBy(Seat seat, string personId) =>
        occupants.TryGetValue(seat, out var occupant) && occupant == personId;

    public void Release(Seat seat, string personId)
    {
        if (occupants.TryGetValue(seat, out var occupant) && occupant == personId) occupants.Remove(seat);
    }
}

public sealed partial class Household
{
    private readonly SeatBook seats;
    private Seat? playerSeat;
    private double playerSeatX, playerSeatY;

    public bool PlayerSitting { get; private set; }
    public GridPosition? PlayerSeatPlace => playerSeat?.Place;

    public bool AtSeat() => seats.HasSeatFor(Player.Body.Tile, Player.Id);

    private void SitPlayer(Seat seat)
    {
        playerSeat = seat;
        PlayerSitting = true;
        playerSeatX = Player.Body.X;
        playerSeatY = Player.Body.Y;
    }

    private void StopSitting()
    {
        if (playerSeat is { } seat)
        {
            seats.Release(seat, Player.Id);
            playerSeat = null;
        }
        PlayerSitting = false;
    }

    // Sitting never moves the physical walker. Any real movement away from the
    // interaction marker is an ordinary cancellation of the seated activity.
    private void VerifyPlayerSeat()
    {
        if (!PlayerSitting) return;
        if (playerSeat is not { } seat || !seats.OwnedBy(seat, Player.Id) ||
            Player.Body.Tile != seat.InteractionTile ||
            Player.Body.X != playerSeatX || Player.Body.Y != playerSeatY)
            StopActivity();
    }

    private void RestorePlayerSitting(Seat seat)
    {
        playerSeat = seat;
        PlayerSitting = true;
        playerSeatX = Player.Body.X;
        playerSeatY = Player.Body.Y;
    }
}

public sealed partial class Resident
{
    private SeatBook? seatBook;
    private Seat? residentSeat;
    private int seatAttempts;

    internal void SetSeats(SeatBook book) => seatBook = book;
    private SeatBook SeatRegistry => seatBook ??= new SeatBook(map);

    public GridPosition? SeatPlace => residentSeat?.Place;
    public bool Sitting => residentSeat is not null;

    private bool HandLinked => world.Link is { } link && (link.Leader == Actor.Id || link.Follower == Actor.Id);

    internal void LeaveSeat()
    {
        if (residentSeat is { } seat)
        {
            SeatRegistry.Release(seat, Actor.Id);
            residentSeat = null;
        }
        seatAttempts = 0;
    }

    // Choose only from the resident's own home room, without inspecting
    // occupancy or reserving the seat. Availability is discovered on arrival.
    private bool TryChooseHomeSeat(out Seat? seat)
    {
        var homeSeats = SeatRegistry.InRoom(Profile.HomeRoomId);
        if (homeSeats.Count == 0)
        {
            seat = null;
            return false;
        }
        seat = homeSeats[0];
        return true;
    }

    // Called by Settle when the resident has physically reached a furniture
    // interaction marker. Claiming here is the only point where availability is
    // learned, so two residents heading for one seat cannot both occupy it.
    private bool SettleSeat()
    {
        var reached = SeatRegistry.AtInteraction(Actor.Body.Tile);
        if (reached is null || reached.RoomId != Profile.HomeRoomId) return false;
        if (SeatRegistry.TryClaim(reached, Actor.Id))
        {
            residentSeat = reached;
            seatAttempts = 0;
            pastimeUntil = now < 60 * Minute ? 60 * Minute : now + Preferences.VisitMinutes * Minute;
            lastGarden = pastimeUntil;
            Goal = IsChild ? "Sit for a bit" : "Take a seat";
            Reason = IsChild ? "A little rest indoors." : "Time to sit down for a while.";
            Wait(Task.Settle, 1);
            return true;
        }

        // The seat was taken while walking here. Look for another home seat or
        // continue with the ordinary garden-side relaxation, never double-book.
        var homeSeats = SeatRegistry.InRoom(Profile.HomeRoomId);
        seatAttempts = Math.Max(seatAttempts, 0) + 1;
        if (seatAttempts < homeSeats.Count)
        {
            var failed = -1;
            for (var i = 0; i < homeSeats.Count; i++)
                if (ReferenceEquals(homeSeats[i], reached)) { failed = i; break; }
            var next = homeSeats[(failed + 1 + homeSeats.Count) % homeSeats.Count];
            var attempt = seatAttempts;
            var goal = IsChild ? "Sit for a bit" : "Take a seat";
            Go(next.InteractionTile, Task.Settle, "home", goal,
                IsChild ? "A little rest indoors." : "Time to sit down for a while.");
            seatAttempts = Goal == goal ? attempt : 0;
            return true;
        }

        seatAttempts = 0;
        var familyTime = SeekCompany;
        var spot = garden;
        if (IsChild)
        {
            var beside = new GridPosition(garden.X + 1, garden.Y);
            if (map.CanEnter(beside)) spot = beside;
        }
        Go(spot, Task.Settle, "garden", familyTime ? "Wait for company" : IsChild ? "Count the flowers" : "Rest on the veranda",
            familyTime ? "Maybe we'll meet at home." : "Time for a change of scenery.");
        return true;
    }
}
