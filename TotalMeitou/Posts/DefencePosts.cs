using System.Numerics;
using System.Text;
using Meitou.Data.Gameplay.Ai;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Player;

namespace TotalMeitou.Posts;

/// <summary>
/// The world's side of defence posts (docs/defence-posts.md): keeps each player character's post (where it stood and the turret it manned when
/// the player saved it), sends the characters back to their posts on the player's word with their jobs off, and saves the posts with the game.
/// Commands only, so it runs in the inputs phase, paused or not.
/// </summary>
public sealed class DefencePosts : IPausedCommandHandler, IWorldReady, IStateHashed, IModSaveData
{
    #region State

    /// <summary>
    /// The save format's version.
    /// </summary>
    const byte Version = 1;

    /// <summary>
    /// The most posts a save may hold: a bound on what a damaged file can make the reader allocate, far over any faction.
    /// </summary>
    const int MostPosts = 100_000;

    /// <summary>
    /// The posts, by the character's lasting id (sorted, so the save and the hash do not depend on the order they were made in).
    /// </summary>
    readonly SortedDictionary<ulong, Post> _posts = [];

    /// <summary>
    /// The number of posts kept.
    /// </summary>
    public int Count => _posts.Count;

    /// <summary>
    /// The post of the character with <paramref name="lasting"/>, if it has one.
    /// </summary>
    public Post? Of(LastingId lasting) => !lasting.IsNone && _posts.TryGetValue(lasting.Value, out var post) ? post : null;

    #endregion

    #region Commands

    /// <summary>
    /// Applies the player's posts orders.
    /// </summary>
    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
        {
            if (command is PostsCommand posts) Apply(world, posts);
        }
    }

    /// <summary>
    /// Applies one posts order to each of its characters that is the player's and alive.
    /// </summary>
    void Apply(World world, PostsCommand command)
    {
        var table = world.Characters;
        foreach (var id in world.Ordered(command, command.Characters))
        {
            if (!table.TryResolveNext(id, out int slot) || !table.Next[slot].Alive) continue;
            if (table.Cold(slot) is not { IsPlayer: true } cold) continue;

            switch (command.Action)
            {
                case PostsAction.Save: Save(world, id, slot, cold); break;
                case PostsAction.Return: Return(world, id, cold); break;
                case PostsAction.Forget: Forget(cold); break;
            }
        }
    }

    /// <summary>
    /// Keeps where the character stands, and the turret it mans now, as its post.
    /// </summary>
    void Save(World world, CharacterId id, int slot, CharacterCold cold)
    {
        var lasting = world.LastingIds.GetOrGive(id);
        _posts[lasting.Value] = new Post(world.Characters.Next[slot].Position, Manned(cold));
    }

    /// <summary>
    /// Sends the character back to its post with its jobs off: to man its turret again, or, when that order can't start (the turret is gone,
    /// broken or someone else mans it), to stand where it stood.
    /// </summary>
    void Return(World world, CharacterId id, CharacterCold cold)
    {
        if (Of(cold.LastingId) is not { } post) return;

        JobsOff(cold);
        if (post.Turret is { } turret && world.GiveOrder(id, TaskType.UseTurret, site: turret).Verdict == OrderVerdict.Run) return;

        world.GiveOrder(id, TaskType.MoveCusOrdered, point: post.Point);
    }

    /// <summary>
    /// Forgets the character's post.
    /// </summary>
    void Forget(CharacterCold cold)
    {
        if (!cold.LastingId.IsNone) _posts.Remove(cold.LastingId.Value);
    }

    /// <summary>
    /// The turret the character mans now (its running task is the turret order or the turret job), else null.
    /// </summary>
    internal static string? Manned(CharacterCold cold) =>
        cold.Running is { Row: TaskType.UseTurret or TaskType.ManATurretPlayerJob, Site: { } site } ? site : null;

    /// <summary>
    /// Turns the character's jobs switch off, as the orders panel's Jobs toggle does (the game's <c>Orders.After</c>: plain off, which clears
    /// "every job off"), and has its next task decided again. A character with every job off already does none, so it is left as it is.
    /// </summary>
    static void JobsOff(CharacterCold cold)
    {
        if ((cold.Orders & CharacterOrders.Jobs) == 0) return;

        cold.Orders &= ~(CharacterOrders.Jobs | CharacterOrders.AllJobsOff);
        DecisionSystem.Request(cold);
    }

    #endregion

    #region World

    /// <summary>
    /// After a load, drops the posts of characters the game no longer keeps (killed and removed, or gone for good with their squad).
    /// </summary>
    public void Ready(World world, bool fromSave)
    {
        if (!fromSave || _posts.Count == 0) return;

        var kept = world.LastingIds.KeptIds();
        foreach (ulong lasting in _posts.Keys.ToList())
        {
            if (!kept.Contains(new LastingId(lasting))) _posts.Remove(lasting);
        }
    }

    /// <summary>
    /// Adds the posts to the world's state hash.
    /// </summary>
    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_posts.Count);
        foreach (var (lasting, post) in _posts)
        {
            hasher.Add(lasting);
            hasher.Add(post.Point);
            hasher.Add(Fnv(post.Turret));
        }
    }

    /// <summary>
    /// A stable hash of a turret key (0 for none): <see cref="string.GetHashCode()"/> differs from run to run.
    /// </summary>
    static ulong Fnv(string? text)
    {
        if (text is null) return 0;

        ulong h = 14695981039346656037UL;
        foreach (char c in text) h = (h ^ c) * 1099511628211UL;
        return h;
    }

    #endregion

    #region Save

    /// <summary>
    /// Writes the posts into the save.
    /// </summary>
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(Version);
        w.Write(_posts.Count);
        foreach (var (lasting, post) in _posts)
        {
            w.Write(lasting);
            w.Write(post.Point.X);
            w.Write(post.Point.Y);
            w.Write(post.Point.Z);
            w.Write(post.Turret is not null);
            if (post.Turret is { } turret) w.Write(turret);
        }
    }

    /// <summary>
    /// Reads the posts back from a save; a newer format is left unread, so the posts start empty rather than wrong.
    /// </summary>
    public void Read(Stream stream)
    {
        _posts.Clear();
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        if (r.ReadByte() != Version) return;

        int count = r.ReadInt32();
        if (count is < 0 or > MostPosts) throw new InvalidDataException($"defence posts: {count} posts in the save");

        for (int i = 0; i < count; i++)
        {
            ulong lasting = r.ReadUInt64();
            var point = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            string? turret = r.ReadBoolean() ? r.ReadString() : null;
            _posts[lasting] = new Post(point, turret);
        }
    }

    #endregion
}

/// <summary>
/// A character's defence post: where it stood (world units) and the turret it manned (a site key), if any.
/// </summary>
public readonly record struct Post(Vector3 Point, string? Turret);
