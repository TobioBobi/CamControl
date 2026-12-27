using System.Text.Json;

namespace CamControl;

internal static class PresetSettings
{
    public static string FilePath => Path.Combine(Path.GetDirectoryName(CameraSettings.FilePath)!, "buttons.json");
    private static readonly int[] defaultButtons = [1, 2, 3, 4, 5, 6, 9];
    public static string DefaultName(int number) => Texts.Format(Texts.Preset_DefaultName, number);
    public static Dictionary<int, string> Defaults() => defaultButtons.ToDictionary(number => number, DefaultName);

    public static string Caption(int number, string name) =>
        name == $"Preset {number}" || name == DefaultName(number) ? name : $"{name} ({number})";

    public static bool IsValidNumber(int number) => number is >= 0 and <= 254 && number is not (>= 90 and <= 99);
    public static Dictionary<int, int> DefaultNumbers() => defaultButtons.ToDictionary(number => number, number => number);
    private sealed record Configuration(Dictionary<int, string> Names, Dictionary<int, int> Numbers);

    public static Dictionary<int, int> LoadNumbers(string? path = null)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path ?? FilePath));
            if (document.RootElement.TryGetProperty("Numbers", out var value))
            {
                var numbers = value.Deserialize<Dictionary<int, int>>();
                if (numbers != null && DefaultNumbers().Keys.All(numbers.ContainsKey) &&
                    numbers.Count == 7 && numbers.Values.All(IsValidNumber) && numbers.Values.Distinct().Count() == 7)
                    return numbers;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { }
        return DefaultNumbers();
    }

    public static Dictionary<int, string> Load(string? path = null) => Load(path, out _);

    public static Dictionary<int, string> Load(string? path, out HashSet<int> storedNameButtons)
    {
        var names = Defaults();
        var stored = LoadStoredNames(path);
        storedNameButtons = stored.Keys.ToHashSet();
        foreach (var (number, name) in stored)
            names[number] = name;
        return names;
    }

    private static Dictionary<int, string> LoadStoredNames(string? path)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path ?? FilePath));
            var root = document.RootElement;
            var stored = (root.TryGetProperty("Names", out var value) ? value : root).Deserialize<Dictionary<int, string>>();
            if (stored != null)
                return stored.Where(pair => defaultButtons.Contains(pair.Key) && IsValidName(pair.Value))
                    .ToDictionary(pair => pair.Key, pair => pair.Value.Trim());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { }
        return new();
    }

    public static bool IsValidName(string? name) => !string.IsNullOrWhiteSpace(name) &&
        name.Trim().Length <= 32 && !name.Any(char.IsControl);

    public static void Save(IReadOnlyDictionary<int, string> names, string? path = null)
        => SaveConfiguration(names, LoadNumbers(path), path);

    public static void SaveConfiguration(IReadOnlyDictionary<int, string> names, IReadOnlyDictionary<int, int> numbers, string? path = null, IReadOnlySet<int>? storedNameButtons = null)
    {
        if (numbers.Count != 7 || !DefaultNumbers().Keys.All(numbers.ContainsKey) ||
            !numbers.Values.All(IsValidNumber) || numbers.Values.Distinct().Count() != 7)
            throw new ArgumentException(Texts.Preset_InvalidNumbers);
        var validated = Defaults();
        foreach (int number in validated.Keys.ToArray())
        {
            if (!names.TryGetValue(number, out var name) || !IsValidName(name))
                throw new ArgumentException(Texts.Preset_InvalidName);
            validated[number] = name.Trim();
        }
        // Preserve the session's explicit names, including legacy names equal to
        // a default. Untouched generated names continue to follow the UI language.
        if (storedNameButtons != null)
            validated = validated.Where(pair => storedNameButtons.Contains(pair.Key) || pair.Value != DefaultName(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
        path ??= FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Configuration(validated, new Dictionary<int, int>(numbers))));
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
