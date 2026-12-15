using System.Text.Json;
using System.Text.RegularExpressions;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace DesktopPet;

internal static class Data
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };
    public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "desktoppet");
#if PERSONAL
    public const string DefaultPet = "ember";
    public static string SaveFile => Path.Combine(Root, "personal.json");
#else
    public const string DefaultPet = "mochi";
    public static string SaveFile => Path.Combine(Root, "profile.json");
#endif
    public static void Log(string message)
    {
        try { Directory.CreateDirectory(Root); File.AppendAllText(Path.Combine(Root, "pet.log"), $"{DateTime.Now:g}  {message}\n"); } catch { }
    }
    public static T Read<T>(string path) where T : class
    {
        if (new FileInfo(path).Length > 2_000_000) throw new InvalidDataException(Locale.T("err.configSize"));
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) ?? throw new InvalidDataException(Locale.T("err.config"));
    }
}

internal sealed class Profile
{
    public int SaveVersion { get; set; }
    public string Language { get; set; } = "auto";
    public string Pet { get; set; } = Data.DefaultPet;
    public Dictionary<string, Needs> NeedsByPet { get; set; } = new();
    public Needs GetNeeds(string id)
    {
        NeedsByPet ??= new();
        if (!NeedsByPet.TryGetValue(id, out var needs) || needs == null)
            NeedsByPet[id] = needs = new();
        return needs;
    }
    public int Size { get; set; } = 128;
    public bool Focus { get; set; }
    public bool Locked { get; set; }
    public bool HideFull { get; set; } = true;
    public bool AutonomousActivities { get; set; } = true;
    public int ExploreMode { get; set; } = 2;
    public bool Walls { get; set; } = true;
    public bool Ledges { get; set; } = true;
    public bool ClearBorder { get; set; }
    public int ClickSize { get; set; } = 1;
    public bool PetCursor { get; set; } = true;
    public int? X { get; set; }
    public int? Y { get; set; }
    public DateTimeOffset FirstDay { get; set; } = DateTimeOffset.Now;
    public double Total { get; set; }
    public int TaskIndex { get; set; } = -1;
    public double Remaining { get; set; }
    public DateTimeOffset Checkpoint { get; set; }
    public bool Paused { get; set; }
    public int Stage => Total switch { >= 72000 => 4, >= 18000 => 3, >= 3600 => 2, >= 600 => 1, _ => 0 };
    public int Days => Math.Max(1, (DateTime.Today - FirstDay.LocalDateTime.Date).Days + 1);
    public bool Active => TaskIndex >= 0 && Remaining > 0;
    public void Start(int index, double seconds, DateTimeOffset now)
    {
        Advance(now); TaskIndex = index; Remaining = seconds; Checkpoint = now; Paused = false;
    }
    public void Stop(DateTimeOffset now) { Advance(now); TaskIndex = -1; Remaining = 0; Paused = false; }
    public bool Advance(DateTimeOffset now)
    {
        if (!Active) return false;
        double dt = Paused ? 0 : Math.Clamp((now - Checkpoint).TotalSeconds, 0, Remaining);
        Checkpoint = now; Total += dt; Remaining -= dt;
        if (Remaining > 0.00001) return false;
        Remaining = 0; TaskIndex = -1; Paused = false; return true;
    }
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Data.Root);
            var path = Data.SaveFile;
            SaveVersion = 4;
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, Data.Json));
            File.Move(path + ".tmp", path, true);
        }
        catch (Exception ex) { Data.Log(ex.Message); }
    }
    public static Profile Load()
    {
        try
        {
            if (File.Exists(Data.SaveFile))
            {
                var p = Data.Read<Profile>(Data.SaveFile);
                if (!Locale.Choices.Contains(p.Language)) p.Language = "auto";
                if (p.SaveVersion < 3)
                {
                    string backup = Data.SaveFile + ".pre-v03.bak";
                    if (!File.Exists(backup)) File.Copy(Data.SaveFile, backup);
                }
                if (p.SaveVersion < 4 && !File.Exists(Data.SaveFile + ".pre-v04.bak"))
                    File.Copy(Data.SaveFile, Data.SaveFile + ".pre-v04.bak");
                p.ExploreMode = Math.Clamp(p.ExploreMode, 0, 3);
                p.ClickSize = Math.Clamp(p.ClickSize, 0, 2);
                p.Size = Math.Clamp(p.Size, 80, 256);
                p.Advance(DateTimeOffset.UtcNow); p.Paused = false;
                return p;
            }
        }
        catch (Exception ex)
        {
            Data.Log(ex.Message);
            throw new InvalidDataException(T("err.save", Data.SaveFile), ex);
        }
        return new();
    }
}

internal sealed class Item
{
    internal bool BasicMeal { get; set; }
    public string? Kind { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public CareKind FoodKind => OnDrop == "bat" || Kind == "toy" ? CareKind.Toy :
        Kind == "snack" || (Kind == null && Fullness is <= 0) ? CareKind.Snack : CareKind.Meal;
    public int? Fullness { get; set; }
    public int? Mood { get; set; }
    public int? Energy { get; set; }
    public string Label { get; set; } = "";
    public string Icon { get; set; } = "star";
    public string Animation { get; set; } = "eat";
    public string OnDrop { get; set; } = "eat";
    public string Roast { get; set; } = "";
    public string Effect { get; set; } = "";
    public int Seconds { get; set; } = 20;
    public string Template { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeedsMovement => Template is "throw_return" or "chase";
    public int Rounds { get; set; } = 3;
    public int Minutes { get; set; } = 10;
    public Dictionary<string, string> Variants { get; set; } = new();
}
internal sealed class ExplorationOptions
{
    public bool CanClimb { get; set; } = true;
    public bool CanJump { get; set; } = true;
    public bool CanSit { get; set; } = true;
    public int[] Grip { get; set; } = [24, 70];
    public int[] Seat { get; set; } = [96, 168];
    public double PreferredHeight { get; set; } = .5;
    public double Activity { get; set; } = .7;
    public Dictionary<string, int> Behaviors { get; set; } = new();
}
internal sealed partial class Pet : IDisposable
{
    public ExplorationOptions Exploration { get; set; } = new();
    public PetPointer Cursor { get; set; } = new();
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Accent { get; set; } = "FFB875";
    public string CareLabel { get; set; } = "喂食";
    static readonly string[] DefaultTitles = ["新伙伴", "小小帮手", "好搭档", "陪伴专家", "桌面之星"];
    public string[] Titles { get; set; } = DefaultTitles;
    public int[] Head { get; set; } = [78, 78];
    public string TailEffect { get; set; } = "heart";
    public string ExpressionLayer { get; set; } = "";
    public string StrokeMotion { get; set; } = "pet";
    public string TouchEffect { get; set; } = "heart";
    public string Greeting { get; set; } = "wave";
    public string Signature { get; set; } = "jump";
    public string[] IdleActions { get; set; } = ["run", "stretch", "nap", "watch"];
    public List<Item> Foods { get; set; } = [];
    public List<Item> Games { get; set; } = [];
    public List<Item> Activities { get; set; } = [];
    public Dictionary<string, Item> Reactions { get; set; } = new();
    public Color Tint => ColorTranslator.FromHtml("#" + Accent);
    public Bitmap Atlas = null!;
    readonly Dictionary<string, Bitmap> icons = new(StringComparer.OrdinalIgnoreCase);
    public void DrawItem(Graphics g, string id, float x, float y, float size, double now)
    {
        if (!icons.TryGetValue(id, out var image)) { Props.Draw(g, id, x, y, size, now); return; }
        var state = g.Save();
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(image, new RectangleF(x - size / 2, y - size / 2, size, size));
        g.Restore(state);
    }
    public Dictionary<string, int[][]> Motions = new();
    public string Title(int level) => Titles == DefaultTitles ? T("title." + level) : Text(Titles[Math.Min(level, Titles.Length - 1)]);
    public int[][] Clip(string id) => Motions.GetValueOrDefault(id) ?? Motions["idle"];
    public double Duration(string id) => Clip(id).Sum(f => f[1]) * .001;
    public int[] Frame(string id, double t, bool repeat = true)
    {
        int ms = (int)(Math.Max(t, 0) * 1000);
        int[][] clip = Clip(id);
        if (repeat) ms %= clip.Sum(f => f[1]);
        foreach (var f in clip) if ((ms -= f[1]) < 0) return f;
        return clip[^1];
    }
    public static Pet Load(string folder, List<string> warnings)
    {
        var pet = Data.Read<Pet>(Path.Combine(folder, "pet.json"));
        var travel = pet.Exploration;
        if (travel == null || travel.Grip is not [>= 0 and < 96, >= 0 and < 197] ||
            travel.Seat is not [>= 0 and < 192, >= 0 and <= 197] || travel.Behaviors == null ||
            travel.Activity is < 0 or > 1 || travel.PreferredHeight is < 0 or > 1 ||
            travel.Behaviors.Values.Any(w => w is < 0 or > 100)) throw new InvalidDataException(T("err.explore"));
        if (!Regex.IsMatch(pet.Id, @"^[a-zA-Z0-9._-]{1,64}$") || string.IsNullOrWhiteSpace(pet.Name) ||
           pet.Head.Length != 2 || pet.Titles.Length < 1 || pet.Titles.Any(string.IsNullOrWhiteSpace) ||
           pet.IdleActions.Any(string.IsNullOrEmpty) || !Regex.IsMatch(pet.Accent, "^[0-9a-fA-F]{6}$") ||
           new[] { pet.Signature, pet.Greeting, pet.StrokeMotion, pet.TouchEffect, pet.TailEffect, pet.CareLabel }.Any(string.IsNullOrEmpty))
            throw new InvalidDataException(T("err.pet"));
        foreach (var (state, reaction) in pet.Reactions)
        {
            if (state is not ("hungry" or "sad" or "happy" or "tired") || string.IsNullOrWhiteSpace(reaction.Animation) ||
                string.IsNullOrWhiteSpace(reaction.Icon) || reaction.Animation is "nap" or "sleep" or "run")
                throw new InvalidDataException(T("err.action", state));
        }
        foreach (Item item in pet.Foods.Concat(pet.Games).Concat(pet.Activities))
        {
            if (string.IsNullOrWhiteSpace(item.Label) || string.IsNullOrWhiteSpace(item.Icon) || item.Animation == null ||
               item.Variants == null || item.Effect == null || item.Roast == null) throw new InvalidDataException(T("err.item"));
            item.Rounds = Math.Clamp(item.Rounds, 1, 20); item.Minutes = Math.Clamp(item.Minutes, 1, 180); item.Seconds = Math.Clamp(item.Seconds, 1, 600);
        }
        if (pet.Foods.Any(f => f.Kind is not (null or "meal" or "snack" or "toy")))
            throw new InvalidDataException(T("err.kind"));
        if (!pet.Foods.Any(f => f.FoodKind == CareKind.Meal && (f.Fullness ?? 45) > 0))
            pet.Foods.Add(new Item { Kind = "meal", Label = "常备餐", BasicMeal = true, Icon = "bowl" });
        pet.Games.RemoveAll(game =>
        {
            if (game.Template == "pointer_enter" || game.NeedsMovement) return false;
            warnings.Add(T("err.skip", pet.DisplayName, pet.LabelOf(game))); return true;
        });
        var file = Path.Combine(folder, "atlas.png");
        if (new FileInfo(file).Length > 32_000_000) throw new InvalidDataException(T("err.atlasSize"));
        using var src = new Bitmap(file);
        if (src.Width > 3072 || src.Height > 9984 || src.Width % 192 != 0 || src.Height % 208 != 0) throw new InvalidDataException(T("err.dim"));
        string motionPath = Path.Combine(folder, "motions.json");
        int count = (src.Width / 192) * (src.Height / 208);
        if (File.Exists(motionPath)) pet.Motions = Data.Read<Dictionary<string, int[][]>>(motionPath);
        else pet.Motions["idle"] = [[0, 600, 0, 0, 0, 64, 100, 152, 110]];
        if (!pet.Motions.ContainsKey("idle") || pet.Motions.Values.Any(frames => frames.Length is < 1 or > 512 ||
            frames.Any(f => f.Length != 9 || f[0] < 0 || f[0] >= count || f[1] is < 10 or > 60000 || f.Skip(2).Any(n => n is < -512 or > 512))))
            throw new InvalidDataException(T("err.motion"));
        pet.Atlas = src.Clone(new Rectangle(0, 0, src.Width, src.Height), PixelFormat.Format32bppPArgb);
        string props = Path.Combine(folder, "props");
        if (Directory.Exists(props))
        {
            try
            {
                foreach (var path in Directory.EnumerateFiles(props, "*.png").Take(64))
                {
                    try
                    {
                        if (new FileInfo(path).Length > 2_000_000) throw new InvalidDataException();
                        using var icon = new Bitmap(path);
                        if (icon.Width > 512 || icon.Height > 512) throw new InvalidDataException();
                        pet.icons.Add(Path.GetFileNameWithoutExtension(path), new Bitmap(icon));
                    }
                    catch (Exception) { warnings.Add(T("err.prop", Path.GetFileName(path))); }
                }
            }
            catch (IOException ex) { warnings.Add(ex.Message); }
        }
        pet.Cursor ??= new();
        pet.Cursor.Load(folder, warnings);
        return pet;
    }
    public void Dispose() { Cursor.Dispose(); Atlas.Dispose(); foreach (var i in icons.Values) i.Dispose(); }
}
internal sealed class Library : IDisposable
{
    public readonly List<Pet> Pets = [];
    public readonly List<string> Warnings = [];
    public readonly string PathRoot;
    public Library(string path)
    {
        PathRoot = path;
        foreach (string folder in Directory.EnumerateDirectories(path).Order())
        {
            if (!File.Exists(Path.Combine(folder, "pet.json"))) continue;
            try
            {
                var pet = Pet.Load(folder, Warnings);
                if (Pets.Exists(p => p.Id == pet.Id)) { pet.Dispose(); throw new InvalidDataException(T("err.duplicate", pet.Id)); }
                Pets.Add(pet);
            }
            catch (Exception e) { Warnings.Add($"{Path.GetFileName(folder)} · {e.Message}"); }
        }
        if (Pets.Count == 0) throw new InvalidDataException(T("err.noPets") + "\n" + string.Join('\n', Warnings));
        foreach (string message in Warnings) Data.Log(message);
    }
    public void Dispose() { foreach (var p in Pets) p.Dispose(); }
}

// The same transform positions the art, hit areas and interactive props.
internal readonly record struct Pose(PointF Foot, float Scale, bool Right, int[] Frame)
{
    public PointF At(float x, float y)
    {
        float flip = Right ? -1 : 1, angle = Frame[4] * MathF.PI / 180, c = MathF.Cos(angle), s = MathF.Sin(angle);
        return new(Foot.X + flip * Scale * (Frame[2] + (x - 96) * c - (y - 104) * s),
                   Foot.Y + Scale * (Frame[3] - 93 + (x - 96) * s + (y - 104) * c));
    }
    public PointF Mouth => At(Frame[5], Frame[6]);
    public PointF Tail => At(Frame[7], Frame[8]);
    public void Draw(Graphics g, Pet pet, string action = "", double elapsed = 0)
    {
        var state = g.Save();
        var p = At(96, 104);
        g.TranslateTransform(p.X, p.Y); g.ScaleTransform(Right ? -Scale : Scale, Scale); g.RotateTransform(Frame[4]);
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
        int cols = pet.Atlas.Width / 192, idx = Frame[0];
        g.DrawImage(pet.Atlas, new Rectangle(-96, -104, 192, 208), idx % cols * 192, idx / cols * 208, 192, 208, GraphicsUnit.Pixel);
#if PERSONAL
        if (pet.ExpressionLayer == "ember" && action != "")
        {
            g.TranslateTransform(-96, -104);
            Expression.Draw(g, idx, action, elapsed);
        }
#endif
        g.Restore(state);
    }
}
