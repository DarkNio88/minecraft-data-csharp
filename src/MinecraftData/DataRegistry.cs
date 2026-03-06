using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MinecraftData
{
    public sealed class DataRegistry
    {
        private readonly string _rootPath;
        private readonly JsonNode? _dataPaths;
        private readonly DataLoader _loader;

        public DataRegistry(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("rootPath required", nameof(rootPath));
            _rootPath = rootPath;
            _loader = new DataLoader(rootPath);
            var dp = Path.Combine(rootPath, "data", "dataPaths.json");
            if (!File.Exists(dp)) throw new FileNotFoundException("dataPaths.json not found", dp);
            var txt = File.ReadAllText(dp);
            _dataPaths = JsonNode.Parse(txt);
        }

        public McDataDescriptor? GetMcData(string type, string versionKey)
        {
            if (_dataPaths == null) return null;
            if (!(_dataPaths is JsonObject root)) return null;
            if (!root.TryGetPropertyValue(type, out var typeNode)) return null;
            if (typeNode is JsonObject obj && obj.TryGetPropertyValue(versionKey, out var verNode))
            {
                return new McDataDescriptor(_loader, type, versionKey, verNode as JsonObject ?? new JsonObject());
            }
            return null;
        }
    }
}
