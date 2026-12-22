using Meitou.Data;
using Meitou.Data.Fcs;

namespace TotalMeitou.Records;

/// <summary>
/// One ingredient of a part: the game's item and how many of it one part takes.
/// </summary>
public sealed record Ingredient(string Item, int Count);

/// <summary>
/// One part the Siege Workshop makes.
/// </summary>
/// <param name="Id">Its ITEM's string id.</param>
/// <param name="Name">Its name.</param>
/// <param name="Icon">The game item whose inventory icon it borrows until it has its own.</param>
/// <param name="Hours">Game hours an unskilled worker of an ordinary bench takes over one.</param>
/// <param name="Width">Inventory squares across.</param>
/// <param name="Height">Inventory squares down.</param>
/// <param name="Ingredients">What it is made of: at most <see cref="SiegeParts.MostIngredients"/> kinds.</param>
/// <param name="Text">Its description.</param>
public sealed record SiegePart(string Id, string Name, string Icon, int Hours, int Width, int Height, IReadOnlyList<Ingredient> Ingredients, string Text);

/// <summary>
/// The parts of siege engines (docs/siege-workshop.md "Parts"): made at the Siege Workshop and carried in a backpack to where the engine is built.
/// </summary>
public static class SiegeParts
{
    #region The parts

    /// <summary>
    /// The most kinds of ingredient a part has: a crafting bench has two input sections and never charges for a third (engine
    /// docs/game/buildings-production.md "Crafting").
    /// </summary>
    public const int MostIngredients = 2;

    /// <summary>
    /// The widest and tallest a part is, in inventory squares: the smallest backpack's grid (the Small Backpack's, 8 by 8), so every pack takes any part.
    /// </summary>
    public const int LargestSide = 8;

    const string BuildingMaterial = "580-gamedata.base", IronPlates = "42159-gamedata.base", SteelBars = "579-gamedata.base",
        ArmourPlating = "2288-gamedata.base", Leather = "2292-gamedata.base", Fabrics = "584-gamedata.base", Gears = "42318-changes_otto.mod",
        Hinge = "43396-changes_otto.mod", Motor = "43397-changes_otto.mod", GeneratorCore = "42189-rebirth.mod", GrindMachine = "43863-changes_otto.mod";

    /// <summary>
    /// Every part, in id order. The amounts, hours and sizes are the owner's (docs/siege-workshop.md "Parts").
    /// </summary>
    public static readonly IReadOnlyList<SiegePart> All =
    [
        new(Ids.Frame, "Siege Frame", BuildingMaterial, Hours: 4, Width: 6, Height: 4, [new(BuildingMaterial, 2), new(IronPlates, 2)],
            "A braced section of timber and iron. Stacked and bolted together on site, sections like this make the body of a siege engine."),
        new(Ids.Wheel, "Siege Wheel", Gears, Hours: 4, Width: 4, Height: 4, [new(IronPlates, 2), new(Hinge, 1)],
            "An iron-rimmed wheel with its hub and axle, broad enough to carry a siege engine over broken ground."),
        new(Ids.Plating, "Siege Plating", ArmourPlating, Hours: 4, Width: 4, Height: 4, [new(IronPlates, 2), new(Leather, 1)],
            "An iron panel backed with hide. Hung on the sides of a siege engine, it stops bolts until it is shot to pieces."),
        new(Ids.Winch, "Siege Winch", GrindMachine, Hours: 4, Width: 4, Height: 3, [new(Gears, 2), new(Fabrics, 2)],
            "A geared winch wound with thick rope. It lowers a drawbridge gently and hauls it up again."),
        new(Ids.Drive, "Siege Drive", GeneratorCore, Hours: 4, Width: 5, Height: 4, [new(GeneratorCore, 1), new(Motor, 2)],
            "A generator core and a pair of motors in one housing. It moves a siege tower that no crew could push."),
        new(Ids.Ladder, "Siege Ladder Section", SteelBars, Hours: 4, Width: 8, Height: 2, [new(BuildingMaterial, 1), new(SteelBars, 1)],
            "A length of siege ladder. Join enough of them and the hooks at the top will reach over a wall."),
    ];

    #endregion

    #region Records

    /// <summary>
    /// What an hour's work adds to a part's worth: its ingredients' worth plus 2% per hour, as in the author's other mods. The game prices an item
    /// with <c>ingredients</c> as their worth times 1 + its <c>profitability</c>.
    /// </summary>
    const float WorkMarkup = 0.02f;

    /// <summary>
    /// The hundredths of an item an <c>ingredients</c> value counts in.
    /// </summary>
    const int WholeItem = 100;

    /// <summary>
    /// The parts' ITEM records.
    /// </summary>
    public static IEnumerable<FcsRecord> Build(GameDatabase game) => All.Select(part => Item(game, part));

    /// <summary>
    /// One part: a trade good as heavy as what went into it. On the ground it is a stack of Building Material, whose model every part shares for now.
    /// </summary>
    static FcsRecord Item(GameDatabase game, SiegePart part)
    {
        var record = RecordKit.Copy(RecordKit.Model(game, FcsRecordType.Item, BuildingMaterial), part.Id, part.Name, "ingredients");

        record.Ints["item function"] = 0;
        record.Ints["inventory footprint width"] = part.Width;
        record.Ints["inventory footprint height"] = part.Height;
        record.Ints["stackable"] = 1;
        record.Ints["production time"] = part.Hours;
        record.Floats["weight kg"] = part.Ingredients.Sum(i => i.Count * RecordKit.Model(game, FcsRecordType.Item, i.Item).GetFloat("weight kg"));
        record.Floats["profitability"] = WorkMarkup * part.Hours;
        record.Bools["trade item"] = true;
        record.Strings["description"] = part.Text;
        record.Filenames["icon"] = RecordKit.Model(game, FcsRecordType.Item, part.Icon).Filenames["icon"];

        RecordKit.Links(record, "ingredients", part.Ingredients.Select(i => (i.Item, i.Count * WholeItem)));
        return record;
    }

    #endregion
}
