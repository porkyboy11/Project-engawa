namespace ProjectEngawa.Simulation;

// Doorway traffic is deliberately derived from durable state only (bodies,
// routes, links and existing yield timers), so loading a save in the middle of
// a doorway encounter resumes the same deterministic decisions.
public sealed partial class Resident
{
    private const int DoorTrafficRadius = 5;
    private const int HoldingSearchRadius = 4;
    private IReadOnlyList<Resident> residents = [];

    private bool hasHousemates;
    internal void SetResidents(IReadOnlyList<Resident> roster)
    {
        residents = roster;
        hasHousemates = roster.Any(r => r != this && r.HomeRoomId == HomeRoomId);
    }

    private static bool Centred(FreeWalker body, GridPosition tile) =>
        Math.Abs(body.X - tile.X - .5) < 1e-8 && Math.Abs(body.Y - tile.Y - .5) < 1e-8;

    private static bool OverlapsTile(FreeWalker body, GridPosition tile)
    {
        const double Epsilon = 1e-7;
        return body.X + FreeWalker.HalfSize > tile.X + Epsilon &&
               body.X - FreeWalker.HalfSize < tile.X + 1 - Epsilon &&
               body.Y + FreeWalker.HalfSize > tile.Y + Epsilon &&
               body.Y - FreeWalker.HalfSize < tile.Y + 1 - Epsilon;
    }

    private static GridPosition Inner(House house) => new(house.Door.X, house.Door.Y - 1);
    private static GridPosition Outer(House house) => new(house.Door.X, house.Door.Y + 1);

    private static bool Critical(House house, GridPosition tile) =>
        tile == house.Door || tile == Inner(house) || tile == Outer(house);

    private static bool TrafficRelevant(House house, GridPosition tile)
    {
        var door = house.Door;
        var dx = tile.X - door.X;
        var dy = tile.Y - door.Y;
        if (tile == door) return true;
        // The corridor extends two tiles inside (the doorway lane, not the table)
        // and five tiles outside, past the one-tile garden gate.
        if (dx == 0 && dy is >= -2 and <= DoorTrafficRadius) return true;
        return Math.Abs(dx) + Math.Abs(dy) <= 2;
    }

    private static bool NearAnyDoor(CoastalMap map, GridPosition tile)
    {
        foreach (var house in map.Houses)
            if (TrafficRelevant(house, tile)) return true;
        return false;
    }

    private (Resident Leader, Resident Follower)? ResidentPair()
    {
        if (world.Link is not { } link) return null;
        Resident? leader = null, follower = null;
        foreach (var resident in residents)
        {
            if (resident.Actor.Id == link.Leader) leader = resident;
            if (resident.Actor.Id == link.Follower) follower = resident;
        }
        return leader is not null && follower is not null ? (leader, follower) : null;
    }

    private bool TrySingleClaim(House house, out int progress)
    {
        progress = 0;
        if (Sleeping) return false;
        var body = Actor.Body;
        if (route.Count == 0) return false;
        if (OverlapsTile(body, house.Door)) return true;
        var tile = body.Tile;
        if (!TrafficRelevant(house, tile)) return false;
        progress = Math.Abs(tile.X - house.Door.X) + Math.Abs(tile.Y - house.Door.Y);
        return true;
    }

    private static bool TryPairClaim(House house, Resident leader, Resident follower, out int progress)
    {
        progress = int.MaxValue;
        var any = false;
        foreach (var member in new[] { leader, follower })
        {
            if (member.Sleeping) continue;
            var body = member.Actor.Body;
            int value;
            if (OverlapsTile(body, house.Door)) value = 0;
            else if (TrafficRelevant(house, body.Tile))
                value = Math.Abs(body.Tile.X - house.Door.X) + Math.Abs(body.Tile.Y - house.Door.Y);
            else continue;
            if (value < progress) progress = value;
            any = true;
        }
        return any;
    }

    private sealed record Claim(Resident Owner, bool Convoy, int Progress)
    {
        public int CompareTo(Claim other)
        {
            // A hand-linked pair moves as one unit through the door; freeing the
            // way for the pair keeps the trailing child out of the threshold too.
            if (Convoy != other.Convoy) return Convoy ? -1 : 1;
            var progressOrder = Progress.CompareTo(other.Progress);
            return progressOrder != 0 ? progressOrder
                : string.CompareOrdinal(Owner.Actor.Id, other.Owner.Actor.Id);
        }
    }

    private List<Claim> ClaimsFor(House house)
    {
        var claims = new List<Claim>(residents.Count);
        var pair = ResidentPair();
        foreach (var resident in residents)
        {
            if (resident.Sleeping) continue;
            if (pair is { } linked && ReferenceEquals(resident, linked.Follower)) continue;
            if (pair is { } convoy && ReferenceEquals(resident, convoy.Leader))
            {
                if (TryPairClaim(house, convoy.Leader, convoy.Follower, out var pairProgress))
                    claims.Add(new Claim(resident, true, pairProgress));
                continue;
            }
            if (resident.TrySingleClaim(house, out var progress))
                claims.Add(new Claim(resident, false, progress));
        }
        return claims;
    }

    private static Claim? Winner(List<Claim> claims)
    {
        Claim? best = null;
        foreach (var claim in claims)
            if (best is null || claim.CompareTo(best) < 0) best = claim;
        return best;
    }

    private static bool OnRoute(Resident resident, GridPosition tile)
    {
        foreach (var step in resident.route)
            if (step == tile) return true;
        return false;
    }

    private bool BodyOverlapsRoute(Resident resident)
    {
        foreach (var step in resident.route)
            if (OverlapsTile(Actor.Body, step)) return true;
        return false;
    }

    private static bool OccupiesOrApproaches(Resident resident, GridPosition tile)
    {
        if (OverlapsTile(resident.Actor.Body, tile)) return true;
        // A resident standing at a tile centre who merely intends to enter the
        // next tile has not claimed it yet; an in-progress half-tile step has.
        return resident.route.Count > 0 && resident.route.Peek() == tile &&
            !Centred(resident.Actor.Body, resident.Actor.Body.Tile);
    }

    private bool TileTakenByOther(GridPosition tile)
    {
        foreach (var resident in residents)
        {
            if (ReferenceEquals(resident, this)) continue;
            if (OccupiesOrApproaches(resident, tile)) return true;
        }
        if (player is not null && (OverlapsTile(player.Body, tile) || player.Body.Tile == tile)) return true;
        return false;
    }

    private bool BlockedByOtherAutonomous(GridPosition tile)
    {
        var pair = ResidentPair();
        foreach (var resident in residents)
        {
            if (ReferenceEquals(resident, this)) continue;
            if (pair is { } linked && ReferenceEquals(this, linked.Leader) && ReferenceEquals(resident, linked.Follower))
                continue;
            if (OccupiesOrApproaches(resident, tile)) return true;
        }
        return false;
    }

    private void WaitFor(GridPosition tile)
    {
        yieldingAt = tile;
        nextAction = now + (IsChild ? Second : Second / 2);
    }

    private bool ResolveDoorTraffic(GridPosition next)
    {
        if (residents.Count == 0) return false;
        var selfTile = Actor.Body.Tile;
        // Finish an already-started half-tile step before making a doorway
        // decision, otherwise a yield could freeze a body between two tiles.
        if (!Centred(Actor.Body, selfTile)) return false;
        House? door = null;
        foreach (var house in map.Houses)
        {
            if (OverlapsTile(Actor.Body, house.Door) || TrafficRelevant(house, selfTile) ||
                TrafficRelevant(house, next))
            {
                door = house;
                break;
            }
        }
        if (door is not { } houseUsing) return false;

        var claims = ClaimsFor(houseUsing);
        Claim? selfClaim = null;
        foreach (var claim in claims)
            if (ReferenceEquals(claim.Owner, this)) selfClaim = claim;
        var winner = Winner(claims);
        if (winner is null)
        {
            if (BlockedByOtherAutonomous(next))
            {
                WaitFor(next);
                return true;
            }
            return false;
        }

        if (ReferenceEquals(winner.Owner, this))
        {
            if (BlockedByOtherAutonomous(next))
            {
                WaitFor(next);
                return true;
            }
            return false;
        }

        var leader = winner.Owner;
        var affected = selfClaim is not null || Critical(houseUsing, next) || Critical(houseUsing, selfTile) ||
            OnRoute(leader, next) || OnRoute(leader, selfTile) ||
            OverlapsTile(leader.Actor.Body, next) ||
            (leader.route.Count > 0 && leader.route.Peek() == next);
        if (!affected)
        {
            if (BlockedByOtherAutonomous(next))
            {
                WaitFor(next);
                return true;
            }
            return false;
        }

        if (CanClearStep(houseUsing, leader, selfTile, next)) return false;

        var blocks = Critical(houseUsing, selfTile) || OnRoute(leader, selfTile) || BodyOverlapsRoute(leader);
        if (blocks && TryStepAside(houseUsing, leader)) return true;
        WaitFor(next);
        return true;
    }

    private bool CanClearStep(House house, Resident winner, GridPosition current, GridPosition next)
    {
        if (!map.CanEnter(next)) return false;
        if (TileTakenByOther(next)) return false;
        var winnerTile = winner.Actor.Body.Tile;
        var currentDistance = Math.Abs(current.X - winnerTile.X) + Math.Abs(current.Y - winnerTile.Y);
        var nextDistance = Math.Abs(next.X - winnerTile.X) + Math.Abs(next.Y - winnerTile.Y);
        if (nextDistance <= currentDistance) return false;
        var doorDistance = Math.Abs(current.X - house.Door.X) + Math.Abs(current.Y - house.Door.Y);
        var nextDoorDistance = Math.Abs(next.X - house.Door.X) + Math.Abs(next.Y - house.Door.Y);
        if (Critical(house, next)) return false;
        if (OnRoute(winner, next)) return nextDoorDistance > doorDistance;
        return nextDoorDistance >= doorDistance;
    }

    private bool TryStepAside(House house, Resident winner)
    {
        var body = Actor.Body;
        var current = body.Tile;
        if (!Centred(body, current)) return false;
        var originalGoal = route.Count > 0 ? route.Last() : (GridPosition?)null;
        if (originalGoal == current) originalGoal = null;
        var winnerTile = winner.Actor.Body.Tile;
        var winnerRoute = new HashSet<GridPosition>(winner.route);
        var neighbours = new (int X, int Y)[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        bool ClearBlocked(GridPosition tile) =>
            !map.CanEnter(tile) ||
            (tile == house.Door && current != house.Door) ||
            TileTakenByOther(tile) ||
            OverlapsTile(winner.Actor.Body, tile) ||
            (winner.route.Count > 0 && winner.route.Peek() == tile);

        var candidates = new List<GridPosition>();
        for (var dy = -HoldingSearchRadius; dy <= HoldingSearchRadius; dy++)
        for (var dx = -HoldingSearchRadius; dx <= HoldingSearchRadius; dx++)
        {
            if (dx == 0 && dy == 0) continue;
            var p = new GridPosition(current.X + dx, current.Y + dy);
            if (!map.CanEnter(p) || Critical(house, p)) continue;
            if (p == winnerTile || winnerRoute.Contains(p)) continue;
            if (ClearBlocked(p)) continue;
            candidates.Add(p);
        }
        candidates.Sort((a, b) =>
        {
            var da = Math.Abs(a.X - current.X) + Math.Abs(a.Y - current.Y);
            var db = Math.Abs(b.X - current.X) + Math.Abs(b.Y - current.Y);
            if (da != db) return da.CompareTo(db);
            var fa = Math.Abs(a.X - house.Door.X) + Math.Abs(a.Y - house.Door.Y);
            var fb = Math.Abs(b.X - house.Door.X) + Math.Abs(b.Y - house.Door.Y);
            if (fa != fb) return fb.CompareTo(fa);
            if (a.Y != b.Y) return a.Y.CompareTo(b.Y);
            return a.X.CompareTo(b.X);
        });

        var currentWinnerDistance = Math.Abs(current.X - winnerTile.X) + Math.Abs(current.Y - winnerTile.Y);
        var firstSteps = new List<GridPosition>();
        foreach (var (dx, dy) in neighbours)
        {
            var step = new GridPosition(current.X + dx, current.Y + dy);
            if (!map.CanEnter(step)) continue;
            if (step == house.Door && current != house.Door) continue;
            if (step == winnerTile || ClearBlocked(step)) continue;
            if (OverlapsTile(winner.Actor.Body, step)) continue;
            var distance = Math.Abs(step.X - winnerTile.X) + Math.Abs(step.Y - winnerTile.Y);
            if (distance <= currentWinnerDistance) continue;
            if (dx != 0 && dy != 0 &&
                (!map.CanEnter(new(current.X + dx, current.Y)) || !map.CanEnter(new(current.X, current.Y + dy))))
                continue;
            firstSteps.Add(step);
        }
        firstSteps.Sort((a, b) =>
        {
            var da = Math.Abs(a.X - current.X) + Math.Abs(a.Y - current.Y);
            var db = Math.Abs(b.X - current.X) + Math.Abs(b.Y - current.Y);
            if (da != db) return da.CompareTo(db);
            if (a.Y != b.Y) return a.Y.CompareTo(b.Y);
            return a.X.CompareTo(b.X);
        });
        if (firstSteps.Count == 0) return false;

        // One local flood from all safe exits, not one town-wide A* for
        // every combination of exit and holding square. Candidate ordering
        // breaks ties when two equally short routes are available.
        bool InRange(GridPosition p) => Math.Abs(p.X - current.X) <= HoldingSearchRadius &&
            Math.Abs(p.Y - current.Y) <= HoldingSearchRadius;
        var previous = new Dictionary<GridPosition, GridPosition> { [current] = current };
        var frontier = new Queue<GridPosition>(firstSteps);
        foreach (var first in firstSteps) previous[first] = current;
        while (frontier.Count > 0)
        {
            foreach (var holding in candidates)
            {
                if (!previous.ContainsKey(holding)) continue;
                var replacement = new List<GridPosition>();
                for (var at = holding; at != current; at = previous[at]) replacement.Add(at);
                replacement.Reverse();
                if (originalGoal is { } goal && goal != holding)
                {
                    var resume = GridPath.Find(holding, goal, map.CanEnter, map.Width * map.Height);
                    if (resume is null) return false;
                    replacement.AddRange(resume);
                }
                route.Clear();
                foreach (var step in replacement) route.Enqueue(step);
                yieldingAt = null;
                return true;
            }
            for (var count = frontier.Count; count > 0; count--)
            {
                var at = frontier.Dequeue();
                foreach (var (dx, dy) in neighbours)
                {
                    var step = new GridPosition(at.X + dx, at.Y + dy);
                    if (!InRange(step) || previous.ContainsKey(step) || ClearBlocked(step)) continue;
                    if (dx != 0 && dy != 0 &&
                        (ClearBlocked(new(at.X + dx, at.Y)) || ClearBlocked(new(at.X, at.Y + dy)))) continue;
                    previous[step] = at;
                    frontier.Enqueue(step);
                }
            }
        }
        return false;
    }

    private bool TryClearDoorway()
    {
        if (residents.Count == 0 || Sleeping || route.Count > 0) return false;
        var tile = Actor.Body.Tile;
        if (!Centred(Actor.Body, tile)) return false;
        House? door = null;
        foreach (var house in map.Houses)
        {
            if (OverlapsTile(Actor.Body, house.Door) || TrafficRelevant(house, tile))
            {
                door = house;
                break;
            }
        }
        if (door is not { } houseUsing) return false;

        Resident? requester = null;
        var claims = ClaimsFor(houseUsing);
        var winner = Winner(claims);
        if (winner is not null && ReferenceEquals(winner.Owner, this)) return false;
        if (winner is not null && !ReferenceEquals(winner.Owner, this) &&
            (OnRoute(winner.Owner, tile) || (winner.Convoy && Critical(houseUsing, tile))))
            requester = winner.Owner;
        if (requester is null)
        {
            var pair = ResidentPair();
            foreach (var resident in residents)
            {
                if (ReferenceEquals(resident, this) || resident.Sleeping || resident.route.Count == 0) continue;
                if (pair is { } linked && ReferenceEquals(resident, linked.Follower)) continue;
                if (!OnRoute(resident, tile)) continue;
                var nearDoor = TrafficRelevant(houseUsing, resident.Actor.Body.Tile) ||
                    TrafficRelevant(houseUsing, resident.route.Peek());
                if (!nearDoor) continue;
                requester = resident;
                break;
            }
        }
        if (requester is null) return false;
        return TryStepAside(houseUsing, requester);
    }
}
