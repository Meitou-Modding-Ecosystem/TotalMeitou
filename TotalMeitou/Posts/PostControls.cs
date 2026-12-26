using Meitou.Data.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;
using Meitou.Simulation;

namespace TotalMeitou.Posts;

/// <summary>
/// The player's controls for defence posts (docs/defence-posts.md): three key actions on the Controls page, unbound until the player binds them,
/// for either interface, and a Defence posts card on the Meitou HUD with the same three buttons. Each sends a <see cref="PostsCommand"/> for the
/// selection; nothing here touches the world.
/// </summary>
static class PostControls
{
    #region Layout

    /// <summary>
    /// The card's id within the mod.
    /// </summary>
    const string DockId = "defence-posts";

    /// <summary>
    /// The card's size in logical units: one row of three buttons.
    /// </summary>
    const float Width = 252, Height = 40;

    /// <summary>
    /// The gap between the buttons and round them.
    /// </summary>
    const float Gap = 6;

    /// <summary>
    /// Each action's key name, label, button text and tooltip, in the card's order.
    /// </summary>
    static readonly Control[] Controls =
    [
        new(PostsAction.Return, "posts-return", "Man defence posts", "To posts",
            "Send the selected characters to their posts with their jobs off."),
        new(PostsAction.Save, "posts-save", "Save defence posts", "Save posts",
            "Keep where the selected characters stand, and the turrets they man, as their posts."),
        new(PostsAction.Forget, "posts-forget", "Forget defence posts", "Forget",
            "Forget the selected characters' posts."),
    ];

    #endregion

    #region Registration

    /// <summary>
    /// Registers the key actions and the HUD card.
    /// </summary>
    public static void Register(ModContext context)
    {
        foreach (var control in Controls)
            context.AddKeyAction(control.Name, control.Label, press => press.Enqueue(new PostsCommand(control.Action) { Tick = press.Tick }));

        var options = new MeitouDockOptions("Defence posts", Width, Height, HudAnchor.TopCenter, 0, 96);
        context.MeitouUi.AddHudDock(DockId, options, (hud, canvas, rect) => Draw(context, hud, canvas, rect));
    }

    /// <summary>
    /// Draws the card's three buttons across it; a press sends that order for the selection.
    /// </summary>
    static void Draw(ModContext context, MeitouHudContext hud, IMeitouCanvas canvas, UiRect rect)
    {
        float width = (rect.Width - Gap * (Controls.Length + 1)) / Controls.Length;
        float height = rect.Height - 2 * Gap;
        for (int i = 0; i < Controls.Length; i++)
        {
            var control = Controls[i];
            var button = new UiRect(rect.X + Gap + i * (width + Gap), rect.Y + Gap, width, height);
            if (canvas.Button(control.Name, button, control.Text, tooltip: control.Tooltip))
                hud.Enqueue(new PostsCommand(control.Action) { Tick = context.Tick });
        }
    }

    #endregion

    /// <summary>
    /// One of the controls: what it orders, its key action's name and Controls page label, and its button's text and tooltip.
    /// </summary>
    sealed record Control(PostsAction Action, string Name, string Label, string Text, string Tooltip);
}
