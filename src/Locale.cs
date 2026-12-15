global using static DesktopPet.Locale;
using System.Globalization;
using System.Text.Json;

namespace DesktopPet;

// Application strings are compiled into the single-file executable. Pet labels
// stay with the pack, and are resolved when drawn so switching never reloads a pet.
internal static class Locale
{
    public static readonly string[] Choices = ["auto", "zh-Hans", "en", "ja"];
    public static string Code { get; private set; } = Resolve("auto");
    static readonly Dictionary<string, Dictionary<string, string>> tables =
        Choices.Skip(1).ToDictionary(code => code, code =>
        {
            using var stream = typeof(Locale).Assembly.GetManifestResourceStream($"Locale.{code}.json")
                ?? throw new InvalidDataException(code);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
        });

    public static string Resolve(string? choice, string? system = null)
    {
        if (choice is "en" or "zh-Hans" or "ja") return choice;
        string lang = (system ?? CultureInfo.CurrentUICulture.Name).Split('-')[0].ToLowerInvariant();
        return lang switch { "zh" => "zh-Hans", "ja" => "ja", _ => "en" };
    }
    public static void Select(string? choice) => Code = Resolve(choice);
    public static string Native(string code) => code switch
    {
        "zh-Hans" => "简体中文",
        "en" => "English",
        "ja" => "日本語",
        _ => T("language.auto")
    };
    public static string FontName => Code switch
    {
        "ja" => "Yu Gothic UI",
        "en" => "Segoe UI",
        _ => "Microsoft YaHei UI"
    };
    public static CultureInfo Numbers => CultureInfo.GetCultureInfo(Code);
    public static string T(string key, params object[] values)
    {
        var template = tables[Code].GetValueOrDefault(key) ?? tables["en"].GetValueOrDefault(key) ?? key;
        return values.Length == 0 ? template : string.Format(Numbers, template, values);
    }
    public static string MotionName(string id)
    {
        string key = "anim." + id;
        return tables["en"].ContainsKey(key) ? T(key) : id;
    }

    internal static void ValidateTables()
    {
        var master = tables["en"];
        foreach (var (locale, entries) in tables)
        {
            if (!entries.Keys.ToHashSet().SetEquals(master.Keys))
                throw new InvalidDataException($"Incomplete translation: {locale}");
            foreach (var (key, value) in entries)
            {
                static int Args(string format) => System.Text.CompositeFormat.Parse(format).MinimumArgumentCount;
                if (string.IsNullOrWhiteSpace(value) || Args(value) != Args(master[key]))
                    throw new InvalidDataException($"Invalid translation: {locale}/{key}");
            }
        }
    }
}

internal sealed partial class Pet
{
    public Dictionary<string, Dictionary<string, string>> Translations { get; set; } = new();
    public string Text(string source)
    {
        if (Translations != null && Translations.TryGetValue(Code, out var entries) &&
            entries != null && entries.TryGetValue(source, out var value) && !string.IsNullOrWhiteSpace(value))
            return value;
        return source;
    }
    public string DisplayName => Text(Name);
    public string FeedName => CareLabel == "喂食" && Text(CareLabel) == CareLabel ? T("food") : Text(CareLabel);
    public string LabelOf(Item item) => item.BasicMeal ? T("food.fallback") : Text(item.Label);
}
