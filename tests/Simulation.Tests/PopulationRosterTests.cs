using System.Text.Json;
using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class PopulationRosterTests
{
    private const string Fourth = "fourth_cottage";
    private const string Fifth = "fifth_cottage";
    private static readonly JsonSerializerOptions Camel = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static readonly WorldContentDocument Generated = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static readonly RoomDefinition FourthRoom = ExtraRoom(Fourth);
    private static readonly RoomDefinition FifthRoom = ExtraRoom(Fifth);

    private static readonly HouseholdResidentDefinition Yui =
        new("yui", "Yui", "bed", 3, "garden", 72, 68);
    private static readonly HouseholdResidentDefinition Ren =
        new("ren", "Ren", "futon", 7, "shore", 55, 75);
    private sealed record Digest(double Hunger, double Thirst, LeisureProfile Leisure, string Home, string Bed,
        string Owners, int Age, string Stage, string Occupation);

    private static readonly HouseholdResidentDefinition Kaito =
        new("kaito", "Kaito", "bed", 4, "shore", 44, 52);

    private static RoomDefinition ExtraRoom(string id)
    {
        var template = Generated.Rooms.OfType<RoomDefinition>().Single(r => r.Id == "third_cottage");
        return new RoomDefinition(id, template.Width, template.Height, template.Objects.ToArray());
    }

    private static TownLayout ExtendedTown(TownLayout town, params (string RoomId, GridPosition Origin)[] extra)
    {
        var width = town.Ground[0].Length;
        var add = Math.Max(0, extra.Max(e => e.Origin.X + TownLayout.CottageWidth) - width);
        return town with
        {
            Ground = town.Ground.Select(row => row + new string('G', add)).ToArray(),
            Props = town.Props.Select(row => row + new string('.', add)).ToArray(),
            Cottages = [.. town.Cottages, .. extra.Select(e => new CottageSite(e.RoomId, e.Origin))]
        };
    }

    private static (TownLayout Town, RoomDefinition[] Rooms) Extras(bool includeFifth = false)
    {
        var width = Generated.Town!.Ground[0].Length;
        var sites = includeFifth
            ? new[] { (Fourth, new GridPosition(width + 2, 4)), (Fifth, new GridPosition(width + 16, 4)) }
            : new[] { (Fourth, new GridPosition(width + 2, 4)) };
        var rooms = Generated.Rooms.OfType<RoomDefinition>().Append(FourthRoom);
        if (includeFifth) rooms = rooms.Append(FifthRoom);
        return (ExtendedTown(Generated.Town!, sites), rooms.ToArray());
    }

    private static string TownJson(TownLayout town, IEnumerable<RoomDefinition?> interiors,
        object? households = null, object? familyTies = null, int? populationSeed = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["ground"] = town.Ground,
            ["props"] = town.Props,
            ["spawn"] = new { x = town.Spawn.X, y = town.Spawn.Y },
            ["beach"] = new { x = town.Beach.X, y = town.Beach.Y },
            ["cottages"] = town.Cottages.Select(c => new { roomId = c.RoomId, origin = new { x = c.Origin.X, y = c.Origin.Y } }).ToArray(),
            ["interiors"] = interiors.Where(r => r is not null).ToArray()
        };
        if (households is not null) payload["households"] = households;
        if (familyTies is not null) payload["familyTies"] = familyTies;
        if (populationSeed is not null) payload["populationSeed"] = populationSeed.Value;
        return JsonSerializer.Serialize(payload, Camel);
    }

    private static WorldContentDocument ContentWith(HouseholdDefinition[]? households = null, FamilyTie[]? ties = null,
        int? seed = null, bool includeFifth = false, bool passEmptyTies = false)
    {
        var (town, rooms) = Extras(includeFifth);
        object? tiePayload = ties ?? (passEmptyTies ? Array.Empty<FamilyTie>() : null);
        return WorldContentJson.WithTown(Generated, TownJson(town, rooms, households, tiePayload, seed));
    }

    private static WorldContentDocument FourthContent(params HouseholdResidentDefinition[] residents)
    {
        var list = residents.Length == 0 ? new[] { Yui, Ren } : residents;
        return ContentWith([new HouseholdDefinition(Fourth, 12, list)]);
    }

    private static string RawTownJson(TownLayout town, IEnumerable<RoomDefinition?> interiors,
        object? households, Action<JsonObject> edit)
    {
        var node = JsonNode.Parse(TownJson(town, interiors, households))!.AsObject();
        edit(node);
        return node.ToJsonString();
    }

    private static void AssertProfileFields(ResidentProfile expected, ResidentProfile actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.HomeRoomId, actual.HomeRoomId);
        Assert.Equal(expected.BedObjectId, actual.BedObjectId);
        Assert.Equal(expected.StartHunger, actual.StartHunger);
        Assert.Equal(expected.StartThirst, actual.StartThirst);
        Assert.Equal(expected.Leisure, actual.Leisure);
        Assert.Equal(expected.OwnerIds, actual.OwnerIds);
        Assert.Equal(expected.Interest, actual.Interest);
        Assert.Equal(expected.DefaultGoal, actual.DefaultGoal);
        Assert.Equal(expected.DefaultReason, actual.DefaultReason);
        Assert.Equal(expected.NearbyShoreSlot, actual.NearbyShoreSlot);
        Assert.Equal(expected.Appearance, actual.Appearance);
        Assert.Equal(expected.IsAuthored, actual.IsAuthored);
        Assert.Equal(expected.LifeStage, actual.LifeStage);
        Assert.Equal(expected.Age, actual.Age);
        Assert.Equal(expected.Occupation, actual.Occupation);
        Assert.Equal(expected.IsChild, actual.IsChild);
    }

    [Fact]
    public void DefaultWorldKeepsOldJsonAndCompilesBuiltInFamily()
    {
        var roster = PopulationRoster.Compile(Generated);
        Assert.Equal(["neighbour", "mio", "hana", "sachi"], roster.Profiles.Select(p => p.Id));
        var aki = roster.Profiles[0];
        var mio = roster.Profiles[1];
        var hana = roster.Profiles[2];
        var sachi = roster.Profiles[3];
        Assert.Equal(("adult", 0, ""), (aki.LifeStage, aki.Age, aki.Occupation));
        Assert.Equal(("child", 0, ""), (mio.LifeStage, mio.Age, mio.Occupation));
        Assert.True(mio.IsChild);
        Assert.False(aki.IsChild);
        Assert.Equal("adult", hana.LifeStage);
        Assert.Equal("elder", sachi.LifeStage);
        Assert.Equal(["neighbour", "mio"], aki.OwnerIds);
        Assert.Equal(["hana", "sachi"], hana.OwnerIds);

        Assert.Equal(
            [new FamilyTie("neighbour", "parent", "mio"),
             new FamilyTie("neighbour", "caregiver", "mio"),
             new FamilyTie("sachi", "grandparent", "hana")],
            roster.Ties);
        Assert.True(roster.HasTie("neighbour", "parent", "mio"));
        Assert.False(roster.HasTie("mio", "parent", "neighbour"));
        Assert.True(roster.HasTie("neighbour", "caregiver", "mio"));
        Assert.False(roster.HasTie("mio", "caregiver", "neighbour"));
        Assert.True(roster.HasTie("sachi", "grandparent", "hana"));
        Assert.False(roster.HasTie("hana", "grandparent", "sachi"));
        Assert.Empty(roster.Warnings);

        Assert.Contains("Aki", roster.Describe("mio"));
        Assert.Contains("Mio", roster.Describe("mio"));
        Assert.Contains("parent", roster.Describe("mio"));
        Assert.Contains("child", roster.Describe("mio"));
        Assert.Contains("caregiver", roster.Describe("mio"));
        Assert.Contains("Aki", roster.Describe("neighbour"));
        Assert.Contains("Mio", roster.Describe("neighbour"));
        Assert.Contains("Sachi", roster.Describe("hana"));
        Assert.Contains("Hana", roster.Describe("hana"));
        Assert.Contains("grandparent", roster.Describe("hana"));
        Assert.Contains("grandchild", roster.Describe("hana"));
        Assert.Equal("No family ties.", roster.Describe("unknown"));

        var json = WorldContentJson.Write(Generated);
        Assert.DoesNotContain("\"familyTies\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"populationSeed\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"lifeStage\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"varyLeisure\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"varyNeeds\"", json, StringComparison.Ordinal);
        Assert.Equal(json, WorldContentJson.Write(WorldContentJson.Read(json)));

        var defaultTown = WorldContentJson.WithTown(Generated, TownJson(Generated.Town!, Generated.Rooms));
        Assert.Null(defaultTown.FamilyTies);
        Assert.Equal(0, defaultTown.PopulationSeed);
        Assert.Equal(json, WorldContentJson.Write(defaultTown));
    }

    [Fact]
    public void TwoRoomWorldHasOnlyOriginalFamily()
    {
        var third = ResidentProfiles.ThirdCottageRoomId;
        var town = Generated.Town!;
        Assert.Contains(town.Cottages, c => c.RoomId == third);
        var twoRoom = Generated with
        {
            Town = town with { Cottages = town.Cottages.Where(c => c.RoomId != third).ToArray() }
        };
        var roster = PopulationRoster.Compile(twoRoom);
        Assert.Equal(["neighbour", "mio"], roster.Profiles.Select(p => p.Id));
        Assert.Equal(
            [new FamilyTie("neighbour", "parent", "mio"), new FamilyTie("neighbour", "caregiver", "mio")],
            roster.Ties);
        Assert.False(roster.HasTie("sachi", "grandparent", "hana"));
        var broken = twoRoom with { FamilyTies = [new FamilyTie("neighbour", "sibling", "hana")] };
        Assert.Throws<InvalidDataException>(() => PopulationRoster.Compile(broken));
        Assert.NotEmpty(broken.Validate());
    }

    [Fact]
    public void SnapshotReadsFamilyFieldsSeedAndClearsStaleValuesWhenOmitted()
    {
        var (town, rooms) = Extras();
        var ren = Ren with { LifeStage = "child", Age = 9, Occupation = "student" };
        var households = new[] { new HouseholdDefinition(Fourth, 12, [Yui, ren]) };
        var withFields = WorldContentJson.WithTown(Generated, TownJson(town, rooms, households,
            new[] { new FamilyTie("yui", "caregiver", "ren") }, 17));
        Assert.Equal(17, withFields.PopulationSeed);
        var tie = Assert.Single(withFields.FamilyTies!);
        Assert.Equal(new FamilyTie("yui", "caregiver", "ren"), tie);

        var roster = PopulationRoster.Compile(withFields);
        Assert.Equal(17, roster.PopulationSeed);
        Assert.True(roster.HasTie("yui", "caregiver", "ren"));
        Assert.False(roster.HasTie("ren", "caregiver", "yui"));
        var child = roster.Profiles.Single(p => p.Id == "ren");
        Assert.Equal(("child", 9, "student"), (child.LifeStage, child.Age, child.Occupation));
        Assert.True(child.IsChild);
        Assert.Contains("Yui", roster.Describe("ren"));
        Assert.Contains("Ren", roster.Describe("yui"));
        Assert.Contains("caregiver", roster.Describe("ren"));
        Assert.Contains("cared for by", roster.Describe("ren"));

        var written = WorldContentJson.Write(withFields);
        Assert.Contains("\"familyTies\"", written, StringComparison.Ordinal);
        Assert.Contains("\"populationSeed\": 17", written, StringComparison.Ordinal);
        Assert.Contains("\"lifeStage\": \"child\"", written, StringComparison.Ordinal);
        Assert.Contains("\"age\": 9", written, StringComparison.Ordinal);
        Assert.Contains("\"occupation\": \"student\"", written, StringComparison.Ordinal);
        var roundTrip = WorldContentJson.Read(written);
        Assert.Equal(written, WorldContentJson.Write(roundTrip));
        Assert.Equal(new FamilyTie("yui", "caregiver", "ren"), Assert.Single(roundTrip.FamilyTies!));
        Assert.Equal(17, roundTrip.PopulationSeed);

        // The next snapshot leaves the optional family fields out: old links and the old seed are stale.
        var cleared = WorldContentJson.WithTown(withFields, TownJson(town, rooms, households));
        Assert.Null(cleared.FamilyTies);
        Assert.Equal(0, cleared.PopulationSeed);
        var clearedRoster = PopulationRoster.Compile(cleared);
        Assert.False(clearedRoster.HasTie("yui", "caregiver", "ren"));
        var clearedJson = WorldContentJson.Write(cleared);
        Assert.DoesNotContain("\"familyTies\"", clearedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"populationSeed\"", clearedJson, StringComparison.Ordinal);

        // Explicit empty arrays, zero seeds and adult defaults normalize away too.
        var empty = WorldContentJson.WithTown(Generated, RawTownJson(town, rooms, null, node =>
        {
            node["familyTies"] = new JsonArray();
            node["populationSeed"] = 0;
        }));
        Assert.Null(empty.FamilyTies);
        Assert.Equal(0, empty.PopulationSeed);
        var baseline = ContentWith(passEmptyTies: true, seed: 0);
        Assert.Null(baseline.FamilyTies);
        Assert.Equal(WorldContentJson.Write(ContentWith()), WorldContentJson.Write(baseline));

        // Invalid root JSON types are rejected with InvalidDataException.
        foreach (var bad in new Action<JsonObject>[]
        {
            node => node["familyTies"] = "not-an-array",
            node => node["familyTies"] = new JsonObject(),
            node => node["familyTies"] = new JsonArray(new JsonObject
                { ["fromId"] = "neighbour", ["kind"] = "sibling", ["toId"] = "neighbour" }),
            node => node["familyTies"] = new JsonArray(new JsonObject
                { ["fromId"] = "neighbour", ["kind"] = "parent" }),
            node => node["familyTies"] = new JsonArray((JsonNode?)null),
            node => node["populationSeed"] = "many",
            node => node["populationSeed"] = 1.5,
            node => node["populationSeed"] = true
        })
        {
            var raw = RawTownJson(town, rooms, null, bad);
            Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated, raw));
        }

        var nullable = WorldContentJson.WithTown(Generated, RawTownJson(town, rooms, null, node =>
        {
            node["familyTies"] = null;
            node["populationSeed"] = null;
        }));
        Assert.Null(nullable.FamilyTies);
        Assert.Equal(0, nullable.PopulationSeed);
    }

    [Fact]
    public void OptionalResidentDefaultsAreOmittedAndBoundsAreValidated()
    {
        var baseline = ContentWith([new HouseholdDefinition(Fourth, 12, [Yui, Ren])]);
        var withExplicitDefaults = ContentWith([new HouseholdDefinition(Fourth, 12,
            [Yui with { LifeStage = "adult", Age = 0, Occupation = "", VaryLeisure = false, VaryNeeds = false }, Ren])],
            []);
        Assert.Equal(WorldContentJson.Write(baseline), WorldContentJson.Write(withExplicitDefaults));
        Assert.Null(withExplicitDefaults.FamilyTies);
        Assert.Equal(0, withExplicitDefaults.PopulationSeed);

        var authored = ContentWith([new HouseholdDefinition(Fourth, 12,
            [Yui with { LifeStage = "elder", Age = 80, Occupation = "Fisher", VaryLeisure = true, VaryNeeds = true }, Ren])], seed: -4);
        var written = WorldContentJson.Write(authored);
        Assert.Contains("\"lifeStage\": \"elder\"", written, StringComparison.Ordinal);
        Assert.Contains("\"age\": 80", written, StringComparison.Ordinal);
        Assert.Contains("\"occupation\": \"Fisher\"", written, StringComparison.Ordinal);
        Assert.Contains("\"varyLeisure\": true", written, StringComparison.Ordinal);
        Assert.Contains("\"varyNeeds\": true", written, StringComparison.Ordinal);
        Assert.Contains("\"populationSeed\": -4", written, StringComparison.Ordinal);
        var roundTrip = WorldContentJson.Read(written);
        var yui = roundTrip.Households![0]!.Residents![0]!;
        Assert.Equal(("elder", 80, "Fisher", true, true),
            (yui.LifeStage, yui.Age, yui.Occupation, yui.VaryLeisure, yui.VaryNeeds));
        Assert.Equal(-4, roundTrip.PopulationSeed);

        foreach (var stage in new[] { "child", "teen", "adult", "elder" })
        {
            var profile = PopulationRoster.Compile(FourthContent(Yui with { LifeStage = stage }, Ren))
                .Profiles.Single(p => p.Id == "yui");
            Assert.Equal(stage, profile.LifeStage);
            Assert.Equal(stage == "child", profile.IsChild);
        }
        foreach (var invalid in new[] { "", "Adult", "baby", "senior", " " })
        {
            var content = baseline with
            {
                Households = [new HouseholdDefinition(Fourth, 12, [Yui with { LifeStage = invalid }, Ren])]
            };
            Assert.Throws<InvalidDataException>(() => PopulationRoster.Compile(content));
            Assert.NotEmpty(content.Validate());
            Assert.Throws<InvalidDataException>(() => WorldContentJson.Write(content));
        }

        foreach (var age in new[] { 0, 5, 12, 18, 60, 120 })
        {
            var profile = PopulationRoster.Compile(FourthContent(Yui with { Age = age }, Ren))
                .Profiles.Single(p => p.Id == "yui");
            Assert.Equal(age, profile.Age);
        }
        foreach (var age in new[] { -1, 1, 4, 121, 200, int.MinValue, int.MaxValue })
        {
            var content = baseline with
            {
                Households = [new HouseholdDefinition(Fourth, 12, [Yui with { Age = age }, Ren])]
            };
            Assert.Throws<InvalidDataException>(() => PopulationRoster.Compile(content));
            Assert.NotEmpty(content.Validate());
        }

        // Wrong JSON types for the optional resident fields are rejected.
        var (town, rooms) = Extras();
        var households = new[] { new HouseholdDefinition(Fourth, 12, [Yui, Ren]) };
        foreach (var bad in new Action<JsonObject>[]
        {
            node => node["households"]![0]!["residents"]![0]!["varyLeisure"] = "yes",
            node => node["households"]![0]!["residents"]![0]!["age"] = "nine",
            node => node["households"]![0]!["residents"]![0]!["lifeStage"] = 3
        })
        {
            var raw = RawTownJson(town, rooms, households, bad);
            Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated, raw));
        }

        var ren = Ren with { LifeStage = "child", Age = 9 };
        var beginner = FourthContent(Yui with { VaryLeisure = true, VaryNeeds = true }, ren);
        Assert.Empty(beginner.Validate());
    }

    [Fact]
    public void FamilyTieValidationRejectsBadFactsAndAllowsCompatibleRoles()
    {
        var childRen = Ren with { LifeStage = "child", Age = 9 };
        var baseContent = FourthContent(Yui, childRen);

        InvalidDataException Rejects(FamilyTie[] ties, string? expected = null, WorldContentDocument? content = null)
        {
            var broken = (content ?? baseContent) with { FamilyTies = ties };
            var error = Assert.Throws<InvalidDataException>(() => PopulationRoster.Compile(broken));
            if (expected is not null) Assert.Contains(expected, error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.NotEmpty(broken.Validate());
            Assert.Throws<InvalidDataException>(() => WorldContentJson.Write(broken));
            return error;
        }

        Rejects([new FamilyTie("yui", "sibling", "yui")], "themselves");
        Rejects([new FamilyTie("yui", "sibling", "nobody")], "unknown");
        Rejects([new FamilyTie("yui", "friend", "ren")], "unknown family tie kind");
        Rejects([new FamilyTie("", "sibling", "ren")], "fromId");
        Rejects([new FamilyTie("yui", "sibling", "Yui")], "ambiguous");
        Rejects([new FamilyTie("yui", "parent", "ren"), new FamilyTie("yui", "parent", "ren")], "duplicate");
        Rejects([new FamilyTie("yui", "sibling", "ren"), new FamilyTie("ren", "sibling", "yui")], "duplicate");
        Rejects([new FamilyTie("yui", "partner", "ren"), new FamilyTie("ren", "partner", "yui")], "duplicate");
        Rejects([new FamilyTie("yui", "parent", "ren"), new FamilyTie("ren", "parent", "yui")], "cycle");
        Rejects([new FamilyTie("yui", "parent", "ren"), new FamilyTie("ren", "grandparent", "yui")], "cycle");
        Rejects([new FamilyTie("yui", "grandparent", "ren"), new FamilyTie("ren", "parent", "yui")], "cycle");
        Rejects([new FamilyTie("yui", "partner", "ren"), new FamilyTie("yui", "parent", "ren")], "incompatible");
        Rejects([new FamilyTie("yui", "partner", "ren"), new FamilyTie("yui", "caregiver", "ren")], "incompatible");
        Rejects([new FamilyTie("yui", "partner", "ren"), new FamilyTie("ren", "grandparent", "yui")], "incompatible");
        Rejects([new FamilyTie("yui", "partner", "ren"), new FamilyTie("yui", "sibling", "ren")], "incompatible");
        Rejects([new FamilyTie("yui", "partner", "hana"), new FamilyTie("yui", "parent", "sachi")], "ancestor");
        Rejects([new FamilyTie("yui", "sibling", "ren"), new FamilyTie("ren", "parent", "yui")], "incompatible");
        Rejects([new FamilyTie("yui", "parent", "ren"), new FamilyTie("yui", "grandparent", "ren")], "incompatible");
        Rejects([new FamilyTie("ren", "caregiver", "yui")], "adult or elder");
        Rejects([new FamilyTie("yui", "caregiver", "hana")], "child or teen");
        Rejects([new FamilyTie("yui", "caregiver", "neighbour")], "child or teen");
        Rejects([new FamilyTie("neighbour", "parent", "mio")], "duplicate");
        Rejects([new FamilyTie("mio", "parent", "neighbour")], "cycle");
        Rejects([new FamilyTie("sachi", "caregiver", "hana")], "child or teen");

        // Null entries and bad root snapshot ties are rejected, not ignored.
        var nullTie = baseContent with { FamilyTies = [null!] };
        Assert.Throws<InvalidDataException>(() => PopulationRoster.Compile(nullTie));
        Assert.NotEmpty(nullTie.Validate());
        var (town, rooms) = Extras();
        var badSnapshot = RawTownJson(town, rooms, null, node =>
            node["familyTies"] = new JsonArray(new JsonObject
                { ["fromId"] = "yui", ["kind"] = "parent", ["toId"] = "yui" }));
        Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated, badSnapshot));

        // Compatible roles on the same pair are allowed, as are multiple caregivers.
        void Compiles(FamilyTie[] ties, HouseholdResidentDefinition[] residents)
        {
            var content = FourthContent(residents) with { FamilyTies = ties };
            Assert.Empty(content.Validate());
            var roster = PopulationRoster.Compile(content);
            Assert.Equal(ties.Length + (content.Town!.Cottages.Any(c => c.RoomId == ResidentProfiles.ThirdCottageRoomId) ? 3 : 2),
                roster.Ties.Count);
        }
        Compiles([new FamilyTie("yui", "parent", "ren"), new FamilyTie("yui", "caregiver", "ren")], [Yui, childRen]);
        Compiles([new FamilyTie("yui", "grandparent", "ren"), new FamilyTie("yui", "caregiver", "ren")], [Yui, childRen]);
        Compiles([new FamilyTie("yui", "sibling", "ren"), new FamilyTie("yui", "caregiver", "ren")], [Yui, childRen]);
        Compiles([new FamilyTie("yui", "parent", "ren")], [Yui, Ren]);
        Compiles([new FamilyTie("hana", "sibling", "yui")], [Yui, Ren]);

        // Two same-named residents still resolve by their stable ids, never by a guessed name.
        var sameNameContent = FourthContent(Yui with { Name = "Same" }, childRen with { Name = "Same" }) with
        {
            FamilyTies = [new FamilyTie("yui", "sibling", "ren")]
        };
        var sameNameRoster = PopulationRoster.Compile(sameNameContent);
        Assert.True(sameNameRoster.HasTie("yui", "sibling", "ren"));
        Assert.True(sameNameRoster.HasTie("ren", "sibling", "yui"));
        Assert.Contains("Same (yui)", sameNameRoster.Describe("ren"));
        Assert.Contains("Same (ren)", sameNameRoster.Describe("yui"));
        Assert.Contains("sibling", sameNameRoster.Describe("yui"));

        // A different cottage's adult can share caregiving for the same child.
        var twoHomes = ContentWith(
            [new HouseholdDefinition(Fourth, 12, [Yui, childRen]), new HouseholdDefinition(Fifth, 6, [Kaito])],
            [new FamilyTie("yui", "caregiver", "ren"), new FamilyTie("kaito", "caregiver", "ren")], includeFifth: true);
        Assert.Empty(twoHomes.Validate());
        var caregivers = PopulationRoster.Compile(twoHomes);
        Assert.True(caregivers.HasTie("yui", "caregiver", "ren"));
        Assert.True(caregivers.HasTie("kaito", "caregiver", "ren"));
    }

    [Fact]
    public void HasTieIsSymmetricForSiblingsAndPartnersAndDescribeUsesNamesAndRoles()
    {
        var childRen = Ren with { LifeStage = "child", Age = 9 };
        var content = ContentWith(
            [new HouseholdDefinition(Fourth, 12, [Yui, childRen]), new HouseholdDefinition(Fifth, 6, [Kaito])],
            [
                new FamilyTie("yui", "parent", "ren"),
                new FamilyTie("yui", "caregiver", "ren"),
                new FamilyTie("hana", "sibling", "yui"),
                new FamilyTie("kaito", "partner", "yui")
            ], includeFifth: true);
        Assert.Empty(content.Validate());
        var roster = PopulationRoster.Compile(content);

        Assert.True(roster.HasTie("yui", "parent", "ren"));
        Assert.False(roster.HasTie("ren", "parent", "yui"));
        Assert.True(roster.HasTie("yui", "caregiver", "ren"));
        Assert.False(roster.HasTie("ren", "caregiver", "yui"));
        Assert.True(roster.HasTie("hana", "sibling", "yui"));
        Assert.True(roster.HasTie("yui", "sibling", "hana"));
        Assert.True(roster.HasTie("kaito", "partner", "yui"));
        Assert.True(roster.HasTie("yui", "partner", "kaito"));
        Assert.False(roster.HasTie("yui", "partner", "ren"));
        Assert.False(roster.HasTie("yui", "caregiver", "kaito"));
        Assert.True(roster.HasTie("sachi", "grandparent", "hana"));
        Assert.False(roster.HasTie("hana", "grandparent", "sachi"));
        Assert.False(roster.HasTie("", "parent", "mio"));
        Assert.False(roster.HasTie("neighbour", "", "mio"));

        var renText = roster.Describe("ren");
        Assert.Contains("Yui", renText);
        Assert.Contains("Ren", renText);
        Assert.Contains("parent", renText);
        Assert.Contains("child", renText);
        Assert.Contains("caregiver", renText);
        Assert.Contains("cared for by", renText);
        Assert.DoesNotContain("Kaito", renText);
        Assert.DoesNotContain("Hana", renText);

        var yuiText = roster.Describe("yui");
        Assert.Contains("Ren", yuiText);
        Assert.Contains("parent", yuiText);
        Assert.Contains("Hana", yuiText);
        Assert.Contains("sibling", yuiText);
        Assert.Contains("Kaito", yuiText);
        Assert.Contains("partner", yuiText);

        var hanaText = roster.Describe("hana");
        Assert.Contains("Sachi", hanaText);
        Assert.Contains("grandparent", hanaText);
        Assert.Contains("grandchild", hanaText);
        Assert.Contains("Yui", hanaText);
        Assert.Contains("sibling", hanaText);

        var kaitoText = roster.Describe("kaito");
        Assert.Contains("Yui", kaitoText);
        Assert.Contains("partner", kaitoText);

        var noFamily = PopulationRoster.Compile(ContentWith());
        Assert.Equal("No family ties.", noFamily.Describe("yui"));
        Assert.DoesNotContain("Aki", noFamily.Describe("yui"));
    }

    [Fact]
    public void SeedingIsDeterministicOptInAndIndependentOfOtherResidentsAndOrder()
    {
        Digest Dump(PopulationRoster roster, string id)
        {
            var p = roster.Profiles.Single(x => x.Id == id);
            return new Digest(p.StartHunger, p.StartThirst, p.Leisure, p.HomeRoomId, p.BedObjectId,
                string.Join(",", p.OwnerIds), p.Age, p.LifeStage, p.Occupation);
        }

        var varyBoth = Yui with { VaryLeisure = true, VaryNeeds = true };
        var content = FourthContent(varyBoth, Ren);
        var seed7a = PopulationRoster.Compile(content with { PopulationSeed = 7 });
        var seed7b = PopulationRoster.Compile(content with { PopulationSeed = 7 });
        var seed8 = PopulationRoster.Compile(content with { PopulationSeed = 8 });

        foreach (var id in new[] { "neighbour", "mio", "hana", "sachi", "yui", "ren" })
            Assert.Equal(Dump(seed7a, id), Dump(seed7b, id));

        // Only opted-in fields change with the seed.
        var yui7 = Dump(seed7a, "yui");
        var yui8 = Dump(seed8, "yui");
        Assert.NotEqual(yui7.Leisure, yui8.Leisure);
        Assert.NotEqual((yui7.Hunger, yui7.Thirst), (yui8.Hunger, yui8.Thirst));
        Assert.Equal(("Yui", Fourth, "bed", 3, true, "adult", 0, ""),
            (seed7a.Profiles.Single(p => p.Id == "yui") is var p7
                ? (p7.Name, p7.HomeRoomId, p7.BedObjectId, p7.Appearance, p7.IsAuthored, p7.LifeStage, p7.Age, p7.Occupation)
                : default));
        Assert.Equal(Dump(seed7a, "ren"), Dump(seed8, "ren"));
        Assert.Equal(Dump(seed7a, "neighbour"), Dump(seed8, "neighbour"));
        Assert.Equal(Dump(seed7a, "mio"), Dump(seed8, "mio"));
        // Addressed by id, changing the display name never rerolls seeded details.
        var renamed = PopulationRoster.Compile((content with { PopulationSeed = 7 }) with
        {
            Households = [new HouseholdDefinition(Fourth, 12, [varyBoth with { Name = "Yui Different" }, Ren])]
        });
        var renamedDigest = Dump(renamed, "yui");
        Assert.Equal((yui7.Hunger, yui7.Thirst, yui7.Leisure), (renamedDigest.Hunger, renamedDigest.Thirst, renamedDigest.Leisure));

        // VaryLeisure stays within the chosen preference and never invents reading.
        var leisureOnly = FourthContent(varyBoth with { VaryNeeds = false, VaryLeisure = true }, Ren);
        for (var seed = -2; seed <= 12; seed++)
        {
            var profile = PopulationRoster.Compile(leisureOnly with { PopulationSeed = seed }).Profiles.Single(p => p.Id == "yui");
            Assert.True(profile.Leisure.Garden > profile.Leisure.Sea);
            Assert.Equal(0, profile.Leisure.Reading);
            Assert.Equal((72, 68), (profile.StartHunger, profile.StartThirst));
            Assert.InRange(profile.Leisure.Garden, 0, 100);
            Assert.InRange(profile.Leisure.Sea, 0,100);
            Assert.InRange(profile.Leisure.VisitMinutes, 10, 60);
        }
        var shoreLeisure = PopulationRoster.Compile(FourthContent(
            Ren with { VaryLeisure = true, VaryNeeds = false }, Yui) with { PopulationSeed = 3 });
        var shoreProfile = shoreLeisure.Profiles.Single(p => p.Id == "ren");
        Assert.True(shoreProfile.Leisure.Sea > shoreProfile.Leisure.Garden);
        Assert.Equal((55, 75), (shoreProfile.StartHunger, shoreProfile.StartThirst));

        // VaryNeeds changes only starting needs and clamps to the legal range.
        var needsOnly = FourthContent(varyBoth with { VaryLeisure = false, VaryNeeds = true }, Ren);
        var needs7 = PopulationRoster.Compile(needsOnly with { PopulationSeed = 7 }).Profiles.Single(p => p.Id == "yui");
        var needs8 = PopulationRoster.Compile(needsOnly with { PopulationSeed = 8 }).Profiles.Single(p => p.Id == "yui");
        Assert.NotEqual((needs7.StartHunger, needs7.StartThirst), (needs8.StartHunger, needs8.StartThirst));
        Assert.Equal(needs7.Leisure, needs8.Leisure);
        Assert.Equal(needs7.Leisure, PopulationRoster.Compile(FourthContent(Yui, Ren))
            .Profiles.Single(p => p.Id == "yui").Leisure);
        foreach (var seed in new[] { 0, 1, 2, 50, int.MinValue, int.MaxValue })
        {
            foreach (var resident in new[]
            {
                Yui with { Hunger = 0, Thirst = 100, VaryNeeds = true },
                Yui with { Hunger = 100, Thirst = 0, VaryNeeds = true }
            })
            {
                var profile = PopulationRoster.Compile(FourthContent(resident, Ren) with { PopulationSeed = seed })
                    .Profiles.Single(p => p.Id == "yui");
                Assert.InRange(profile.StartHunger, 0, 100);
                Assert.InRange(profile.StartThirst, 0, 100);
            }
        }

        // Adding or reordering people does not reroll existing residents' generated fields.
        (double Hunger, double Thirst, LeisureProfile Leisure) Seeded(PopulationRoster roster, string id)
        {
            var p = roster.Profiles.Single(x => x.Id == id);
            return (p.StartHunger, p.StartThirst, p.Leisure);
        }
        var fiveSeed = 42;
        var original = ContentWith([new HouseholdDefinition(Fourth, 12, [varyBoth, Ren])], seed: fiveSeed);
        var reordered = ContentWith([new HouseholdDefinition(Fourth, 12, [Ren, varyBoth])], seed: fiveSeed);
        var added = ContentWith([
            new HouseholdDefinition(Fourth, 12, [Ren, varyBoth]),
            new HouseholdDefinition(Fifth, 6, [Kaito with { VaryLeisure = true, VaryNeeds = true }])
        ], seed: fiveSeed, includeFifth: true);
        var moved = ContentWith([
            new HouseholdDefinition(Fifth, 6, [varyBoth, Kaito with { BedId = "futon" }]),
            new HouseholdDefinition(Fourth, 12, [Ren])
        ], seed: fiveSeed, includeFifth: true);
        var leftRoster = PopulationRoster.Compile(original);
        var reorderedRoster = PopulationRoster.Compile(reordered);
        var addedRoster = PopulationRoster.Compile(added);
        var movedRoster = PopulationRoster.Compile(moved);
        Assert.Equal(Seeded(leftRoster, "yui"), Seeded(reorderedRoster, "yui"));
        Assert.Equal(Seeded(leftRoster, "yui"), Seeded(addedRoster, "yui"));
        Assert.Equal(Seeded(leftRoster, "yui"), Seeded(movedRoster, "yui"));
        Assert.Equal(Seeded(leftRoster, "ren"), Seeded(reorderedRoster, "ren"));
        Assert.Equal(Seeded(leftRoster, "ren"), Seeded(addedRoster, "ren"));
        Assert.Equal(Seeded(leftRoster, "ren"), Seeded(movedRoster, "ren"));
        Assert.Equal("Yui", addedRoster.Profiles.Single(p => p.Id == "yui").Name);
        Assert.Equal("Kaito", addedRoster.Profiles.Single(p => p.Id == "kaito").Name);
        Assert.Equal(Fifth, movedRoster.Profiles.Single(p => p.Id == "yui").HomeRoomId);

        // No opt-in means no variation at all, whatever the seed.
        var plain = PopulationRoster.Compile(FourthContent(Yui, Ren) with { PopulationSeed = 0 });
        var otherSeed = PopulationRoster.Compile(FourthContent(Yui, Ren) with { PopulationSeed = 999 });
        for (var index = 0; index < plain.Profiles.Count; index++) AssertProfileFields(plain.Profiles[index], otherSeed.Profiles[index]);
        Assert.Equal((72, 68), (plain.Profiles.Single(p => p.Id == "yui").StartHunger, plain.Profiles.Single(p => p.Id == "yui").StartThirst));
    }

    [Fact]
    public void FamilyFactsNeverChangeHouseholdOwnershipOrPermissions()
    {
        var childRen = Ren with { LifeStage = "child", Age = 9 };
        var households = new[]
        {
            new HouseholdDefinition(Fourth, 12, [Yui, childRen]),
            new HouseholdDefinition(Fifth, 6, [Kaito])
        };
        var without = ContentWith(households, includeFifth: true);
        var withTies = without with
        {
            FamilyTies =
            [
                new FamilyTie("yui", "caregiver", "ren"),
                new FamilyTie("hana", "sibling", "yui"),
                new FamilyTie("kaito", "partner", "yui"),
                new FamilyTie("hana", "grandparent", "ren")
            ]
        };
        Assert.Empty(withTies.Validate());
        var plainRoster = PopulationRoster.Compile(without);
        var tiedRoster = PopulationRoster.Compile(withTies);
        Assert.Equal(plainRoster.Profiles.Select(p => p.Id), tiedRoster.Profiles.Select(p => p.Id));

        foreach (var id in new[] { "neighbour", "mio", "hana", "sachi", "yui", "ren", "kaito" })
            AssertProfileFields(plainRoster.Profiles.Single(p => p.Id == id), tiedRoster.Profiles.Single(p => p.Id == id));

        var yui = tiedRoster.Profiles.Single(p => p.Id == "yui");
        var child = tiedRoster.Profiles.Single(p => p.Id == "ren");
        var kaito = tiedRoster.Profiles.Single(p => p.Id == "kaito");
        Assert.Equal(["yui", "ren"], yui.OwnerIds);
        Assert.Equal(["yui", "ren"], child.OwnerIds);
        Assert.Equal(["kaito"], kaito.OwnerIds);
        Assert.Equal(Fourth, yui.HomeRoomId);
        Assert.Equal(Fourth, child.HomeRoomId);
        Assert.Equal(Fifth, kaito.HomeRoomId);
        Assert.Equal(["neighbour", "mio"], tiedRoster.Profiles.Single(p => p.Id == "neighbour").OwnerIds);
        Assert.Equal(["hana", "sachi"], tiedRoster.Profiles.Single(p => p.Id == "hana").OwnerIds);

        // Kinship across homes is recognised, but never grants membership or supplies.
        Assert.True(tiedRoster.HasTie("hana", "sibling", "yui"));
        Assert.DoesNotContain("hana", yui.OwnerIds);
        Assert.DoesNotContain("sachi", yui.OwnerIds);
        Assert.True(tiedRoster.HasTie("kaito", "partner", "yui"));
        Assert.DoesNotContain("kaito", yui.OwnerIds);
        Assert.DoesNotContain("yui", kaito.OwnerIds);
        Assert.True(tiedRoster.HasTie("hana", "grandparent", "ren"));
        Assert.DoesNotContain("hana", child.OwnerIds);
        Assert.Contains("Hana", tiedRoster.Describe("yui"));
    }

    [Fact]
    public void ImplausibleAuthoredAgesAreReviewWarningsNotCompileErrors()
    {
        var childRen = Ren with { LifeStage = "child", Age = 9 };
        var content = FourthContent(Yui with { LifeStage = "adult", Age = 14 }, childRen) with
        {
            FamilyTies = [new FamilyTie("yui", "parent", "ren")]
        };
        Assert.Empty(content.Validate());
        var roster = PopulationRoster.Compile(content);
        Assert.Contains(roster.Warnings, warning => warning.Contains("Yui", StringComparison.Ordinal) &&
            warning.Contains("age", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(roster.Warnings, warning => warning.Contains("parent", StringComparison.Ordinal) &&
            warning.Contains("gap", StringComparison.OrdinalIgnoreCase));
        Assert.True(roster.HasTie("yui", "parent", "ren"));

        var plausible = FourthContent(Yui with { LifeStage = "adult", Age = 36 }, childRen);
        Assert.Empty(PopulationRoster.Compile(plausible).Warnings);
        var elderChild = FourthContent(Yui with { LifeStage = "elder", Age = 42 }, childRen);
        Assert.NotEmpty(PopulationRoster.Compile(elderChild).Warnings);
        var childAdultAge = FourthContent(Yui with { LifeStage = "child", Age = 30 }, childRen);
        Assert.NotEmpty(PopulationRoster.Compile(childAdultAge).Warnings);
    }
}
