using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace MinecraftData
{
    public sealed class Indexes
    {
        private readonly Dictionary<string, IReadOnlyDictionary<string, JsonNode?>> _indexes = new();

        public void Add(string name, IReadOnlyDictionary<string, JsonNode?> index)
        {
            _indexes[name] = index;
        }

        public IReadOnlyDictionary<string, JsonNode?>? Get(string name)
        {
            return _indexes.TryGetValue(name, out var v) ? v : null;
        }
    }
}
