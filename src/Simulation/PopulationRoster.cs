using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace ProjectEngawa.Simulation;

/// <summary>The compiled population of a town: built-in residents first, then authored
/// residents in household order, plus direct family/care ties. Kinship never changes
/// household membership or supply permissions. Optional seeded variation is derived
/// from the town seed, resident id and field only, so editing one person leaves every
/// other person's generated details untouched.</summary>
public sealed class PopulationRoster
{
    private const string SeedVersion = "population-roster-v1";
    private const int LeisureJitter = 8;
    private const int NoveltyJitter = 10;
    private const int VisitJitter = 8;
    private const int NeedsJitter = 8;

    private static readonly IReadOnlySet<string> TieKinds = new HashSet<string>(StringComparer.Ordinal)
    {
        "parent", "grandparent", "sibling", "partner", "caregiver"
    };

    private static readonly IReadOnlySet<string> SymmetricKinds = new HashSet<string>(StringComparer.Ordinal)
    {
        "sibling", "partner"
    };

    private readonly Dictionary<string, ResidentProfile> profilesById;
    private readonly HashSet<(string From, string Kind, string To)> facts;

    public IReadOnlyList<ResidentProfile> Profiles { get; }
    public IReadOnlyList<FamilyTie> Ties { get; }
    public IReadOnlyList<string> Warnings { get; }
    public int PopulationSeed { get; }

    private PopulationRoster(IReadOnlyList<ResidentProfile> profiles, IReadOnlyList<FamilyTie> ties,
        IReadOnlyList<string> warnings, int populationSeed)
    {
        Profiles = profiles;
        Ties = ties;
        Warnings = warnings;
        PopulationSeed = populationSeed;
        profilesById = new Dictionary<string, ResidentProfile>(StringComparer.Ordinal);
        foreach (var profile in profiles)
        {
            if (!string.IsNullOrEmpty(profile.Id)) profilesById.TryAdd(profile.Id, profile);
        }
        facts = new HashSet<(string, string, string)>();
        foreach (var tie in ties) facts.Add((tie.FromId, tie.Kind, tie.ToId));
    }

    public static PopulationRoster Compile(WorldContentDocument content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var errors = new List<string>();
        if (content.Households is { Count: > 0 }) errors.AddRange(HouseholdRules.Validate(content));
        var byId = new Dictionary<string, ResidentProfile>(StringComparer.Ordinal);
        var duplicateIds = new HashSet<string>(StringComparer.Ordinal);
        var profiles = BuildProfiles(content, byId, duplicateIds, out var hasThirdCottage);
        var ties = new List<FamilyTie>();
        ValidateTies(AllTies(content, hasThirdCottage), byId, duplicateIds, errors, ties);
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var warnings = BuildWarnings(profiles, byId, ties);
        return new PopulationRoster(profiles, ties, warnings, content.PopulationSeed);
    }

    /// <summary>Validation shared by WorldContentDocument.Validate and Compile.
    /// Only the family facts are checked here; households validate separately.</summary>
    public static IReadOnlyList<string> ValidateFamilies(WorldContentDocument content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var errors = new List<string>();
        var byId = new Dictionary<string, ResidentProfile>(StringComparer.Ordinal);
        var duplicateIds = new HashSet<string>(StringComparer.Ordinal);
        BuildProfiles(content, byId, duplicateIds, out var hasThirdCottage);
        var ties = new List<FamilyTie>();
        ValidateTies(AllTies(content, hasThirdCottage), byId, duplicateIds, errors, ties);
        return errors;
    }

    public bool HasTie(string fromId, string kind, string toId)
    {
        if (string.IsNullOrEmpty(fromId) || string.IsNullOrEmpty(kind) || string.IsNullOrEmpty(toId)) return false;
        if (SymmetricKinds.Contains(kind))
            return facts.Contains((fromId, kind, toId)) || facts.Contains((toId, kind, fromId));
        return facts.Contains((fromId, kind, toId));
    }

    /// <summary>Inspector wording for one resident: every direct fact with both
    /// participants' names and readable role names in both directions.</summary>
    public string Describe(string id)
    {
        if (string.IsNullOrEmpty(id) || !profilesById.ContainsKey(id)) return "No family ties.";
        var phrases = new List<string>();
        foreach (var tie in Ties)
        {
            if (tie.FromId != id && tie.ToId != id) continue;
            var fromName = NameOf(tie.FromId);
            var toName = NameOf(tie.ToId);
            phrases.Add(tie.Kind switch
            {
                "parent" => $"{fromName} (parent) → {toName} (child)",
                "grandparent" => $"{fromName} (grandparent) → {toName} (grandchild)",
                "sibling" => $"{fromName} and {toName} are siblings",
                "partner" => $"{fromName} and {toName} are partners",
                "caregiver" => $"{toName} is cared for by {fromName} (caregiver)",
                _ => $"{fromName} is {tie.Kind} of {toName}"
            });
        }
        return phrases.Count == 0 ? "No family ties." : "Family ties: " + string.Join("; ", phrases) + ".";
    }

    private string NameOf(string id)
    {
        if (!profilesById.TryGetValue(id, out var profile) || string.IsNullOrWhiteSpace(profile.Name)) return id;
        var sharedName = Profiles.Any(p => p.Id != id &&
            string.Equals(p.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
        return sharedName ? $"{profile.Name} ({profile.Id})" : profile.Name;
    }

    private static bool HasThirdCottage(WorldContentDocument content)
    {
        if (content.Town is not null)
            return content.Town.Cottages?.Any(c => c?.RoomId == ResidentProfiles.ThirdCottageRoomId) == true;
        return content.Rooms?.Any(r => r?.Id == ResidentProfiles.ThirdCottageRoomId) == true;
    }

    private static IEnumerable<FamilyTie> BuiltInTies(bool hasThirdCottage)
    {
        yield return new FamilyTie(ResidentProfiles.Aki.Id, "parent", ResidentProfiles.Mio.Id);
        yield return new FamilyTie(ResidentProfiles.Aki.Id, "caregiver", ResidentProfiles.Mio.Id);
        if (hasThirdCottage) yield return new FamilyTie(ResidentProfiles.Sachi.Id, "grandparent", ResidentProfiles.Hana.Id);
    }

    private static List<FamilyTie?> AllTies(WorldContentDocument content, bool hasThirdCottage)
    {
        var ties = new List<FamilyTie?>();
        foreach (var tie in BuiltInTies(hasThirdCottage)) ties.Add(tie);
        if (content.FamilyTies is not null)
            foreach (var tie in content.FamilyTies) ties.Add(tie);
        return ties;
    }

    private static List<ResidentProfile> BuildProfiles(WorldContentDocument content,
        Dictionary<string, ResidentProfile> byId, HashSet<string> duplicateIds, out bool hasThirdCottage)
    {
        var profiles = new List<ResidentProfile>();
        void Add(ResidentProfile profile)
        {
            if (!string.IsNullOrEmpty(profile.Id) && !byId.TryAdd(profile.Id, profile)) duplicateIds.Add(profile.Id);
            profiles.Add(profile);
        }

        Add(ResidentProfiles.Aki);
        Add(ResidentProfiles.Mio);
        hasThirdCottage = HasThirdCottage(content);
        if (hasThirdCottage)
        {
            Add(ResidentProfiles.Hana);
            Add(ResidentProfiles.Sachi);
        }
        if (content.Households is null) return profiles;

        foreach (var household in content.Households)
        {
            if (household?.Residents is not { } residents) continue;
            var authored = residents.Where(r => r is not null).Select(r => r!).ToArray();
            var ownerIds = authored.Select(r => r.Id ?? "").Where(id => id.Length > 0).ToArray();
            foreach (var resident in authored)
            {
                var id = resident.Id ?? "";
                var lifeStage = HouseholdRules.CanonicalLifeStage(resident.LifeStage);
                var interest = resident.Interest ?? "";
                var hunger = resident.Hunger;
                var thirst = resident.Thirst;
                if (resident.VaryNeeds)
                {
                    hunger = Math.Clamp(hunger + Jitter(content.PopulationSeed, id, "needs.hunger", NeedsJitter), 0, 100);
                    thirst = Math.Clamp(thirst + Jitter(content.PopulationSeed, id, "needs.thirst", NeedsJitter), 0, 100);
                }
                var leisure = resident.VaryLeisure
                    ? SeededLeisure(content.PopulationSeed, id, interest)
                    : BaseLeisure(interest);
                var garden = interest == "garden";
                var name = HouseholdRules.DisplayNameOf(resident);
                Add(new ResidentProfile(
                    id,
                    name,
                    household.RoomId ?? "",
                    resident.BedId ?? "",
                    hunger,
                    thirst,
                    leisure,
                    ownerIds,
                    Interest: garden ? "Tending the garden" : "Walking the shore",
                    DefaultGoal: garden ? "Check the garden" : "Enjoy the sea",
                    DefaultReason: garden ? "A quiet morning at home." : "I like the sound of the water.",
                    Appearance: resident.Appearance,
                    IsAuthored: true,
                    LifeStage: lifeStage,
                    Age: resident.Age,
                    Occupation: string.IsNullOrWhiteSpace(resident.Occupation) ? "" : resident.Occupation));
            }
        }
        return profiles;
    }

    private static LeisureProfile BaseLeisure(string interest) => interest == "garden"
        ? new LeisureProfile(60, 90, 50, 0, 35)
        : new LeisureProfile(90, 45, 60, 0, 40);

    // Variation stays inside the authored preference: a garden-lover remains much
    // fonder of the garden than the shore, and vice versa. Reading is not invented.
    private static LeisureProfile SeededLeisure(int seed, string id, string interest)
    {
        var basis = BaseLeisure(interest);
        var sea = Math.Clamp(basis.Sea + Jitter(seed, id, "leisure.sea", LeisureJitter), 0, 100);
        var gardenValue = Math.Clamp(basis.Garden + Jitter(seed, id, "leisure.garden", LeisureJitter), 0, 100);
        var novelty = Math.Clamp(basis.Novelty + Jitter(seed, id, "leisure.novelty", NoveltyJitter), 0, 100);
        var visit = Math.Clamp(basis.VisitMinutes + Jitter(seed, id, "leisure.visit", VisitJitter), 10, 60);
        return new LeisureProfile(sea, gardenValue, novelty, 0, visit);
    }

    // Include the seed in each draw. Adding it after the draw would move
    // everybody's hunger and thirst in lockstep as the seed changed.
    private static int Jitter(int seed, string id, string field, int radius)
    {
        var span = (ulong)(radius * 2 + 1);
        var input = FormattableString.Invariant($"{SeedVersion}|{seed}|{id}|{field}");
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        var value = BinaryPrimitives.ReadUInt64LittleEndian(hash);
        return (int)(value % span) - radius;
    }

    private static (string, string, string) FactKey(FamilyTie tie)
    {
        if (!SymmetricKinds.Contains(tie.Kind)) return (tie.FromId, tie.Kind, tie.ToId);
        var first = string.CompareOrdinal(tie.FromId, tie.ToId) <= 0 ? tie.FromId : tie.ToId;
        var second = string.Equals(first, tie.FromId, StringComparison.Ordinal) ? tie.ToId : tie.FromId;
        return (first, tie.Kind, second);
    }

    private static (string, string) PairKey(string a, string b) =>
        string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);

    private static void ValidateTies(IEnumerable<FamilyTie?> rawTies, IReadOnlyDictionary<string, ResidentProfile> byId,
        IReadOnlySet<string> duplicateIds, List<string> errors, List<FamilyTie> accepted)
    {
        var seen = new HashSet<(string, string, string)>();
        var valid = new List<FamilyTie>();
        foreach (var tie in rawTies)
        {
            if (tie is null)
            {
                errors.Add("World family ties contain a null entry.");
                continue;
            }
            var fromId = tie.FromId;
            var kind = tie.Kind;
            var toId = tie.ToId;
            var ok = true;
            if (string.IsNullOrWhiteSpace(fromId) || string.IsNullOrWhiteSpace(toId))
            {
                errors.Add("Family ties need both a fromId and a toId.");
                ok = false;
            }
            if (string.IsNullOrWhiteSpace(kind) || !TieKinds.Contains(kind))
            {
                errors.Add($"Unknown family tie kind '{kind ?? ""}'. Use parent, grandparent, sibling, partner or caregiver.");
                ok = false;
            }
            if (!string.IsNullOrWhiteSpace(fromId)) ok &= CheckEndpoint(fromId);
            if (!string.IsNullOrWhiteSpace(toId)) ok &= CheckEndpoint(toId);
            if (!string.IsNullOrWhiteSpace(fromId) && !string.IsNullOrWhiteSpace(toId) && fromId == toId)
            {
                errors.Add($"Resident '{NameOrId(fromId)}' cannot have a family tie to themselves.");
                ok = false;
            }
            if (!ok) continue;

            var key = FactKey(tie);
            if (!seen.Add(key))
            {
                errors.Add($"Duplicate family tie: {NameOrId(fromId)} is {kind} of {NameOrId(toId)}.");
                continue;
            }
            valid.Add(tie);

            bool CheckEndpoint(string id)
            {
                if (duplicateIds.Contains(id))
                {
                    errors.Add($"Family tie endpoint '{id}' is ambiguous because more than one resident uses that id.");
                    return false;
                }
                if (!byId.ContainsKey(id))
                {
                    var asName = byId.Values.Any(p => string.Equals(p.Name, id, StringComparison.OrdinalIgnoreCase));
                    errors.Add(asName
                        ? $"Family tie endpoint '{id}' is ambiguous: links must use a stable resident id, not a display name."
                        : $"Family tie '{kind}' references unknown resident '{id}'.");
                    return false;
                }
                return true;
            }

            string NameOrId(string residentId) =>
                byId.TryGetValue(residentId, out var profile) && !string.IsNullOrWhiteSpace(profile.Name)
                    ? profile.Name : residentId;
        }

        foreach (var tie in valid)
        {
            if (tie.Kind != "caregiver") continue;
            var caregiver = byId[tie.FromId];
            var dependant = byId[tie.ToId];
            if (caregiver.LifeStage is not ("adult" or "elder"))
                errors.Add($"Caregiver '{caregiver.Name}' ({caregiver.Id}) must be an adult or elder.");
            if (dependant.LifeStage is not ("child" or "teen"))
                errors.Add($"Dependant '{dependant.Name}' ({dependant.Id}) must be a child or teen.");
        }

        foreach (var group in valid
            .GroupBy(t => PairKey(t.FromId, t.ToId)))
        {
            var kinds = group.Select(t => t.Kind).Distinct(StringComparer.Ordinal).ToArray();
            if (kinds.Length < 2 || kinds.Length == 2 && kinds.Contains("caregiver") && !kinds.Contains("partner")) continue;
            var (first, second) = group.Key;
            var roles = string.Join(" and ", kinds);
            errors.Add($"Incompatible family roles between '{ByDisplayName(first)}' and '{ByDisplayName(second)}': {roles} cannot apply to the same pair.");
        }

        // Direct ancestry facts (parent and grandparent) must form an acyclic graph.
        var edges = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var tie in valid.Where(t => t.Kind is "parent" or "grandparent"))
        {
            if (!edges.TryGetValue(tie.FromId, out var next)) edges[tie.FromId] = next = [];
            if (!next.Contains(tie.ToId)) next.Add(tie.ToId);
        }
        if (edges.Count > 0)
        {
            var state = new Dictionary<string, int>(StringComparer.Ordinal);
            var path = new List<string>();
            var cycleFound = false;
            foreach (var id in byId.Keys)
            {
                if (!state.ContainsKey(id) && Visit(id)) break;
            }
            if (cycleFound) errors.Add($"Family ties contain an ancestry cycle: {string.Join(" -> ", path.Select(ByDisplayName))}.");

            bool Visit(string id)
            {
                state[id] = 1;
                path.Add(id);
                if (edges.TryGetValue(id, out var next))
                {
                    foreach (var child in next)
                    {
                        if (state.TryGetValue(child, out var childState) && childState == 1)
                        {
                            var start = path.IndexOf(child);
                            var cycle = path.Skip(start).Concat([child]).ToArray();
                            path.Clear();
                            path.AddRange(cycle);
                            cycleFound = true;
                            return true;
                        }
                        if ((!state.TryGetValue(child, out childState) || childState == 0) && Visit(child)) return true;
                    }
                }
                path.RemoveAt(path.Count - 1);
                state[id] = 2;
                return false;
            }
        }

        // Check the completed graph, not just earlier entries: a later parent
        // link may make a previous partner/sibling link inconsistent.
        foreach (var tie in valid.Where(t => SymmetricKinds.Contains(t.Kind)))
        {
            if (DescendsFrom(tie.FromId, tie.ToId) || DescendsFrom(tie.ToId, tie.FromId))
                errors.Add($"Incompatible {tie.Kind} tie: one of '{ByDisplayName(tie.FromId)}' and '{ByDisplayName(tie.ToId)}' is an ancestor of the other.");
        }
        accepted.AddRange(valid);

        bool DescendsFrom(string person, string ancestor)
        {
            var pending = new Stack<string>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            pending.Push(ancestor);
            while (pending.TryPop(out var id))
            {
                if (!visited.Add(id) || !edges.TryGetValue(id, out var children)) continue;
                if (children.Contains(person)) return true;
                foreach (var child in children) pending.Push(child);
            }
            return false;
        }

        string ByDisplayName(string residentId) =>
            byId.TryGetValue(residentId, out var profile) && !string.IsNullOrWhiteSpace(profile.Name)
                ? $"{profile.Name} ({residentId})" : residentId;
    }

    private static List<string> BuildWarnings(IReadOnlyList<ResidentProfile> profiles,
        IReadOnlyDictionary<string, ResidentProfile> byId, IReadOnlyList<FamilyTie> ties)
    {
        var warnings = new List<string>();
        foreach (var profile in profiles)
        {
            if (profile.Age <= 0) continue;
            var plausible = profile.LifeStage switch
            {
                "child" => profile.Age <= 12,
                "teen" => profile.Age is >= 13 and <= 17,
                "adult" => profile.Age is >= 18 and <= 64,
                "elder" => profile.Age >= 65,
                _ => true
            };
            if (!plausible)
                warnings.Add($"Review resident '{profile.Name}' ({profile.Id}): age {profile.Age} is unusual for life stage '{profile.LifeStage}'.");
        }
        foreach (var tie in ties)
        {
            if (tie.Kind is not ("parent" or "grandparent")) continue;
            if (!byId.TryGetValue(tie.FromId, out var ancestor) || !byId.TryGetValue(tie.ToId, out var descendant)) continue;
            if (ancestor.Age <= 0 || descendant.Age <= 0) continue;
            var minimumGap = tie.Kind == "parent" ? 12 : 24;
            if (ancestor.Age - descendant.Age >= minimumGap) continue;
            warnings.Add($"Review family tie: {ancestor.Name} (age {ancestor.Age}) is {tie.Kind} of {descendant.Name} (age {descendant.Age}); the age gap looks implausible.");
        }
        return warnings;
    }
}
