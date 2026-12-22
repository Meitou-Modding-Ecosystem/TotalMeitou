using Meitou.Data;
using Meitou.Data.Fcs;

namespace TotalMeitou.Records;

/// <summary>
/// Shared steps for making records from the merged game data: finding a record, copying it and linking records.
/// </summary>
static class RecordKit
{
    /// <summary>
    /// The flags of a record a data file adds, and of one that changes another file's.
    /// </summary>
    const uint Added = 0x10, Changed = 1;

    /// <summary>
    /// The game's record of <paramref name="type"/> with string id <paramref name="id"/>. Throws when the data has none, naming it.
    /// </summary>
    public static GameRecord Model(GameDatabase game, FcsRecordType type, string id) =>
        game.Find(id) is { } record && record.Type == type ? record : throw new InvalidOperationException($"The game data has no {type} {id}.");

    /// <summary>
    /// A copy of <paramref name="model"/> under a new id and name: every field, and every link but those named in <paramref name="skip"/>.
    /// </summary>
    public static FcsRecord Copy(GameRecord model, string id, string name, params string[] skip)
    {
        var record = new FcsRecord { StringId = id, Flags = Added, Name = name, RecordType = model.Type };
        CopyFields(model, record);
        foreach (string list in model.ReferenceLists)
        {
            if (!skip.Contains(list)) record.References[list] = [.. model.GetReferences(list).Select(Link)];
        }

        return record;
    }

    /// <summary>
    /// A change of <paramref name="record"/>, holding only what the caller sets on it.
    /// </summary>
    public static FcsRecord Change(GameRecord record) =>
        new() { StringId = record.StringId, Flags = Changed, Name = record.Name, RecordType = record.Type };

    /// <summary>
    /// Sets <paramref name="list"/> to links to <paramref name="targets"/>, each with its first value.
    /// </summary>
    public static void Links(FcsRecord record, string list, params IEnumerable<(string Target, int Value)> targets) =>
        record.References[list] = [.. targets.Select(t => new FcsReference(t.Target, t.Value, 0, 0))];

    /// <summary>
    /// Copies every field of a merged record but its links.
    /// </summary>
    static void CopyFields(GameRecord from, FcsRecord to)
    {
        foreach (var (key, value) in from.Bools) to.Bools[key] = value;
        foreach (var (key, value) in from.Floats) to.Floats[key] = value;
        foreach (var (key, value) in from.Ints) to.Ints[key] = value;
        foreach (var (key, value) in from.Vector3S) to.Vector3S[key] = value;
        foreach (var (key, value) in from.Vector4S) to.Vector4S[key] = value;
        foreach (var (key, value) in from.Strings) to.Strings[key] = value;
        foreach (var (key, value) in from.Filenames) to.Filenames[key] = value;
    }

    /// <summary>
    /// A merged link as a data file's.
    /// </summary>
    static FcsReference Link(GameReference link) => new(link.TargetStringId, link.Values.Value0, link.Values.Value1, link.Values.Value2);
}
