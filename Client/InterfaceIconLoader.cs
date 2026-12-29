using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace FleaUI.Client;

internal static class InterfaceIconLoader
{
    private const string Prefix = "afm-icon://";
    private static readonly Dictionary<string, string> CategoryFiles = new(StringComparer.Ordinal)
    {
        ["alternative-cart"] = "basket.png",
        ["5b5f78dc86f77409407a7f8e"] = "weapons.png",
        ["5b5f71a686f77447ed5636ab"] = "weapon_parts.png",
        ["5b47574386f77428ca22b346"] = "ammo.png",
        ["5b47574386f77428ca22b33f"] = "gear.png",
        ["5b47574386f77428ca22b344"] = "medication.png",
        ["5b47574386f77428ca22b340"] = "provisions.png",
        ["5b47574386f77428ca22b342"] = "keys.png",
        ["5b47574386f77428ca22b33e"] = "barter_items.png",
        ["5b47574386f77428ca22b343"] = "maps.png",

        ["5b5f792486f77447ed5636b3"] = "pistols.png",
        ["5b5f796a86f774093f2ed3c0"] = "submachine.png",
        ["5b5f794b86f77409407a7f92"] = "shotguns.png",
        ["5b5f78e986f77447ed5636b1"] = "carbines.png",
        ["5b5f78fc86f77409407a7f90"] = "assault_rifles.png",
        ["5b5f79a486f77409407a7f94"] = "machineguns.png",
        ["5b5f791486f774093f2ed3be"] = "marksmans.png",
        ["5b5f798886f77447ed5636b5"] = "sniper.png",
        ["5b5f79d186f774093f2ed3c2"] = "grenade_launcher.png",
        ["5b5f7a2386f774093f2ed3c4"] = "throwables.png",
        ["5b5f7a0886f77409407a7f96"] = "melee.png",
        ["5b5f79eb86f77447ed5636b7"] = "special_weapon.png",

        ["alternative-ammo-pistol"] = "pistol_ammo.png",
        ["alternative-ammo-intermediate"] = "intermediate_ammo.png",
        ["alternative-ammo-rifle"] = "rifle_ammo.png",
        ["alternative-ammo-shotgun"] = "shotgun_ammo.png",
        ["5b47574386f77428ca22b33c"] = "ammo_packs.png",

        ["alternative-equipment-helmets"] = "helmets.png",
        ["alternative-equipment-rigs"] = "rigs.png",
        ["alternative-equipment-body-armor"] = "body_armor.png",
        ["alternative-equipment-components"] = "components.png",
        ["alternative-equipment-headphones"] = "head_system.png",
        ["alternative-equipment-face-armor"] = "armored_masks.png",
        ["alternative-equipment-backpacks"] = "backpacks.png",
        ["alternative-equipment-containers"] = "large_containers.png",
        ["alternative-equipment-cosmetics"] = "cosmetics.png",
        ["alternative-helmets-armored"] = "helmets.png",
        ["alternative-helmets-headwear"] = "headwear.png",
        ["alternative-components-helmets"] = "helmets.png",
        ["alternative-components-plates"] = "components.png",
        ["alternative-cosmetics-face"] = "balaclavas.png",
        ["alternative-cosmetics-eyewear"] = "glasses.png",
        ["alternative-face-armor-masks"] = "armored_masks.png",
        ["alternative-face-armor-eyewear"] = "armored_glasses.png",
        ["alternative-headphones-mounted"] = "head_system.png",
        ["alternative-headphones-standalone"] = "head_system.png",
        ["alternative-containers-portable"] = "portable_containers.png",
        ["alternative-containers-large"] = "large_containers.png",
        ["alternative-containers-secured"] = "secure_containers.png",
        ["alternative-rigs-armored"] = "armor_rigs.png",
        ["alternative-rigs-unarmored"] = "rigs.png",

        ["alternative-parts-all"] = "weapon_parts.png",
        ["alternative-parts-core"] = "core.png",
        ["alternative-parts-barrel"] = "barrels.png",
        ["alternative-parts-ergo"] = "stocks.png",
        ["alternative-parts-sights"] = "optics.png",
        ["alternative-parts-tactical"] = "tactical_devices.png",
        ["alternative-parts-mounts"] = "mounts.png",
        ["alternative-parts-magazines"] = "magazine_11-30.png",
        ["alternative-core-receivers"] = "receivers.png",
        ["alternative-core-gas"] = "gas_system.png",
        ["alternative-core-charging"] = "charging_handles.png",
        ["alternative-core-other"] = "miscellaneous_parts.png",
        ["alternative-barrel-barrels"] = "barrels.png",
        ["alternative-barrel-muzzle"] = "muzzle_devices.png",
        ["alternative-barrel-suppressors"] = "suppressors.png",
        ["alternative-barrel-adapters"] = "adapters.png",
        ["alternative-barrel-hardware"] = "barrel_parts.png",
        ["alternative-ergo-stocks"] = "stocks.png",
        ["alternative-ergo-stock-accessories"] = "stock_adapter.png",
        ["alternative-ergo-chassis"] = "chassis.png",
        ["alternative-ergo-pistol-grips"] = "pistol_grips.png",
        ["alternative-ergo-foregrips"] = "foregrips.png",
        ["alternative-ergo-handguards"] = "handguards.png",
        ["alternative-sights-collimator"] = "collimators.png",
        ["alternative-sights-optics"] = "optics.png",
        ["alternative-sights-hybrid"] = "hybrid_scope.png",
        ["alternative-sights-iron"] = "iron_sights.png",
        ["alternative-sights-night"] = "nvg.png",
        ["alternative-tactical-flashlights"] = "icons_2_00025.png",
        ["alternative-tactical-lasers"] = "icons_2_00019.png",
        ["alternative-tactical-combo"] = "tactical_devices.png",
        ["alternative-tactical-bipods"] = "bipods.png",
        ["alternative-tactical-launchers"] = "underbarrel_devices.png",
        ["alternative-tactical-rangefinders"] = "rangefinder.png",
        ["alternative-mounts-rails"] = "accessory_rails.png",
        ["alternative-mounts-sights"] = "sight_mounts.png",
        ["alternative-mounts-tactical"] = "tactical_mounts.png",
        ["alternative-mounts-nvg"] = "nvg_mounts.png",
        ["alternative-mounts-brackets"] = "brackets_and_rails.png",
        ["alternative-magazine-10"] = "magazine_10.png",
        ["alternative-magazine-11-30"] = "magazine_11-30.png",
        ["alternative-magazine-31-50"] = "magazine_30-49.png",
        ["alternative-magazine-50-plus"] = "magazines_51.png",

        ["5b47574386f77428ca22b338"] = "medkits.png",
        ["5b47574386f77428ca22b337"] = "pills.png",
        ["5b47574386f77428ca22b339"] = "injury_treatment.png",
        ["5b47574386f77428ca22b33a"] = "injectors.png",
        ["5b47574386f77428ca22b336"] = "energy.png",
        ["5b47574386f77428ca22b335"] = "hydration.png",
        ["5c518ec986f7743b68682ce2"] = "mechanical_keys.png",
        ["5c518ed586f774119a772aee"] = "keycards.png",
        ["5b47574386f77428ca22b2ed"] = "energy_elements.png",
        ["5b47574386f77428ca22b2f1"] = "valuables.png",
        ["5b47574386f77428ca22b2ee"] = "building.png",
        ["5b47574386f77428ca22b2f2"] = "flammable.png",
        ["5b47574386f77428ca22b2f0"] = "household.png",
        ["5b47574386f77428ca22b2f3"] = "medical_supplies.png",
        ["5b47574386f77428ca22b2ef"] = "electronics.png",
        ["5b47574386f77428ca22b2f4"] = "others.png",
        ["5b47574386f77428ca22b2f6"] = "tools.png",
        ["5b47574386f77428ca22b341"] = "info.png",
        ["alternative-barter-info"] = "info.png",
    };
    private static readonly Dictionary<string, Sprite> Sprites = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Task<Sprite?>> Requests = new(StringComparer.OrdinalIgnoreCase);

    public static string Resolve(string categoryId, string fallback)
        => CategoryFiles.TryGetValue(categoryId, out var file) ? Prefix + file : fallback;

    public static bool IsCustom(string path) =>
        path.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    public static Task<Sprite?> LoadAsync(string path)
    {
        if (!IsCustom(path)) return Task.FromResult<Sprite?>(null);
        var fileName = Path.GetFileName(path.Substring(Prefix.Length));
        if (string.IsNullOrWhiteSpace(fileName)) return Task.FromResult<Sprite?>(null);
        if (Sprites.TryGetValue(fileName, out var sprite) && sprite != null) return Task.FromResult<Sprite?>(sprite);
        if (Requests.TryGetValue(fileName, out var request)) return request;
        // The shipped icon set is finite (108 files); keep room for every icon
        // during rapid tab changes without dropping the current tab's image.
        if (Requests.Count >= 128) return Task.FromResult<Sprite?>(null);
        var completion = new TaskCompletionSource<Sprite?>();
        Requests[fileName] = completion.Task;
        LoadCoreAsync(fileName, completion);
        return completion.Task;
    }

    private static async void LoadCoreAsync(string fileName, TaskCompletionSource<Sprite?> completion)
    {
        Sprite? result = null;
        try
        {
            var pluginDirectory = Path.GetDirectoryName(typeof(InterfaceIconLoader).Assembly.Location) ?? string.Empty;
            var bytes = await PreviewFileIo.ReadAsync(Path.Combine(pluginDirectory, "Assets", "Icons", fileName));
            if (bytes is null || bytes.Length == 0) return;
            await PreviewWorkScheduler.RunAsync(() =>
            {
                if (Sprites.TryGetValue(fileName, out result) && result != null) return;
                result = Decode(bytes, fileName);
                if (result != null) Sprites[fileName] = result;
            });
        }
        catch (Exception exception)
        {
            Plugin.Log.LogWarning($"Unable to load interface icon {fileName}: {exception.GetBaseException().Message}");
        }
        finally
        {
            Requests.Remove(fileName);
            completion.TrySetResult(result);
        }
    }

    public static bool TryLoad(string path, out Sprite sprite)
    {
        sprite = null!;
        if (!IsCustom(path)) return false;
        var fileName = Path.GetFileName(path.Substring(Prefix.Length));
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        if (Sprites.TryGetValue(fileName, out var cached) && cached != null) { sprite = cached; return true; }

        try
        {
            var pluginDirectory = Path.GetDirectoryName(typeof(InterfaceIconLoader).Assembly.Location) ?? string.Empty;
            var filePath = Path.Combine(pluginDirectory, "Assets", "Icons", fileName);
            if (!File.Exists(filePath)) return false;
            sprite = Decode(File.ReadAllBytes(filePath), fileName)!;
            if (sprite == null) return false;
            Sprites[fileName] = sprite;
            return true;
        }
        catch (Exception exception)
        {
            Plugin.Log.LogWarning($"Unable to load interface icon {fileName}: {exception.GetBaseException().Message}");
            return false;
        }
    }

    private static Sprite? Decode(byte[] bytes, string fileName)
    {
        var texture = new Texture2D(2, 2, TextureFormat.ARGB32, false)
        {
            name = "AFM_" + Path.GetFileNameWithoutExtension(fileName),
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        try
        {
            if (!ImageConversion.LoadImage(texture, bytes, false))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            return sprite;
        }
        catch
        {
            UnityEngine.Object.Destroy(texture);
            throw;
        }
    }
}
