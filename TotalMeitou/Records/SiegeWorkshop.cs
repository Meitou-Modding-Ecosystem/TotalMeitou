using System.Numerics;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Production;

namespace TotalMeitou.Records;

/// <summary>
/// The Siege Workshop (docs/siege-workshop.md): an open shed built outdoors, where up to <see cref="Workers"/> people craft siege parts at once, each
/// at a spot of their own: one in front and one at each open side.
/// </summary>
public static class SiegeWorkshop
{
    #region Work spots

    /// <summary>
    /// How many people work at it at once.
    /// </summary>
    public const int Workers = 3;

    /// <summary>
    /// The finished model's half width (local X) and half depth (local Z), in ground units (0.1 m): <c>Structures/siege-workshop.glb</c> at its
    /// .json <c>height</c>, which the import centres. The open front faces +Z.
    /// </summary>
    public const float HalfWidth = 52.5f, HalfDepth = 25.6f;

    /// <summary>
    /// Ground units between the model's edge and where a person stands: room for a body.
    /// </summary>
    public const float Clearance = 6;

    /// <summary>
    /// How near its spot a worker works (the functionality's <c>use range</c>): close, so they walk up to it.
    /// </summary>
    const float OperatorReach = 10;

    /// <summary>
    /// The game's use node (NODE_USE, node type 4): where a machine's worker stands.
    /// </summary>
    const string UseNode = "1183-gamedata.base";

    /// <summary>
    /// The spots in the building's own frame, each with its turn about Y (radians) that points the node's marker (its local -X) at the building:
    /// the front, the right side and the left side.
    /// </summary>
    public static readonly IReadOnlyList<(Vector3 At, float Yaw)> Spots =
    [
        (new Vector3(0, 0, HalfDepth + Clearance), -MathF.PI / 2),
        (new Vector3(HalfWidth + Clearance, 0, 0), 0),
        (new Vector3(-HalfWidth - Clearance, 0, 0), MathF.PI),
    ];

    /// <summary>
    /// Each worker holds a spot of their own, the nearest free one, instead of all crowding round the same one.
    /// </summary>
    public static FurnitureUse Use => new(Ids.Workshop, []);

    #endregion

    #region Records

    /// <summary>
    /// The game's Engineering Bench functionality: crafting with a queue, worked with the ordinary bench animation.
    /// </summary>
    const string BenchWork = "97092-rebirth.mod";

    /// <summary>
    /// The research every game starts with finished (<c>_Default Start</c>).
    /// </summary>
    const string StartResearch = "5359-gamedata.base";

    /// <summary>
    /// The finished parts of one kind its output holds, as on the game's own benches.
    /// </summary>
    const int Holds = 5;

    /// <summary>
    /// The build cost, a draft for the mod's owner to set (docs/siege-workshop.md "Building").
    /// </summary>
    static readonly (string Item, int Count)[] Cost = [("580-gamedata.base", 10), ("42159-gamedata.base", 10)];

    /// <summary>
    /// The workshop's records: its crafting, the building and what unlocks them. Empty without the building the structure import makes from the
    /// model, since there is then nothing to place.
    /// </summary>
    public static IEnumerable<FcsRecord> Build(GameDatabase game) =>
        game.Find(Ids.WorkshopLook) is { Type: FcsRecordType.Building } look ? [Work(game), Building(look), Unlock(game)] : [];

    /// <summary>
    /// The crafting: a bench's queue of siege parts, trained by and training Engineering.
    /// </summary>
    static FcsRecord Work(GameDatabase game)
    {
        var model = RecordKit.Model(game, FcsRecordType.BuildingFunctionality, BenchWork);
        var record = RecordKit.Copy(model, Ids.WorkshopWork, "Siege Workshop", "item crafts", "consumes");

        record.Ints["stat used"] = (int)StatsEnumerated.Engineering;
        record.Ints["max operators"] = Workers;
        record.Floats["use range"] = OperatorReach;
        RecordKit.Links(record, "item crafts", SiegeParts.All.Select(part => (part.Id, Holds)));
        return record;
    }

    /// <summary>
    /// The building: the imported look with the crafting and the work spots. The engine shares a machine's <c>output rate</c> among its
    /// <c>max operators</c>, so a rate of <see cref="Workers"/> lets each of them work as fast as one at an ordinary bench.
    /// </summary>
    static FcsRecord Building(GameRecord look)
    {
        var record = RecordKit.Copy(look, Ids.Workshop, "Siege Workshop", "functionality", "construction");

        record.Ints["max operators"] = Workers;
        record.Floats["output rate"] = Workers;
        record.Bools["has inventory"] = false;
        record.Strings["Description"] = "An open shed for building siege engines in pieces. Up to three engineers work here at once. Queue the parts you"
            + " need, load them into backpacks and carry them to the wall you mean to take.";
        RecordKit.Links(record, "functionality", (Ids.WorkshopWork, 0));
        RecordKit.Links(record, "construction", Cost);
        foreach (var (at, yaw) in Spots) AddSpot(record, at, yaw);
        return record;
    }

    /// <summary>
    /// Adds a use node at <paramref name="at"/>, turned <paramref name="yaw"/> radians about Y.
    /// </summary>
    static void AddSpot(FcsRecord record, Vector3 at, float yaw)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        record.Instances.Add(new FcsInstance { Id = $"usenode{record.Instances.Count + 1}", Target = UseNode, Position = at, Rotation = turn });
    }

    /// <summary>
    /// The start research enabling the workshop and its parts: a bench lists only the crafts a finished research has enabled.
    /// </summary>
    static FcsRecord Unlock(GameDatabase game)
    {
        var change = RecordKit.Change(RecordKit.Model(game, FcsRecordType.Research, StartResearch));
        RecordKit.Links(change, "enable buildings", (Ids.Workshop, 0));
        RecordKit.Links(change, "enable item", SiegeParts.All.Select(part => (part.Id, 0)));
        return change;
    }

    #endregion
}
