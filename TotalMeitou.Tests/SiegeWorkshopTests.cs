using System.Numerics;
using System.Text.Json;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.Gameplay.Construction;
using TotalMeitou.Records;

namespace TotalMeitou.Tests;

/// <summary>
/// The Siege Workshop and its parts (docs/siege-workshop.md): the parts' own rules, the work spots against the model, and the records read back as the
/// game reads them (those need a game install and skip without one).
/// </summary>
public sealed class SiegeWorkshopTests
{
    #region Parts

    [Fact]
    public void Every_part_can_be_charged_for_and_carried()
    {
        Assert.All(SiegeParts.All, part =>
        {
            Assert.InRange(part.Ingredients.Count, 1, SiegeParts.MostIngredients);
            Assert.InRange(part.Width, 1, SiegeParts.LargestSide);
            Assert.InRange(part.Height, 1, SiegeParts.LargestSide);
            Assert.All(part.Ingredients, i => Assert.True(i.Count > 0));
        });
    }

    [Fact]
    public void No_two_parts_share_an_id_or_a_name()
    {
        Assert.Equal(SiegeParts.All.Count, SiegeParts.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(SiegeParts.All.Count, SiegeParts.All.Select(p => p.Name).Distinct().Count());
    }

    #endregion

    #region Model

    [Fact]
    public void The_model_stands_five_metres_tall_and_only_outdoors()
    {
        using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(Structures(), "siege-workshop.json")));

        Assert.Equal(5, settings.RootElement.GetProperty("height").GetSingle());
        Assert.Equal("outdoor", settings.RootElement.GetProperty("placement").GetString());
    }

    [Fact]
    public void The_look_is_the_models_own_block()
    {
        using var ids = JsonDocument.Parse(File.ReadAllText(Path.Combine(Structures(), "ids.json")));
        int block = ids.RootElement.GetProperty("blocks").GetProperty("siege-workshop").GetInt32();

        Assert.Equal(Ids.WorkshopLook, $"{900000 + 100 * block}-{Ids.FileName}");
    }

    [Fact]
    public void The_spots_stand_clear_of_the_model_at_its_front_and_both_sides()
    {
        var half = ModelHalf();
        Assert.Equal(SiegeWorkshop.HalfWidth, half.X, 0.1f);
        Assert.Equal(SiegeWorkshop.HalfDepth, half.Y, 0.1f);

        Assert.Equal(SiegeWorkshop.Workers, SiegeWorkshop.Spots.Count);
        Assert.Contains(SiegeWorkshop.Spots, s => s.At.X == 0 && s.At.Z > half.Y);
        Assert.Contains(SiegeWorkshop.Spots, s => s.At.Z == 0 && s.At.X > half.X);
        Assert.Contains(SiegeWorkshop.Spots, s => s.At.Z == 0 && s.At.X < -half.X);
    }

    [Fact]
    public void Every_spot_points_at_the_building()
    {
        Assert.All(SiegeWorkshop.Spots, spot =>
        {
            var marker = Vector3.Transform(-Vector3.UnitX, Quaternion.CreateFromAxisAngle(Vector3.UnitY, spot.Yaw));
            Assert.Equal(-1, Vector3.Dot(marker, Vector3.Normalize(spot.At)), 0.001f);
        });
    }

    /// <summary>
    /// The model's half width and half depth in ground units at its finished height, as the structure import scales and centres it.
    /// </summary>
    static Vector2 ModelHalf()
    {
        byte[] glb = File.ReadAllBytes(Path.Combine(Structures(), "siege-workshop.glb"));
        using var json = JsonDocument.Parse(glb.AsMemory(20, BitConverter.ToInt32(glb, 12)));
        var root = json.RootElement;
        int positions = root.GetProperty("meshes")[0].GetProperty("primitives")[0].GetProperty("attributes").GetProperty("POSITION").GetInt32();
        var accessor = root.GetProperty("accessors")[positions];
        float Side(int axis) => accessor.GetProperty("max")[axis].GetSingle() - accessor.GetProperty("min")[axis].GetSingle();

        float scale = 10 * 5 / Side(1);
        return new Vector2(Side(0), Side(2)) * scale / 2;
    }

    /// <summary>
    /// The mod's <c>Structures</c> folder, found walking up from the test's output folder.
    /// </summary>
    static string Structures()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "TotalMeitou", "Structures");
            if (Directory.Exists(path)) return path;
        }

        throw new DirectoryNotFoundException("No TotalMeitou/Structures above " + AppContext.BaseDirectory);
    }

    #endregion

    #region Records in the game's data

    /// <summary>
    /// The base game with the mod's records applied, or null without an install.
    /// </summary>
    static readonly Lazy<GameDatabase?> Loaded = new(Load);

    [Fact]
    public void Three_engineers_work_at_it_each_as_fast_as_at_an_ordinary_bench()
    {
        var machine = Machine();

        Assert.Equal(3, machine.MaxOperators);
        Assert.Equal(1, machine.Rate, 0.001f);
        Assert.Equal((int)StatsEnumerated.Engineering, machine.Stat);
    }

    [Fact]
    public void It_crafts_every_part_from_exactly_its_ingredients()
    {
        var game = Game();
        var bench = CraftBench.From(game, game.Find(Ids.WorkshopWork)!)!;
        Assert.Equal(SiegeParts.All.Select(p => p.Id), bench.Options.Select(o => o.Item));

        Assert.All(SiegeParts.All.Zip(bench.Options), made =>
        {
            var recipe = bench.Recipe(game, GameConstants.FromDatabase(game), made.Second, []);
            Assert.Equal(made.First.Hours, recipe.Hours);
            Assert.Equal(made.First.Ingredients.Select(i => new CraftInput(i.Item, i.Count)), recipe.Inputs);
        });
    }

    [Fact]
    public void A_new_game_has_the_workshop_and_its_parts_unlocked()
    {
        var start = Game().Find("5359-gamedata.base")!;

        Assert.Contains(start.GetReferences("enable buildings"), r => r.TargetStringId == Ids.Workshop);
        Assert.All(SiegeParts.All, part => Assert.Contains(start.GetReferences("enable item"), r => r.TargetStringId == part.Id));
        Assert.True(start.GetReferences("enable buildings").Count > 1, "the start research lost the game's own buildings");
    }

    [Fact]
    public void Every_part_weighs_what_went_into_it()
    {
        var game = Game();

        Assert.All(SiegeParts.All, part =>
            Assert.Equal(part.Ingredients.Sum(i => i.Count * game.Find(i.Item)!.GetFloat("weight kg")), game.Find(part.Id)!.GetFloat("weight kg"), 0.01f));
    }

    [Fact]
    public void Every_part_lies_on_the_ground_as_building_material_with_an_icon_of_its_own()
    {
        var game = Game();
        var material = game.Find("580-gamedata.base")!;
        var parts = SiegeParts.All.Select(p => game.Find(p.Id)!).ToList();

        Assert.All(parts, part =>
        {
            Assert.Equal(material.Filenames["mesh"], part.Filenames["mesh"]);
            Assert.Equal(material.Filenames["physics file"], part.Filenames["physics file"]);
            Assert.Equal(material.GetReferences("material").Select(r => r.TargetStringId), part.GetReferences("material").Select(r => r.TargetStringId));
        });
        Assert.Equal(parts.Count, parts.Select(p => p.Filenames["icon"]).Distinct().Count());
    }

    [Fact]
    public void Without_its_model_there_is_no_workshop()
    {
        Assert.Empty(SiegeWorkshop.Build(new GameDatabase()));
    }

    /// <summary>
    /// The workshop as the game's machines read it.
    /// </summary>
    static MachineData Machine() => MachineData.From(Game(), Game().Find(Ids.Workshop)!)!;

    /// <summary>
    /// The loaded game, or a skip when there is no install.
    /// </summary>
    static GameDatabase Game()
    {
        Assert.SkipWhen(Loaded.Value is null, "No game install (KENSHI_PATH).");
        return Loaded.Value!;
    }

    /// <summary>
    /// Loads the base game, then the building the structure import would add, then the mod's records.
    /// </summary>
    static GameDatabase? Load()
    {
        if (GameInstall.Locate() is not { } install) return null;

        return GameDatabase.Load(LoadOrder.BaseGame(install), game =>
        {
            game.Apply(FileOf([new FcsRecord { StringId = Ids.WorkshopLook, Flags = 0x10, Name = "look", RecordType = FcsRecordType.Building }]), Ids.FileName);
            game.Apply(FileOf([.. SiegeParts.Build(game), .. SiegeWorkshop.Build(game)]), Ids.FileName);
        });
    }

    /// <summary>
    /// The records as a data file.
    /// </summary>
    static FcsFile FileOf(FcsRecord[] records)
    {
        var file = new FcsFile { Author = "", Description = "" };
        file.Records.AddRange(records);
        for (int k = 0; k < records.Length; k++) records[k].Id = k + 1;

        file.NextId = records.Length + 1;
        return file;
    }

    #endregion
}
