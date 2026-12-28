using System.Numerics;
using System.Text;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;
using TotalMeitou.Posts;

namespace TotalMeitou.Tests;

/// <summary>
/// Defence posts (docs/defence-posts.md) in a synthetic world on open ground: posts saved, returned to and forgotten for the player's characters
/// only, jobs turned off on return, a turret post that can't be manned falling back to standing there, and the posts through a save, the hash
/// and the network codec.
/// </summary>
public sealed class DefencePostsTests
{
    #region Orders

    [Fact]
    public void Return_sends_a_character_back_to_where_it_stood_with_its_jobs_off()
    {
        using var rig = new Rig();
        var guard = rig.Put(new Vector3(1000, 300, 2000));
        rig.Send(PostsAction.Save, guard);
        rig.Move(guard, new Vector3(1400, 300, 2600));

        rig.Send(PostsAction.Return, guard);

        Assert.Equal(new Vector3(1000, 300, 2000), Assert.Single(rig.Cold(guard).OrderQueue, o => o.Row == TaskType.MoveCusOrdered).Point);
        Assert.Equal(0, (int)(rig.Cold(guard).Orders & CharacterOrders.Jobs));
    }

    [Fact]
    public void A_character_without_a_post_is_left_alone()
    {
        using var rig = new Rig();
        var idle = rig.Put(new Vector3(1000, 300, 2000));

        rig.Send(PostsAction.Return, idle);

        Assert.Empty(rig.Cold(idle).OrderQueue);
        Assert.NotEqual(0, (int)(rig.Cold(idle).Orders & CharacterOrders.Jobs));
    }

    [Fact]
    public void Forget_drops_only_the_named_characters_posts()
    {
        using var rig = new Rig();
        var a = rig.Put(new Vector3(1000, 300, 2000));
        var b = rig.Put(new Vector3(1100, 300, 2000));
        rig.Send(PostsAction.Save, a, b);

        rig.Send(PostsAction.Forget, a);

        Assert.Null(rig.System.Of(rig.Cold(a).LastingId));
        Assert.NotNull(rig.System.Of(rig.Cold(b).LastingId));
    }

    [Fact]
    public void Saving_again_moves_the_post()
    {
        using var rig = new Rig();
        var guard = rig.Put(new Vector3(1000, 300, 2000));
        rig.Send(PostsAction.Save, guard);
        rig.Move(guard, new Vector3(1500, 300, 2000));

        rig.Send(PostsAction.Save, guard);

        Assert.Equal(1, rig.System.Count);
        Assert.Equal(new Vector3(1500, 300, 2000), rig.System.Of(rig.Cold(guard).LastingId)!.Value.Point);
    }

    [Fact]
    public void Characters_that_are_not_the_players_get_no_post()
    {
        using var rig = new Rig();
        var stranger = rig.Put(new Vector3(1000, 300, 2000), player: false);

        rig.Send(PostsAction.Save, stranger);

        Assert.Equal(0, rig.System.Count);
    }

    [Fact]
    public void A_turret_post_whose_turret_cant_be_manned_stands_at_its_place()
    {
        using var rig = new Rig();
        var gunner = rig.Put(new Vector3(1000, 300, 2000));
        rig.Send(PostsAction.Save, gunner);
        rig.Load(Retarget(rig, "no-such-turret"));
        rig.Move(gunner, new Vector3(1400, 300, 2000));

        rig.Send(PostsAction.Return, gunner);

        Assert.Equal(new Vector3(1000, 300, 2000), Assert.Single(rig.Cold(gunner).OrderQueue, o => o.Row == TaskType.MoveCusOrdered).Point);
    }

    #endregion

    #region Save and hash

    [Fact]
    public void Posts_come_back_from_a_save_with_the_same_hash()
    {
        using var rig = new Rig();
        var a = rig.Put(new Vector3(1000, 300, 2000));
        var b = rig.Put(new Vector3(1100, 300, 2050));
        rig.Send(PostsAction.Save, a, b);
        var saved = rig.Saved();

        var loaded = new DefencePosts();
        loaded.Read(new MemoryStream(saved));

        Assert.Equal(2, loaded.Count);
        Assert.Equal(Rig.Hash(rig.System), Rig.Hash(loaded));
        Assert.Equal(new Vector3(1100, 300, 2050), loaded.Of(rig.Cold(b).LastingId)!.Value.Point);
    }

    [Fact]
    public void A_newer_save_format_leaves_the_posts_empty()
    {
        var posts = new DefencePosts();

        posts.Read(new MemoryStream([99, 1, 0, 0, 0]));

        Assert.Equal(0, posts.Count);
    }

    [Fact]
    public void The_hash_follows_the_posts()
    {
        using var rig = new Rig();
        var guard = rig.Put(new Vector3(1000, 300, 2000));
        ulong empty = Rig.Hash(rig.System);

        rig.Send(PostsAction.Save, guard);

        Assert.NotEqual(empty, Rig.Hash(rig.System));
    }

    #endregion

    #region Network

    [Fact]
    public void The_codec_carries_a_command_unchanged()
    {
        var codec = new PostsCodec();
        var sent = new PostsCommand(PostsAction.Return, [new CharacterId(4, 2), new CharacterId(9, 1)]) { Tick = 77 };
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true)) codec.Write(w, sent);
        stream.Position = 0;

        var got = codec.Read(new BinaryReader(stream), 77);

        Assert.Equal(sent.Action, got.Action);
        Assert.Equal(sent.Characters, got.Characters);
        Assert.Equal(77, got.Tick);
    }

    [Fact]
    public void A_server_refuses_an_unknown_action_or_too_many_characters()
    {
        Assert.True(PostsCodec.Allows(new PostsCommand(PostsAction.Save) { Tick = 0 }));
        Assert.False(PostsCodec.Allows(new PostsCommand((PostsAction)7) { Tick = 0 }));

        var crowd = Enumerable.Range(0, PostsCodec.MostCharacters + 1).Select(i => new CharacterId(i, 1)).ToArray();
        Assert.False(PostsCodec.Allows(new PostsCommand(PostsAction.Save, crowd) { Tick = 0 }));
    }

    #endregion

    /// <summary>
    /// The rig's posts written out again with every turret key set to <paramref name="turret"/>.
    /// </summary>
    static byte[] Retarget(Rig rig, string turret)
    {
        var read = new BinaryReader(new MemoryStream(rig.Saved()));
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(read.ReadByte());
        int count = read.ReadInt32();
        w.Write(count);
        for (int i = 0; i < count; i++)
        {
            w.Write(read.ReadUInt64());
            for (int k = 0; k < 3; k++) w.Write(read.ReadSingle());
            if (read.ReadBoolean()) read.ReadString();
            w.Write(true);
            w.Write(turret);
        }
        w.Flush();
        return stream.ToArray();
    }

    /// <summary>
    /// A synthetic world on open ground with the player and movement systems and the posts.
    /// </summary>
    sealed class Rig : IDisposable
    {
        static readonly RaceData Race = new() { WalkSpeed = 15 };

        readonly OpenGroundWalkability _walk = new((_, _) => 300);

        public World World { get; }

        public DefencePosts System { get; } = new();

        public Rig()
        {
            var systems = new List<ITickSystem> { new PlayerSystem(), new MovementSystem(new PathService(_walk, true)), System };
            World = new World(new WorldSettings { Seed = 3, Threads = 1, PublishSnapshots = false }, _walk, systems);
        }

        /// <summary>
        /// A living character at <paramref name="at"/>, the player's unless <paramref name="player"/> is false.
        /// </summary>
        public CharacterId Put(Vector3 at, bool player = true)
        {
            var cold = new CharacterCold
            {
                IsPlayer = player, Race = Race, Stats = new CharacterStats(), Medical = MedicalState.Create(Race, 50),
            };
            var hot = new CharacterHot { Health = 100, Alive = true, Position = at, MaxSpeed = 40, WalkSpeed = 15 };
            return World.Characters.Spawn(hot, cold, 0);
        }

        public CharacterCold Cold(CharacterId id) => World.Characters.Cold(id.Slot)!;

        /// <summary>
        /// Puts the character at <paramref name="to"/> at once, with no orders.
        /// </summary>
        public void Move(CharacterId id, Vector3 to)
        {
            World.Characters.Place(id.Slot, to, 0);
        }

        /// <summary>
        /// Gives the posts order for the characters and runs the tick that applies it.
        /// </summary>
        public void Send(PostsAction action, params CharacterId[] who)
        {
            World.Commands.Enqueue(new PostsCommand(action, who) { Tick = World.Tick });
            World.RunTicks(1);
        }

        /// <summary>
        /// The posts as the save writes them.
        /// </summary>
        public byte[] Saved()
        {
            using var stream = new MemoryStream();
            System.Write(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Replaces the posts with those of a save.
        /// </summary>
        public void Load(byte[] saved) => System.Read(new MemoryStream(saved));

        public static ulong Hash(DefencePosts posts)
        {
            var hasher = new StateHasher();
            posts.Hash(ref hasher);
            return hasher.Value;
        }

        public void Dispose() => World.Dispose();
    }
}
