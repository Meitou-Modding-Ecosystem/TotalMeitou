using GutenStructure.WhatsNew;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;
using TotalMeitou.Posts;
using TotalMeitou.Records;

namespace TotalMeitou;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: adds the siege records to the game data and registers what the mod runs: the Siege
/// Workshop's work spots and the defence posts (docs/defence-posts.md).
/// </summary>
public sealed class TotalMeitouMod : IMod, IModDataPhase
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "total.meitou";

    /// <summary>
    /// Adds the siege parts and the Siege Workshop to the merged game data.
    /// </summary>
    public void EditData(ModDataContext context)
    {
        FcsRecord[] records = [.. SiegeParts.Build(context.Data), .. SiegeWorkshop.Build(context.Data)];
        foreach (var record in records) context.Apply(record);

        context.Log($"siege: {records.Length} records added");
    }

    /// <summary>
    /// Registers everything the mod runs.
    /// </summary>
    public void Initialize(ModContext context)
    {
        var settings = new TotalMeitouSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));
        if (context.Data.Find(Ids.Workshop) is not null) context.SetFurnitureUse(SiegeWorkshop.Use);
        else context.Log("siege: no Siege Workshop, its model was not imported");

        context.AddSystem("defence-posts", _ => new DefencePosts(), SystemAnchor.End);
        PostsCodec.Register(context);
        PostControls.Register(context, settings);
    }
}
