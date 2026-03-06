using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace MinecraftData
{
    // High-level facade similar to the original JS `minecraft-data` index
    public sealed class MinecraftData
    {
        private readonly DataRegistry _registry;

        public MinecraftData(string minecraftDataRoot)
        {
            if (string.IsNullOrWhiteSpace(minecraftDataRoot)) throw new ArgumentException("minecraftDataRoot required", nameof(minecraftDataRoot));
            _registry = new DataRegistry(minecraftDataRoot);
        }

        // Returns a dictionary of loaded arrays and indexes for a given `type` and `version` (e.g. "pc", "1.19.3")
        public Dictionary<string, object>? GetNode(string type, string version)
        {
            var mc = _registry.GetMcData(type, version);
            if (mc == null) return null;
            var node = mc.ToNodeDictionary();
            node["type"] = type;
            node["versionKey"] = version;
            return node;
        }
    }
}
