using System.Text.Json;
using FleaUI.Brands;

static Dictionary<string, T> Load<T>(string file) =>
    JsonSerializer.Deserialize<Dictionary<string, T>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)))!;

var brands = Load<string>("brands.json");
var items = Load<string>("items.json");
var rules = Load<BrandNameRule>("brand-name-rules.json");
foreach (var id in items.Values.Concat(rules.Keys).Distinct())
    if (!brands.TryGetValue(id, out var name) || string.IsNullOrWhiteSpace(name))
        throw new Exception($"Missing brand name for {id}");

var resolver = new BrandNameResolver(rules);
void Expect(string title, string? expected)
{
    var actual = resolver.Resolve(title);
    if (actual != expected) throw new Exception($"{title}: expected {expected}, found {actual}");
}

Expect("Magpul stock for Colt M4", "magpul");
Expect("Приклад Magpul для Colt M4", "magpul");
Expect("Colt M4 rifle", "colt");
Expect("Карабин Colt M4", "colt");
Expect("Stock for Colt M4", null);
Expect("Приклад для Colt M4", null);
Expect("Реплика EOTech", null);
Expect("EOTech replica", null);
Expect("Magpul EOTech", null);

LogoStyleMath.Fit(320, 80, 0.4f, 96, 34, 1, out var width, out var height);
if (width <= 0 || width > 96 || height > 34 || Math.Abs(width / height - 4) > .001f)
    throw new Exception("Badge did not fit its slot at the original aspect ratio");
if (LogoStyleMath.Ink(255, 255, 255, 255, "DarkInk") != 0 ||
    LogoStyleMath.Ink(0, 0, 0, 255, "DarkInk") != 255 ||
    LogoStyleMath.Ink(255, 255, 255, 0, "LightInk") != 0)
    throw new Exception("Mask failed to preserve transparency or separate foreground from background");
Console.WriteLine($"PASS {brands.Count} brands, {items.Count} mappings, RU/EN name matching and badge rendering math");
