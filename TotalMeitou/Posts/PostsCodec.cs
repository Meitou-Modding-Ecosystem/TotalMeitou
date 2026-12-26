using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace TotalMeitou.Posts;

/// <summary>
/// Carries a <see cref="PostsCommand"/> from a joined player's game to the server (docs/modding.md "Networked commands"). The server orders only
/// the sender's own characters (<see cref="World.Ordered"/> leaves out another player's), so the check is only the command's shape.
/// </summary>
public sealed class PostsCodec : ICommandCodec<PostsCommand>
{
    /// <summary>
    /// The most characters one command may name: more than any squad.
    /// </summary>
    public const int MostCharacters = 256;

    /// <summary>
    /// The command's name among the mod's.
    /// </summary>
    public const string Name = "defence-posts";

    /// <summary>
    /// Registers the command type with the game.
    /// </summary>
    public static void Register(Meitou.Modding.ModContext context) => context.RegisterCommand(Name, new PostsCodec(), static (_, c) => Allows(c));

    /// <summary>
    /// Whether a server takes the command from another machine: a known action and a list no longer than <see cref="MostCharacters"/>.
    /// </summary>
    public static bool Allows(PostsCommand command) =>
        Enum.IsDefined(command.Action) && command.Characters.Count <= MostCharacters;

    /// <summary>
    /// Writes the action and the named characters.
    /// </summary>
    public void Write(BinaryWriter writer, PostsCommand command)
    {
        writer.Write((byte)command.Action);
        writer.Write(command.Characters.Count);
        foreach (var id in command.Characters)
        {
            writer.Write(id.Slot);
            writer.Write(id.Generation);
        }
    }

    /// <summary>
    /// Reads the command back for <paramref name="tick"/>; a list past <see cref="MostCharacters"/> is refused.
    /// </summary>
    public PostsCommand Read(BinaryReader reader, long tick)
    {
        var action = (PostsAction)reader.ReadByte();
        int count = reader.ReadInt32();
        if (count is < 0 or > MostCharacters) throw new InvalidDataException($"defence posts: {count} characters in one command");

        var characters = new CharacterId[count];
        for (int i = 0; i < count; i++) characters[i] = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
        return new PostsCommand(action, characters) { Tick = tick };
    }
}
