using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FleaUI.Brands;

internal sealed class BrandNameRule
{
    public string[] Aliases { get; set; } = Array.Empty<string>();
    public bool Platform { get; set; }
    public string? RequiredTitle { get; set; }
}

// One shared matcher, built at startup; callers cache decisions per template.
internal sealed class BrandNameResolver
{
    private readonly Dictionary<string, string> _aliases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BrandNameRule> _rules;
    private readonly Dictionary<string, Regex> _required = new(StringComparer.Ordinal);
    private readonly Regex _matcher;
    private static readonly Regex Compatibility = new(@"\b(?:for|compatible with|fits)\b|\bдля\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Imitation = new(@"\b(?:replica|imitation|style|inspired|like)\b|\b(?:реплика|имитация|аналог)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Weapon = new(@"\b(?:rifle|pistol|shotgun|submachine gun|machine gun|carbine|винтовка|пистолет|автомат|карабин|ружье|ружьё|пулемет|пулемёт)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Accessory = new(@"\b(?:barrel|slide|grip|stock|mount|adapter|magazine|suppressor|brake|handguard|receiver|sight|rail|handle|trigger|hammer|tube|protector|cap|pad|ammunition|ammo|cartridge|патрон|магазин|ствол|приклад|рукоятка|цевье|цевьё|крепление|адаптер|планка|глушитель|затвор|компенсатор|крышка|прицел)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal BrandNameResolver(Dictionary<string, BrandNameRule> rules)
    {
        _rules = rules;
        foreach (var pair in rules)
        {
            if (!string.IsNullOrEmpty(pair.Value.RequiredTitle))
                _required[pair.Key] = new Regex(pair.Value.RequiredTitle, RegexOptions.CultureInvariant);
            foreach (var alias in pair.Value.Aliases)
            {
                var key = Normalize(alias);
                if (key.Length < 2) continue;
                if (_aliases.TryGetValue(key, out var existing) && existing != pair.Key)
                    throw new InvalidOperationException("Ambiguous manufacturer alias: " + alias);
                _aliases[key] = pair.Key;
            }
        }
        var alternatives = _aliases.Keys.OrderByDescending(x => x.Length).Select(Regex.Escape);
        _matcher = new Regex(@"(?<![\p{L}\p{N}])(?:" + string.Join("|", alternatives) + @")(?![\p{L}\p{N}])", RegexOptions.CultureInvariant);
    }

    internal string? Resolve(string? title)
    {
        if (string.IsNullOrWhiteSpace(title) || title!.IndexOf("!!!", StringComparison.Ordinal) >= 0) return null;
        var compatibility = Compatibility.Match(title);
        if (compatibility.Success) title = title.Substring(0, compatibility.Index);
        if (Imitation.IsMatch(title)) return null;
        var candidates = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in _matcher.Matches(Normalize(title)))
        {
            var brand = _aliases[match.Value];
            if (!_required.TryGetValue(brand, out var required) || required.IsMatch(title)) candidates.Add(brand);
        }
        var makers = candidates.Where(x => !_rules[x].Platform).ToArray();
        if (makers.Length == 1) return makers[0];
        if (makers.Length > 1 || candidates.Count != 1) return null;
        // A bare platform in an accessory title does not establish who made the accessory.
        return Weapon.IsMatch(title) && !Accessory.IsMatch(title) ? candidates.First() : null;
    }

    private static string Normalize(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var c in value.Normalize(NormalizationForm.FormKC))
        {
            if (char.IsLetterOrDigit(c)) result.Append(char.ToLowerInvariant(c));
            else if (result.Length > 0 && result[result.Length - 1] != ' ') result.Append(' ');
        }
        return result.ToString().Trim();
    }
}
