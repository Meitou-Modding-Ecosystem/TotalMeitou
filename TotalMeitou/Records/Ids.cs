namespace TotalMeitou.Records;

/// <summary>
/// The string ids of the records the mod adds (docs/siege-workshop.md "Records"). Saved games name them, so a number is never reused for another
/// record.
/// </summary>
public static class Ids
{
    /// <summary>
    /// The data file's name; every id ends with it.
    /// </summary>
    public const string FileName = "TotalMeitou.mod";

    #region Siege parts

    /// <summary>
    /// A braced section of an engine's body (<c>ITEM</c>).
    /// </summary>
    public const string Frame = "1-" + FileName;

    /// <summary>
    /// A wheel with its hub and axle.
    /// </summary>
    public const string Wheel = "2-" + FileName;

    /// <summary>
    /// An armour panel for an engine's sides.
    /// </summary>
    public const string Plating = "3-" + FileName;

    /// <summary>
    /// A geared winch with its rope, for a drawbridge.
    /// </summary>
    public const string Winch = "4-" + FileName;

    /// <summary>
    /// The engine that drives a siege tower.
    /// </summary>
    public const string Drive = "5-" + FileName;

    /// <summary>
    /// A length of siege ladder.
    /// </summary>
    public const string Ladder = "6-" + FileName;

    #endregion

    #region Siege workshop

    /// <summary>
    /// The Siege Workshop (<c>BUILDING</c>).
    /// </summary>
    public const string Workshop = "101-" + FileName;

    /// <summary>
    /// The Siege Workshop's crafting (<c>BUILDING_FUNCTIONALITY</c>).
    /// </summary>
    public const string WorkshopWork = "102-" + FileName;

    /// <summary>
    /// The building the structure import makes from <c>Structures/siege-workshop.glb</c> (block 0 of <c>Structures/ids.json</c>): the workshop's
    /// look. Nothing unlocks it.
    /// </summary>
    public const string WorkshopLook = "900000-" + FileName;

    #endregion
}
