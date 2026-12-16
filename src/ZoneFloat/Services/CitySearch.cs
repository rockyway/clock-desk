using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace ZoneFloat.Services;

internal sealed record Country(string Code, string Code3, string Name, string Key);

internal sealed record Region(string Name, string Key);

/// <param name="Key">Lower-case name without accents.</param>
/// <param name="Alternates">Other spellings as "|saigon|sgn|", or an empty string.</param>
internal sealed record City(string Name, string Key, string Alternates, Country? Country, Region? Region, string TimeZoneId)
{
    public string Place => string.Join(", ",
        new[] { Name, Region?.Name == Name ? null : Region?.Name, Country?.Name == Name ? null : Country?.Name }
            .Where(s => !string.IsNullOrEmpty(s)));
}

/// <summary>Offline search over the embedded GeoNames list, which is sorted by population.</summary>
internal sealed class CitySearch
{
    private static Task<CitySearch>? _shared;
    private readonly List<City> _cities = new(71_000);

    public static Task<CitySearch> Shared => _shared ??= Task.Run(() => new CitySearch());

    public IReadOnlyList<City> Cities => _cities;

    public CitySearch()
    {
        _cities.Add(new City("UTC", "utc", "|gmt|zulu|coordinated universal time|", null, null, "Etc/UTC"));
        var countries = new Dictionary<string, Country>();
        var regions = new Dictionary<string, Region>();
        var zones = new Dictionary<string, string>();

        using var raw = Assembly.GetExecutingAssembly().GetManifestResourceStream("cities.tsv.gz")
                        ?? throw new InvalidOperationException("The city list is missing from the build.");
        using var reader = new StreamReader(new GZipStream(raw, CompressionMode.Decompress), Encoding.UTF8);
        while (reader.ReadLine() is { } line)
        {
            var f = line.Split('\t');
            if (f is ["C", _, _, _])
                countries[f[1]] = new Country(f[1].ToLowerInvariant(), f[2].ToLowerInvariant(), f[3], Fold(f[3]));
            else if (f is ["R", _, _])
                regions[f[1]] = new Region(f[2], Fold(f[2]));
            else if (f.Length == 6)
            {
                if (!zones.TryGetValue(f[4], out var zone)) zones[f[4]] = zone = f[4];
                _cities.Add(new City(f[0], f[1].Length > 0 ? f[1] : Fold(f[0]),
                    f[5].Length > 0 ? $"|{f[5]}|" : "",
                    countries.GetValueOrDefault(f[2]), regions.GetValueOrDefault($"{f[2]}.{f[3]}"), zone));
            }
        }
    }

    public List<City> Find(string query, int limit = 40)
    {
        var text = Fold(query).Trim();
        if (text.Length == 0) return [];
        var words = text.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return [];

        // One bucket per rank. Cities arrive by population, so each bucket stays sorted.
        var buckets = new List<City>[7];
        for (var i = 0; i < buckets.Length; i++) buckets[i] = [];
        foreach (var city in _cities)
        {
            var rank = Rank(city, text, words);
            if (rank >= 0 && buckets[rank].Count < limit) buckets[rank].Add(city);
        }
        return buckets.SelectMany(b => b).Take(limit).ToList();
    }

    private static int Rank(City c, string text, string[] words)
    {
        // There is a town called Japan in Java, so a country name counts as much as an exact city name.
        if (c.Key == text || IsCountryName(c.Country, text)) return 0;
        if (c.Key.StartsWith(text, StringComparison.Ordinal)) return 1;
        if (c.Alternates.Length > 0 && c.Alternates.Contains("|" + text, StringComparison.Ordinal)) return 2;
        if (IsCountry(c.Country, text)) return 3;
        if (c.Region?.Key.StartsWith(text, StringComparison.Ordinal) == true) return 4;
        if (words.Length > 1 && words.All(w => MatchesAnywhere(c, w)))
            return c.Key.StartsWith(words[0], StringComparison.Ordinal) ? 1 : 5;
        if (text.Length >= 3 && (c.Key.Contains(text, StringComparison.Ordinal) ||
                                 c.TimeZoneId.Contains(text.Replace(' ', '_'), StringComparison.OrdinalIgnoreCase)))
            return 6;
        return -1;
    }

    private static bool MatchesAnywhere(City c, string word) =>
        c.Key.Contains(word, StringComparison.Ordinal)
        || c.Alternates.Contains("|" + word, StringComparison.Ordinal)
        || c.Region?.Key.Contains(word, StringComparison.Ordinal) == true
        || c.Country?.Key.Contains(word, StringComparison.Ordinal) == true
        || IsCountry(c.Country, word);

    /// <summary>A full name or everyday abbreviation. Other codes rank lower: "lo" is more often London than Laos.</summary>
    private static bool IsCountryName(Country? c, string text) =>
        c is not null && (c.Key == text || text switch
        {
            "uk" => c.Code == "gb",
            "us" or "usa" => c.Code == "us",
            "uae" => c.Code == "ae",
            _ => false,
        });

    private static bool IsCountry(Country? c, string text) =>
        c is not null && (IsCountryName(c, text) || c.Code == text || c.Code3 == text
                          || (text.Length >= 3 && c.Key.StartsWith(text, StringComparison.Ordinal)));

    /// <summary>Lower-cases and drops accents. Keep in step with fold() in tools/build_cities.py.</summary>
    internal static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(ch switch
            {
                'ø' => "o", 'ł' => "l", 'đ' => "d", 'ß' => "ss", 'æ' => "ae", 'œ' => "oe",
                'ı' => "i", 'ð' => "d", 'þ' => "th", _ => ch.ToString(),
            });
        }
        return sb.ToString();
    }
}
