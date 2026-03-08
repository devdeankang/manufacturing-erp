#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace PaperGreen.Wpf.Services
{
    public static class InventoryWarehouseCatalogLoader
    {
        private const string DefaultFileName = "inventory-warehouse-options.json";

        public static IReadOnlyList<InventoryWarehouseOption> Load(string? filePath = null)
        {
            var path = ResolvePath(filePath);

            try
            {
                if (!File.Exists(path))
                    return GetDefaultOptions();

                var json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                    return GetDefaultOptions();

                var options = JsonSerializer.Deserialize<List<InventoryWarehouseOption>>(json, CreateJsonOptions());
                if (options == null || options.Count == 0)
                    return GetDefaultOptions();

                var normalized = Normalize(options);
                if (normalized.Count == 0)
                    return GetDefaultOptions();

                return normalized;
            }
            catch
            {
                return GetDefaultOptions();
            }
        }

        public static void EnsureSeedFileExists(string? filePath = null)
        {
            var path = ResolvePath(filePath);

            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (File.Exists(path))
                    return;

                var json = JsonSerializer.Serialize(GetDefaultOptions(), CreateJsonOptionsForWrite());
                File.WriteAllText(path, json);
            }
            catch
            {
            }
        }

        private static string ResolvePath(string? filePath)
        {
            if (!string.IsNullOrWhiteSpace(filePath))
                return Path.GetFullPath(filePath);

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(baseDir, DefaultFileName);
        }

        private static List<InventoryWarehouseOption> Normalize(IEnumerable<InventoryWarehouseOption> source)
        {
            return source
                .Where(x => x != null)
                .Select(x => new InventoryWarehouseOption
                {
                    Code = (x.Code ?? string.Empty).Trim(),
                    Name = (x.Name ?? string.Empty).Trim()
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Code))
                .GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static IReadOnlyList<InventoryWarehouseOption> GetDefaultOptions()
        {
            return new List<InventoryWarehouseOption>
            {
                new InventoryWarehouseOption { Code = "00001", Name = "(주)페이퍼그린" },
                new InventoryWarehouseOption { Code = "00002", Name = "늘푸른플레이스" }
            };
        }

        private static JsonSerializerOptions CreateJsonOptions()
        {
            return new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        private static JsonSerializerOptions CreateJsonOptionsForWrite()
        {
            return new JsonSerializerOptions
            {
                WriteIndented = true
            };
        }
    }
}