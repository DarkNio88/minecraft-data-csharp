using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace MinecraftData
{
    public sealed class Indexer
    {
        private readonly DataLoader _loader;

        public Indexer(DataLoader loader)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        }

        // Build a simple dictionary index from an array of objects using a property as key
        public IReadOnlyDictionary<string, JsonNode?> BuildIndex(string relativePath, string keyName)
        {
            var node = _loader.LoadJson(relativePath);
            var dict = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
            if (node is JsonArray arr)
            {
                foreach (var el in arr)
                {
                    if (el is JsonObject obj && obj.TryGetPropertyValue(keyName, out var k))
                    {
                        var key = k?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(key) && !dict.ContainsKey(key))
                            dict[key] = el;
                    }
                }
            }
            return dict;
        }

        public IReadOnlyDictionary<string, List<JsonNode?>> BuildIndexNonUnique(string relativePath, string keyName)
        {
            var node = _loader.LoadJson(relativePath);
            var dict = new Dictionary<string, List<JsonNode?>>(StringComparer.OrdinalIgnoreCase);
            if (node is JsonArray arr)
            {
                foreach (var el in arr)
                {
                    if (el is JsonObject obj && obj.TryGetPropertyValue(keyName, out var k))
                    {
                        var key = k?.ToString() ?? string.Empty;
                        if (!dict.TryGetValue(key, out var list))
                        {
                            list = new List<JsonNode?>();
                            dict[key] = list;
                        }
                        list.Add(el);
                    }
                }
            }
            return dict;
        }

        public IReadOnlyDictionary<int, JsonNode?> BuildIndexWithRanges(string relativePath, string minKey, string maxKey)
        {
            var node = _loader.LoadJson(relativePath);
            var dict = new Dictionary<int, JsonNode?>();
            if (node is JsonArray arr)
            {
                foreach (var el in arr)
                {
                    if (el is JsonObject obj && obj.TryGetPropertyValue(minKey, out var minVal) && obj.TryGetPropertyValue(maxKey, out var maxVal))
                    {
                        if (int.TryParse(minVal?.ToString(), out var min) && int.TryParse(maxVal?.ToString(), out var max))
                        {
                            for (int i = min; i <= max; i++) dict[i] = el;
                        }
                    }
                }
            }
            return dict;
        }

        public IReadOnlyDictionary<string, JsonNode?> BuildIndexFromObject(string relativePath, string fieldToIndex)
        {
            var node = _loader.LoadJson(relativePath);
            var dict = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
            if (node is JsonObject obj)
            {
                foreach (var prop in obj)
                {
                    if (prop.Value is JsonObject v && v.TryGetPropertyValue(fieldToIndex, out var key))
                    {
                        var keyStr = key?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(keyStr)) dict[keyStr] = prop.Value;
                    }
                }
            }
            return dict;
        }
    }
}
