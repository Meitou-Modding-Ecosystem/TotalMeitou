using Meitou.Modding;

namespace TotalMeitou;

/// <summary>
/// The mod's settings, shown under its row on the Settings screen's Mods page. Add the player's settings here; keep the hidden
/// <see cref="SeenVersion"/> of the What's new window (GutenStructure docs/whats-new.md).
/// </summary>
public sealed class TotalMeitouSettings
{
    /// <summary>
    /// Whether the defence posts buttons show above the Meitou HUD's Command Dock (docs/defence-posts.md); the key actions work either way.
    /// </summary>
    [Setting("Defence posts buttons", Hint = "Show the To posts, Save posts and Forget posts buttons above the command bar.")]
    public bool PostButtons { get; set; } = true;

    /// <summary>
    /// The mod version whose What's new window the player closed ("" for none). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
