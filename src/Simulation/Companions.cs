namespace ProjectEngawa.Simulation;

public sealed record HandLink(string Leader, Hand LeadingHand, string Follower, Hand FollowingHand);

public sealed partial class PhysicalWorld
{
    public HandLink? Link { get; private set; }
    public bool Linked(Person person, Hand hand) => Link is { } link &&
        (link.Leader == person.Id && link.LeadingHand == hand || link.Follower == person.Id && link.FollowingHand == hand);

    public bool Beside(Person a, Person b, double reach = 1.45)
    {
        var x = a.Body.Tile;
        var y = b.Body.Tile;
        var dx = a.Body.X - b.Body.X;
        var dy = a.Body.Y - b.Body.Y;
        return a.Id != b.Id && dx * dx + dy * dy <= reach * reach &&
            map.CanEnter(new(x.X, y.Y)) && map.CanEnter(new(y.X, x.Y)) &&
            Math.Abs(x.X - y.X) <= 1 && Math.Abs(x.Y - y.Y) <= 1;
    }

    public Outcome Join(Person leader, Person follower)
    {
        if (Link != null || !Beside(leader, follower)) return new(false, "Stand beside each other first.");
        if (!HasFreeHand(leader) || !HasFreeHand(follower)) return new(false, "You both need a free hand.");
        Link = new(leader.Id, HandFree(leader, Hand.Right) ? Hand.Right : Hand.Left,
            follower.Id, HandFree(follower, Hand.Right) ? Hand.Right : Hand.Left);
        Revision++;
        return new(true, "Holding hands.");
    }

    public void Release(Person person)
    {
        if (Link is null || Link.Leader != person.Id && Link.Follower != person.Id) return;
        Link = null;
        Revision++;
    }

    internal void RestoreLink(HandLink? link, Person[] people)
    {
        if (link != null && (link.Leader == link.Follower || !Enum.IsDefined(link.LeadingHand) ||
            !Enum.IsDefined(link.FollowingHand) || !people.Any(p => p.Id == link.Leader) ||
            !people.Any(p => p.Id == link.Follower) || At(new Held(link.Leader, link.LeadingHand)) != null ||
            At(new Held(link.Follower, link.FollowingHand)) != null)) throw new InvalidDataException("Invalid hand link.");
        Link = link;
    }
}
