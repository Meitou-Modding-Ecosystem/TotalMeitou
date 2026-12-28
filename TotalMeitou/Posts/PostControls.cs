using Meitou.Data.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace TotalMeitou.Posts;

/// <summary>
/// The player's controls for defence posts (docs/defence-posts.md): three key actions on the Controls page, unbound until the player binds them,
/// for either interface, and the same three as buttons above the Meitou HUD's Command Dock. Each sends a <see cref="PostsCommand"/> for the
/// selection; nothing here touches the world.
/// </summary>
static class PostControls
{
    #region Controls

    /// <summary>
    /// Where the buttons sit among the mods' pills above the Command Dock's utility strip.
    /// </summary>
    const int FirstPill = 300;

    /// <summary>
    /// Each action's key name, label, button text and tooltip, in the strip's order.
    /// </summary>
    static readonly Control[] Controls =
    [
        new(PostsAction.Return, "posts-return", "Man defence posts", "To posts",
            "Send the selected characters to their posts with their jobs off."),
        new(PostsAction.Save, "posts-save", "Save defence posts", "Save posts",
            "Keep where the selected characters stand, and the turrets they man, as their posts."),
        new(PostsAction.Forget, "posts-forget", "Forget defence posts", "Forget posts",
            "Forget the selected characters' posts."),
    ];

    #endregion

    #region Registration

    /// <summary>
    /// Registers the key actions and the HUD buttons, which show while <see cref="TotalMeitouSettings.PostButtons"/> is on.
    /// </summary>
    public static void Register(ModContext context, TotalMeitouSettings settings)
    {
        for (int i = 0; i < Controls.Length; i++)
        {
            var control = Controls[i];
            context.AddKeyAction(control.Name, control.Label, press => press.Enqueue(new PostsCommand(control.Action) { Tick = press.Tick }));
            context.MeitouUi.AddUtilityPill(control.Name, FirstPill + i, (hud, canvas, rect) => Draw(context, settings, control, hud, canvas, rect));
        }
    }

    /// <summary>
    /// Draws one control's button over its pill; a press sends that order for the selection.
    /// </summary>
    static void Draw(ModContext context, TotalMeitouSettings settings, Control control, MeitouHudContext hud, IMeitouCanvas canvas, UiRect rect)
    {
        if (!settings.PostButtons) return;

        if (canvas.Button(control.Name, rect, control.Text, tooltip: control.Tooltip))
            hud.Enqueue(new PostsCommand(control.Action) { Tick = context.Tick });
    }

    #endregion

    /// <summary>
    /// One of the controls: what it orders, its key action's name and Controls page label, and its button's text and tooltip.
    /// </summary>
    sealed record Control(PostsAction Action, string Name, string Label, string Text, string Tooltip);
}
