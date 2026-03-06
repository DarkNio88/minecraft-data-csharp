using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace MinecraftData
{
    public sealed class McDataDescriptor
    {
        private readonly DataLoader _loader;
        private readonly string _type;
        private readonly string _versionKey;
        private readonly JsonObject _paths;
        private readonly Dictionary<string, JsonNode?> _cache = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, object> _indexes = new(StringComparer.OrdinalIgnoreCase);

        public McDataDescriptor(DataLoader loader, string type, string versionKey, JsonObject paths)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _type = type;
            _versionKey = versionKey;
            _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        }

        public string Type => _type;
        public string VersionKey => _versionKey;

        public JsonNode? Get(string resourceName)
        {
            if (_cache.TryGetValue(resourceName, out var v)) return v;
            if (!_paths.TryGetPropertyValue(resourceName, out var pathNode)) return null;
            var path = pathNode?.ToString() ?? string.Empty;
            var node = _loader.LoadJson(System.IO.Path.Combine(path, resourceName + ".json"));
            _cache[resourceName] = node;
            return node;
        }

        public IReadOnlyDictionary<string, JsonNode?> BuildIndex(string resourceName, string key)
        {
            var cacheKey = resourceName + "|" + key;
            if (_indexes.TryGetValue(cacheKey, out var idx) && idx is IReadOnlyDictionary<string, JsonNode?> res) return res;
            var array = Get(resourceName);
            if (array is not JsonArray arr) return new Dictionary<string, JsonNode?>();
            var dict = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
            foreach (var el in arr)
            {
                if (el is JsonObject obj && obj.TryGetPropertyValue(key, out var k))
                {
                    var keyStr = k?.ToString() ?? string.Empty;
                    if (!string.IsNullOrEmpty(keyStr) && !dict.ContainsKey(keyStr)) dict[keyStr] = el;
                }
            }
            _indexes[cacheKey] = dict;
            return dict;
        }

        // Convenience: build the common set of indexes like the JS loader
        public Dictionary<string, object> ToNodeDictionary()
        {
            var res = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            // arrays
            void AddArray(string name) { res[name + "Array"] = Get(name); }
            AddArray("blocks");
            AddArray("biomes");
            AddArray("items");
            AddArray("foods");
            AddArray("entities");
            AddArray("windows");
            AddArray("enchantments");
            AddArray("effects");
            AddArray("instruments");
            AddArray("particles");
            AddArray("attributes");
            AddArray("mapIcons");
            AddArray("blockLoot");
            AddArray("entityLoot");
            AddArray("sounds");

            // indexes
            res["blocks"] = BuildIndex("blocks", "id");
            res["blocksByName"] = BuildIndex("blocks", "name");
            res["blocksByStateId"] = BuildIndexWithRanges("blocks", "minStateId", "maxStateId");

            res["biomes"] = BuildIndex("biomes", "id");
            res["biomesByName"] = BuildIndex("biomes", "name");

            res["items"] = BuildIndex("items", "id");
            res["itemsByName"] = BuildIndex("items", "name");

            res["foods"] = BuildIndex("foods", "id");
            res["foodsByName"] = BuildIndex("foods", "name");

            res["entities"] = BuildIndex("entities", "id");
            res["entitiesByName"] = BuildIndex("entities", "name");

            // protocol & other direct resources
            if (_paths.TryGetPropertyValue("protocol", out var _)) res["protocol"] = Get("protocol");
            if (_paths.TryGetPropertyValue("version", out var _2)) res["version"] = Get("version");

            return res;
        }

        private IReadOnlyDictionary<int, JsonNode?> BuildIndexWithRanges(string resourceName, string minKey, string maxKey)
        {
            var array = Get(resourceName);
            var dict = new Dictionary<int, JsonNode?>();
            if (array is JsonArray arr)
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
    }
}
