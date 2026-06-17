using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DuctSectionConverter.Services
{
    public static class StorageService
    {
        private static readonly string AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DuctSectionConverter");

        private static readonly string SettingsFile = Path.Combine(AppDataFolder, "sizes.json");

        public static int[] LoadSizes()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    var lines = File.ReadAllLines(SettingsFile);
                    var sizes = new List<int>();
                    foreach (var line in lines)
                    {
                        if (int.TryParse(line.Trim(), out var n) && n > 0)
                            sizes.Add(n);
                    }
                    if (sizes.Count > 0)
                        return sizes.OrderBy(x => x).Distinct().ToArray();
                }
            }
            catch { }

            return (int[])DuctConversionService.DefaultSizes.Clone();
        }

        public static void SaveSizes(int[] sizes)
        {
            try
            {
                Directory.CreateDirectory(AppDataFolder);
                var lines = sizes.Select(s => s.ToString()).ToArray();
                File.WriteAllLines(SettingsFile, lines);
            }
            catch { }
        }
    }
}
