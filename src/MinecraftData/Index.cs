using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace MinecraftData
{
    public sealed class Index
    {
        private readonly DataLoader _loader;
        private readonly DataRegistry _registry;

        private readonly JsonArray _protocolPc;
        private readonly JsonArray _protocolBedrock;

        private readonly Dictionary<string, JsonObject> versionsByMinecraftVersionPc = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, JsonObject> versionsByMinecraftVersionBedrock = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, JsonObject> versionsByMajorVersionPc = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, JsonObject> versionsByMajorVersionBedrock = new(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, List<JsonObject>> preNettyByVersionPc = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<JsonObject>> postNettyByVersionPc = new(StringComparer.OrdinalIgnoreCase);

        public Index(string minecraftDataRoot)
        {
            _loader = new DataLoader(minecraftDataRoot);
            _registry = new DataRegistry(minecraftDataRoot);

            _protocolPc = _loader.LoadJson(System.IO.Path.Combine("minecraft-data","data","pc","common","protocolVersions.json")) as JsonArray ?? new JsonArray();
            _protocolBedrock = _loader.LoadJson(System.IO.Path.Combine("minecraft-data","data","bedrock","common","protocolVersions.json")) as JsonArray ?? new JsonArray();

            NormalizeProtocolArray(_protocolPc);
            NormalizeProtocolArray(_protocolBedrock);

            BuildMaps(_protocolPc, versionsByMinecraftVersionPc, preNettyByVersionPc, postNettyByVersionPc);
            BuildIndexFromArray(_protocolPc, versionsByMajorVersionPc, "majorVersion", reverse: true);
            BuildMaps(_protocolBedrock, versionsByMinecraftVersionBedrock, new(), new());
            BuildIndexFromArray(_protocolBedrock, versionsByMajorVersionBedrock, "majorVersion", reverse: true);
        }

        private static void BuildIndexFromArray(JsonArray arr, Dictionary<string, JsonObject> outByKey, string keyProp, bool reverse = false)
        {
            if (reverse)
            {
                for (int i = arr.Count - 1; i >= 0; i--)
                {
                    if (arr[i] is JsonObject obj && obj.TryGetPropertyValue(keyProp, out var kp))
                    {
                        var k = kp?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(k)) outByKey[k] = obj;
                    }
                }
            }
            else
            {
                for (int i = 0; i < arr.Count; i++)
                {
                    if (arr[i] is JsonObject obj && obj.TryGetPropertyValue(keyProp, out var kp))
                    {
                        var k = kp?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(k)) outByKey[k] = obj;
                    }
                }
            }
        }

        private static void NormalizeProtocolArray(JsonArray arr)
        {
            for (int i = 0; i < arr.Count; i++)
            {
                var el = arr[i] as JsonObject;
                if (el == null) continue;
                if (!el.TryGetPropertyValue("dataVersion", out var dv))
                {
                    el["dataVersion"] = -i;
                }
            }
        }

        private static void BuildMaps(JsonArray arr, Dictionary<string, JsonObject> outByMinecraft, Dictionary<string, List<JsonObject>> preNetty, Dictionary<string, List<JsonObject>> postNetty)
        {
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i] is JsonObject obj)
                {
                    if (obj.TryGetPropertyValue("minecraftVersion", out var mv))
                    {
                        var key = mv?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(key)) outByMinecraft[key] = obj;
                    }
                    if (obj.TryGetPropertyValue("usesNetty", out var usesNetty) && obj.TryGetPropertyValue("version", out var ver))
                    {
                        var vStr = ver?.ToString() ?? string.Empty;
                        if (string.IsNullOrEmpty(vStr)) continue;
                        if (usesNetty?.GetValue<bool>() == true)
                        {
                            if (!postNetty.TryGetValue(vStr, out var list)) { list = new List<JsonObject>(); postNetty[vStr] = list; }
                            list.Add(obj);
                        }
                        else
                        {
                            if (!preNetty.TryGetValue(vStr, out var list)) { list = new List<JsonObject>(); preNetty[vStr] = list; }
                            list.Add(obj);
                        }
                    }
                }
            }
        }

        public Dictionary<string, object>? Get(string mcVersion, bool preNetty = false)
        {
            mcVersion = mcVersion?.Replace("pe_", "bedrock_") ?? string.Empty;
            var major = ToMajor(mcVersion, preNetty);
            if (major == null) return null;

            var mcData = _registry.GetMcData(major.Type, major.MajorVersionKey);
            if (mcData == null) return null;
            var node = mcData.ToNodeDictionary();
            node["type"] = major.Type;
            // version object
            var versionObj = new Version(major.Type, major.VersionKey, major.MajorVersionKey, GetDataVersion(major.Type, major.VersionKey));
            node["version"] = versionObj;
            node["isNewerOrEqualTo"] = new Func<string, bool>((other) => versionObj.GreaterOrEqual(other, GetVersionsMap(major.Type)));
            node["isOlderThan"] = new Func<string, bool>((other) => versionObj.LessThan(other, GetVersionsMap(major.Type)));
            return node;
        }

        private int GetDataVersion(string type, string versionKey)
        {
            var map = type == "pc" ? versionsByMinecraftVersionPc : versionsByMinecraftVersionBedrock;
            if (map.TryGetValue(versionKey, out var obj) && obj.TryGetPropertyValue("dataVersion", out var dv))
            {
                if (int.TryParse(dv?.ToString(), out var v)) return v;
            }
            return 0;
        }

        private Dictionary<string, JsonObject> GetVersionsMap(string type)
        {
            return type == "pc" ? versionsByMinecraftVersionPc : versionsByMinecraftVersionBedrock;
        }

        private MajorVersion? ToMajor(string mcVersion, bool preNetty)
        {
            var parts = (mcVersion + "").Split('_');
            var type = parts.Length == 2 ? parts[0] : "pc";
            var version = parts.Length == 2 ? parts[1] : mcVersion;

            var data = type == "pc" ? versionsByMinecraftVersionPc : versionsByMinecraftVersionBedrock;
            // if exact data exists in the original data registry
            if (_registry.GetMcData(type, version) != null)
            {
                return new MajorVersion(type, version, version, GetDataVersion(type, version));
            }

            // if the versions map contains the exact version, use its majorVersion
            if (data.TryGetValue(version, out var obj) && obj != null)
            {
                if (obj.TryGetPropertyValue("majorVersion", out var maj))
                {
                    var majStr = maj?.ToString() ?? version;
                    return new MajorVersion(type, version, majStr, GetDataVersion(type, majStr));
                }
            }

            // preNetty/postNetty mappings
            var preNettyMap = type == "pc" ? preNettyByVersionPc : new Dictionary<string, List<JsonObject>>(StringComparer.OrdinalIgnoreCase);
            var postNettyMap = type == "pc" ? postNettyByVersionPc : new Dictionary<string, List<JsonObject>>(StringComparer.OrdinalIgnoreCase);

            if (preNetty && preNettyMap.TryGetValue(version, out var preList) && preList?.Count > 0)
            {
                var first = preList[0];
                if (first != null && first.TryGetPropertyValue("minecraftVersion", out var mv))
                {
                    var mvStr = mv?.ToString() ?? version;
                    return ToMajor(mvStr, preNetty);
                }
            }

            if (!preNetty && postNettyMap.TryGetValue(version, out var postList) && postList?.Count > 0)
            {
                // filter out snapshots (versions with letters)
                var noSnaps = postList.Where(el => el.TryGetPropertyValue("minecraftVersion", out var mm) && !System.Text.RegularExpressions.Regex.IsMatch((mm?.ToString() ?? string.Empty), "[a-zA-Z]")).ToList();
                JsonObject pick = noSnaps.FirstOrDefault() ?? postList[0];
                if (pick != null && pick.TryGetPropertyValue("minecraftVersion", out var mv))
                {
                    var mvStr = mv?.ToString() ?? version;
                    return ToMajor(mvStr, preNetty);
                }
            }

            // check by major version map
            var versionsByMajor = type == "pc" ? versionsByMajorVersionPc : versionsByMajorVersionBedrock;
            if (versionsByMajor.TryGetValue(version, out var majorObj) && majorObj != null)
            {
                if (majorObj.TryGetPropertyValue("minecraftVersion", out var mmv))
                {
                    var mvStr = mmv?.ToString() ?? version;
                    return new MajorVersion(type, version, mvStr, GetDataVersion(type, mvStr));
                }
            }

            return new MajorVersion(type, version, version, GetDataVersion(type, version));
        }

        private sealed class MajorVersion
        {
            public string Type { get; }
            public string VersionKey { get; }
            public string MajorVersionKey { get; }
            public int DataVersion { get; }

            public MajorVersion(string type, string versionKey, string majorVersionKey, int dataVersion)
            {
                Type = type; VersionKey = versionKey; MajorVersionKey = majorVersionKey; DataVersion = dataVersion;
            }
        }

        public sealed class Version
        {
            public string Type { get; }
            public string VersionKey { get; }
            public string MajorVersionKey { get; }
            public int DataVersion { get; }

            public Version(string type, string versionKey, string majorVersionKey, int dataVersion)
            {
                Type = type; VersionKey = versionKey; MajorVersionKey = majorVersionKey; DataVersion = dataVersion;
            }

            public bool GreaterOrEqual(string other, Dictionary<string, JsonObject> versions)
            {
                if (!versions.TryGetValue(other, out var v)) throw new ArgumentOutOfRangeException(nameof(other));
                if (!v.TryGetPropertyValue("dataVersion", out var dv)) return false;
                if (!int.TryParse(dv?.ToString(), out var otherDv)) return false;
                return DataVersion >= otherDv;
            }

            public bool LessThan(string other, Dictionary<string, JsonObject> versions)
            {
                if (!versions.TryGetValue(other, out var v)) throw new ArgumentOutOfRangeException(nameof(other));
                if (!v.TryGetPropertyValue("dataVersion", out var dv)) return false;
                if (!int.TryParse(dv?.ToString(), out var otherDv)) return false;
                return DataVersion < otherDv;
            }
        }
    }
}
