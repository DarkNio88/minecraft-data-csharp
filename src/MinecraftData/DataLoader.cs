using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace MinecraftData
{
    public sealed class DataLoader
    {
        public string BasePath { get; }

        public DataLoader(string basePath)
        {
            if (string.IsNullOrWhiteSpace(basePath)) throw new ArgumentException("basePath must be provided", nameof(basePath));
            BasePath = basePath;
        }

        public JsonNode? LoadJson(string relativePath)
        {
            var full = Path.Combine(BasePath, relativePath);
            if (!File.Exists(full)) throw new FileNotFoundException(full);
            var txt = File.ReadAllText(full);
            return JsonNode.Parse(txt);
        }

        public async Task<JsonNode?> LoadJsonAsync(string relativePath)
        {
            var full = Path.Combine(BasePath, relativePath);
            if (!File.Exists(full)) throw new FileNotFoundException(full);
            using var fs = File.OpenRead(full);
            return await JsonNode.ParseAsync(fs);
        }
    }
}
