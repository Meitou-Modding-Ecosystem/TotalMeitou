using GutenStructure.WhatsNew;
using Meitou.Data.Fcs;
using Meitou.Modding;
using TotalMeitou.Records;

namespace TotalMeitou;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: adds the siege records to the game data and registers what the mod runs.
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
        WhatsNewWindow.Add(context, context.AddSettings(new TotalMeitouSettings()));
        if (context.Data.Find(Ids.Workshop) is not null) context.SetFurnitureUse(SiegeWorkshop.Use);
        else context.Log("siege: no Siege Workshop, its model was not imported");
    }
}
