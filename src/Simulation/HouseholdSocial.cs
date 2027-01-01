using System.Text.Json.Serialization;

namespace ProjectEngawa.Simulation;

public sealed partial class Household
{
    private const int GameMinute = SimulationClock.DefaultTicksPerGameMinute;
    private sealed record SocialPair(Resident First, Resident Second, string? Relation, bool Original)
    {
        public long LastChat { get; set; } = -1;
    }
    private sealed record HomeWalk(Resident Leader, Resident Follower, bool Original, long FirstOpportunity)
    {
        public long Next { get; set; } = FirstOpportunity;
    }
    private readonly List<SocialPair> socialPairs = [];
    private readonly List<HomeWalk> homeWalks = [];

    private void BuildSocialPairs()
    {
        // Build once from facts, never from who happens to be nearby. Keep only
        // one conversation opportunity even when someone has multiple roles.
        for (var i = 0; i < Residents.Count; i++)
        for (var j = i + 1; j < Residents.Count; j++)
        {
            var a = Residents[i];
            var b = Residents[j];
            var sharedHome = a.HomeRoomId == b.HomeRoomId;
            var original = a == Aki && b == Mio;
            var ties = Roster.Ties.Where(t => t.FromId == a.Actor.Id && t.ToId == b.Actor.Id ||
                t.FromId == b.Actor.Id && t.ToId == a.Actor.Id).ToArray();
            var relation = ties.OrderBy(t => t.Kind == "caregiver").FirstOrDefault();
            if (!sharedHome && relation == null) continue;
            var reverse = relation?.FromId == b.Actor.Id;
            socialPairs.Add(new(reverse ? b : a, reverse ? a : b, relation?.Kind, original));
            if (!sharedHome || ties.FirstOrDefault(t => t.Kind == "caregiver") is not { } care) continue;
            var leader = care.FromId == a.Actor.Id ? a : b;
            var child = leader == a ? b : a;
            // Stagger first invitations. A busy link doesn't consume a turn.
            var minute = original ? 42 : 30 + (homeWalks.Count * 7 % 25);
            homeWalks.Add(new(leader, child, original, minute * GameMinute));
        }
    }

    private void TryFamilyWalk()
    {
        for (var i = 0; i < homeWalks.Count; i++)
        {
            var walk = homeWalks[i];
            if (Elapsed < walk.Next || !walk.Leader.WalkHome(walk.Follower, walk.Original)) continue;
            FamilyWalks++;
            walk.Next = Elapsed + 720 * GameMinute;
            trail.Clear();
            // Round robin; the next available pair gets first refusal.
            homeWalks.RemoveAt(i);
            homeWalks.Add(walk);
            return;
        }
    }

    private void MeetHousematesAndRelatives()
    {
        foreach (var pair in socialPairs.OrderBy(p => p.LastChat))
        {
            var a = pair.First;
            var b = pair.Second;
            if (!World.Beside(a.Actor, b.Actor)) continue;
            var atHome = a.HomeRoomId == b.HomeRoomId && a.AtHomeOrStep && b.AtHomeOrStep;
            if (pair.Original)
            {
                if (!a.ReadyToChat || !b.ReadyToChat) continue;
            }
            else if (!a.CanExchangeGreeting || !b.CanExchangeGreeting ||
                (!atHome && (pair.Relation == null || !PublicMeeting(a, b)))) continue;
            a.Socialise(b, pair.Original, pair.Relation);
            pair.LastChat = Elapsed;
        }
    }

    // The original pair's next opportunity is the existing v1/v2 NextWalk.
    // Version 2 saves predating this index have no additional pair timing.
    private long OriginalNextWalk => homeWalks.Single(w => w.Original).Next;
    private sealed record PairTime(string First, string Second, long Tick);
    private sealed record SeededStart(string Id, double Hunger, double Thirst, LeisureProfile Leisure);
    private SeededStart[]? SeededStarts()
    {
        var optedIn = (content.Households ?? []).SelectMany(h => h?.Residents ?? [])
            .OfType<HouseholdResidentDefinition>().Where(r => r.VaryLeisure || r.VaryNeeds)
            .Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        return optedIn.Count == 0 ? null : Roster.Profiles.Where(p => optedIn.Contains(p.Id))
            .Select(p => new SeededStart(p.Id, p.StartHunger, p.StartThirst, p.Leisure)).ToArray();
    }
    private sealed record SocialState(PairTime[] Walks, PairTime[] Chats,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SeededStart[]? Starts);
    private SocialState? CaptureSocial()
    {
        var starts = SeededStarts();
        if (homeWalks.Count == 1 && socialPairs.Count == 1 && starts == null) return null;
        return new(homeWalks.Select(w => new PairTime(w.Leader.Actor.Id, w.Follower.Actor.Id, w.Next)).ToArray(),
            socialPairs.Select(p => new PairTime(p.First.Actor.Id, p.Second.Actor.Id, p.LastChat)).ToArray(), starts);
    }

    private void RestoreSocial(SocialState? state, long original)
    {
        homeWalks.Single(w => w.Original).Next = original;
        if (state == null)
        {
            if (homeWalks.Count > 1 || content.FamilyTies is { Count: > 0 } && socialPairs.Count > 1 || SeededStarts() != null)
                throw new InvalidDataException("Missing family timing.");
            return;
        }
        if (state.Walks?.Length != homeWalks.Count || state.Chats?.Length != socialPairs.Count)
            throw new InvalidDataException("Invalid social roster.");
        if (!(state.Starts ?? []).SequenceEqual(SeededStarts() ?? []))
            throw new InvalidDataException("The seeded resident profiles do not match this save.");
        var waiting = homeWalks.ToDictionary(w => (w.Leader.Actor.Id, w.Follower.Actor.Id));
        homeWalks.Clear();
        foreach (var entry in state.Walks)
        {
            if (entry == null || !waiting.Remove((entry.First, entry.Second), out var walk) ||
                entry.Tick < 0 || entry.Tick > Elapsed + 720 * GameMinute || walk.Original && entry.Tick != original)
                throw new InvalidDataException("Invalid walk opportunity.");
            walk.Next = entry.Tick;
            homeWalks.Add(walk);
        }
        foreach (var (pair, entry) in socialPairs.Zip(state.Chats))
        {
            if (entry == null || entry.First != pair.First.Actor.Id || entry.Second != pair.Second.Actor.Id ||
                entry.Tick < -1 || entry.Tick > Elapsed) throw new InvalidDataException("Invalid conversation history.");
            pair.LastChat = entry.Tick;
        }
    }
}
