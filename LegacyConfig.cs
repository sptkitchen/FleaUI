using System;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace SPTKitchen;

// Linked into each plugin, including the standalone studio. Run before the
// first Bind, since BepInEx writes the new GUID's file when binding defaults.
internal static class LegacyConfig
{
    internal static void Import(ConfigFile config, ManualLogSource log, string oldId, bool renameScreen = false)
    {
        var target = config.ConfigFilePath;
        var source = Path.Combine(BepInEx.Paths.ConfigPath, oldId + ".cfg");
        if (File.Exists(target) || !File.Exists(source)) return;
        try
        {
            var lines = File.ReadAllLines(source);
            if (renameScreen)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    int sep = lines[i].IndexOf('=');
                    if (sep > 0 && lines[i][..sep].Trim() == "Alternative Flea Market")
                        lines[i] = "FleaUI " + lines[i][sep..];
                }
            }
            using (var file = new StreamWriter(File.Open(target, FileMode.CreateNew, FileAccess.Write)))
                foreach (var line in lines) file.WriteLine(line);
            config.Reload();
            log.LogInfo($"Imported settings from {oldId}.cfg");
        }
        catch (Exception ex) { log.LogWarning($"Cannot import {oldId}.cfg: {ex.Message}"); }
    }
}
