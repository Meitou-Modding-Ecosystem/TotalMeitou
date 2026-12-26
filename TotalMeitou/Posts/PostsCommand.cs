using Meitou.Simulation;

namespace TotalMeitou.Posts;

/// <summary>
/// What a <see cref="PostsCommand"/> does to its characters' defence posts (docs/defence-posts.md).
/// </summary>
public enum PostsAction : byte
{
    /// <summary>
    /// Keep where each character stands, and the turret it mans, as its post.
    /// </summary>
    Save,

    /// <summary>
    /// Send each character with a post back to it, turn its jobs off and man its turret again.
    /// </summary>
    Return,

    /// <summary>
    /// Forget each character's post.
    /// </summary>
    Forget,
}

/// <summary>
/// The player's defence posts order for <see cref="Characters"/>, or for the selection of the seat that gave it when the list is empty, as the
/// game's own order commands are. Taken while the game is paused too (<see cref="IPausedCommand"/>), so posts can be set up on a paused screen.
/// </summary>
public sealed record PostsCommand(PostsAction Action, IReadOnlyList<CharacterId> Characters) : SimCommand, IPausedCommand
{
    /// <summary>
    /// The order for the seat's selection.
    /// </summary>
    public PostsCommand(PostsAction action) : this(action, []) { }
}
