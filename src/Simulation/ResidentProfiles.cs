namespace ProjectEngawa.Simulation;

/// <summary>Personal identity, home, sleeping place and starting needs. A resident only
/// uses stations in its own home and picks up unowned items or items owned by members
/// of its own household. Life stage is independent of bed, home, personality or ties;
/// only a child uses the child routines and presentation.</summary>
public sealed record ResidentProfile(
    string Id,
    string Name,
    string HomeRoomId,
    string BedObjectId,
    double StartHunger,
    double StartThirst,
    LeisureProfile Leisure,
    IReadOnlyList<string> OwnerIds,
    string Interest = "Reading by the sea",
    string DefaultGoal = "Enjoy the sea",
    string DefaultReason = "Taking a quiet morning by the water.",
    int? NearbyShoreSlot = null,
    int Appearance = 0,
    bool IsAuthored = false,
    string LifeStage = "adult",
    int Age = 0,
    string Occupation = "")
{
    public bool IsChild => LifeStage == "child";
}

public static class ResidentProfiles
{
    public const string FirstHouseRoomId = "next_door";
    public const string ThirdCottageRoomId = "third_cottage";

    public static readonly ResidentProfile Aki = new(
        "neighbour", "Aki", FirstHouseRoomId, "bed", 54, 55,
        new LeisureProfile(90, 45, 65, 85, 45), ["neighbour", "mio"],
        Interest: "Reading by the sea",
        DefaultGoal: "Enjoy the sea",
        DefaultReason: "Taking a quiet morning by the water.");

    public static readonly ResidentProfile Mio = new(
        "mio", "Mio", FirstHouseRoomId, "futon", 34, 19,
        new LeisureProfile(70, 65, 50, 0, 28), ["neighbour", "mio"],
        Interest: "Shells & wildflowers",
        DefaultGoal: "Look for shells", DefaultReason: "I like the tiny pink ones.",
        NearbyShoreSlot: 0, LifeStage: "child");

    public static readonly ResidentProfile Hana = new(
        "hana", "Hana", ThirdCottageRoomId, "bed", 48, 58,
        new LeisureProfile(60, 90, 50, 0, 35), ["hana", "sachi"],
        Interest: "Tending the garden",
        DefaultGoal: "Check the garden", DefaultReason: "A quiet morning at home.",
        NearbyShoreSlot: 1);

    public static readonly ResidentProfile Sachi = new(
        "sachi", "Sachi", ThirdCottageRoomId, "futon", 57, 42,
        new LeisureProfile(90, 45, 60, 0, 40), ["hana", "sachi"],
        Interest: "Walking the shore",
        DefaultGoal: "Enjoy the sea", DefaultReason: "The tide is turning.",
        NearbyShoreSlot: 2, LifeStage: "elder");
}
