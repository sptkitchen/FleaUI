using FleaUI.Client;
using EFT;
using System.Text.RegularExpressions;

static string Slots(string text) => string.Join(",", Regex.Matches(text, @"\{(\d+)(?:[^}]*)\}").Select(m => m.Groups[1].Value).Order());

var manager = LocalizationManager.Instance = new LocalizationManager();
foreach (var (key, (ru, en)) in AlternativeLocale.Labels)
{
    manager.Culture = "ru-RU";
    if (string.IsNullOrWhiteSpace(ru) || AlternativeLocale.Text(key) != ru) throw new Exception($"Missing Russian label {key}");
    manager.Culture = "en-US";
    if (string.IsNullOrWhiteSpace(en) || AlternativeLocale.Text(key) != en || Regex.IsMatch(en, "[А-Яа-яЁё]"))
        throw new Exception($"Missing English label {key}");
    if (Slots(ru) != Slots(en)) throw new Exception($"Inconsistent format arguments in {key}");
}
manager.Culture = "";
LocalizationManager.DefaultLanguage = "RU";
if (!AlternativeLocale.IsRussian) throw new Exception("Default culture ignored");
LocalizationManager.Instance = null;
LocalizationManager.DefaultLanguage = null;
if (AlternativeLocale.IsRussian || AlternativeLocale.Text("unknown", "fallback") != "fallback") throw new Exception("Invalid fallback");
Console.WriteLine($"PASS {AlternativeLocale.Labels.Count} RU/EN label pairs and fallback languages");

namespace EFT
{
    public sealed class LocalizationManager
    {
        public static LocalizationManager? Instance { get; set; }
        public static string? DefaultLanguage { get; set; }
        public string? Culture { get; set; }
    }
}
