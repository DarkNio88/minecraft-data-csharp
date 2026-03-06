using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text;

class Program
{
    static int Main(string[] args)
    {
        var source = args.Length > 0 ? args[0] : Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "node_modules", "minecraft-data");
        source = Path.GetFullPath(source);
        var dataPathsFile = Path.Combine(source, "minecraft-data", "data", "dataPaths.json");
        if (!File.Exists(dataPathsFile))
        {
            Console.Error.WriteLine($"dataPaths.json not found at {dataPathsFile}");
            return 2;
        }

        var json = JsonDocument.Parse(File.ReadAllText(dataPathsFile)).RootElement;

        var sb = new StringBuilder();
        sb.Append("module.exports =\n{\n");

        var firstK1 = true;
        foreach (var k1 in json.EnumerateObject())
        {
            if (!firstK1) sb.Append(",\n");
            firstK1 = false;
            sb.Append($"  '{k1.Name}': {{\n");
            var obj1 = k1.Value;
            var firstK2 = true;
            foreach (var k2 in obj1.EnumerateObject())
            {
                if (!firstK2) sb.Append(",\n");
                firstK2 = false;
                sb.Append($"    '{k2.Name}': {{\n");
                var obj2 = k2.Value;
                var firstK3 = true;
                foreach (var k3 in obj2.EnumerateObject())
                {
                    if (!firstK3) sb.Append(",\n");
                    firstK3 = false;
                    var loc = Path.Combine("minecraft-data", "data", k3.Value.GetString() ?? string.Empty) + Path.DirectorySeparatorChar;
                    var fullDir = Path.Combine(source, loc.Replace('/', Path.DirectorySeparatorChar));
                    var jsonFile = Path.Combine(fullDir, k3.Name + ".json");
                    if (File.Exists(jsonFile))
                    {
                        var rel = $"./{loc.Replace('\\', '/')}{k3.Name}.json";
                        sb.Append($"      get {k3.Name} () {{ return require(\"{rel}\") }}");
                    }
                    else
                    {
                        // find file with prefix
                        if (Directory.Exists(fullDir))
                        {
                            var file = Directory.GetFiles(fullDir).Select(Path.GetFileName).FirstOrDefault(f => f.StartsWith(k3.Name + "."));
                            if (file != null)
                            {
                                var filePath = (loc + file).Replace('\\','/');
                                sb.Append($"      {k3.Name}: __dirname + '/{filePath}'");
                            }
                            else
                            {
                                throw new FileNotFoundException($"file not found: {fullDir} / {k3.Name}");
                            }
                        }
                        else
                        {
                            throw new DirectoryNotFoundException(fullDir);
                        }
                    }
                }
                sb.Append("\n    }");
                sb.Append("\n");
            }
            sb.Append("  }");
            sb.Append("\n");
        }

        sb.Append("}\n");

        var outFile = Path.Combine(source, "data.js");
        File.WriteAllText(outFile, sb.ToString());
        Console.WriteLine($"Wrote {outFile}");
        return 0;
    }
}
