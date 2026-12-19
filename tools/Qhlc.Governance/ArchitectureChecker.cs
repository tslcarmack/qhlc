using System.Xml.Linq;

namespace Qhlc.Governance;

public static class ArchitectureChecker
{
    public static IReadOnlyList<string> Validate(string repoRoot)
    {
        var errors = new List<string>();
        var root = ModuleManifest.Load(repoRoot);
        var byId = ModuleManifest.ById(root);
        var assemblies = root.Modules.ToLookup(m => m.Assembly, StringComparer.OrdinalIgnoreCase);
        foreach (var group in assemblies)
        {
            var assembly = group.Key;
            var project = Path.Combine(repoRoot, "src", assembly, $"{assembly}.csproj");
            if (!File.Exists(project))
            {
                errors.Add($"缺少项目文件 {project}");
                continue;
            }

            // Only dependencies crossing an assembly boundary need a ProjectReference.
            var expected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var module in group)
            {
                foreach (var id in module.DependsOn)
                {
                    if (!byId.TryGetValue(id, out var dependency))
                        errors.Add($"模块 {module.Id} 的 depends_on 含未知 ID {id}");
                    else if (!assembly.Equals(dependency.Assembly, StringComparison.OrdinalIgnoreCase))
                        expected.Add(dependency.Assembly);
                }
            }

            var actual = ReadProjectReferences(project);
            foreach (var reference in actual.Except(expected, StringComparer.OrdinalIgnoreCase))
                errors.Add($"{assembly} 引用了未允许的项目 {reference}。");
            foreach (var reference in expected.Except(actual, StringComparer.OrdinalIgnoreCase))
                errors.Add($"{assembly} 缺少到 {reference} 的 ProjectReference。");
        }

        errors.AddRange(ModuleDependencyChecker.Validate(repoRoot, root.Modules));
        errors.AddRange(DetectCycles(root));

        var gameCsproj = Path.Combine(repoRoot, "Qhlc.Game.csproj");
        if (File.Exists(gameCsproj))
        {
            foreach (var reference in ReadProjectReferences(gameCsproj))
            {
                if (!assemblies.Contains(reference))
                {
                    errors.Add($"Qhlc.Game 引用了未在 modules.yaml 登记的程序集 {reference}。");
                }
            }
        }

        return errors;
    }

    private static List<string> ReadProjectReferences(string csprojPath)
    {
        var doc = XDocument.Load(csprojPath);
        return doc.Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => e.Attribute("Include")?.Value ?? string.Empty)
            .Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/')))
            .Where(name => name.StartsWith("Qhlc.", StringComparison.Ordinal))
            .ToList();
    }

    private static IEnumerable<string> DetectCycles(ModuleManifestRoot root)
    {
        var errors = new List<string>();
        var byId = ModuleManifest.ById(root);
        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stack = new List<string>();

        foreach (var module in root.Modules)
        {
            try
            {
                Visit(module.Id);
            }
            catch (InvalidOperationException ex)
            {
                errors.Add($"模块依赖存在环：{ex.Message}");
                break;
            }
        }

        return errors;

        void Visit(string id)
        {
            if (visited.Contains(id))
            {
                return;
            }

            if (!visiting.Add(id))
            {
                var cycleStart = stack.IndexOf(id);
                var cycle = stack.Skip(cycleStart).Append(id);
                throw new InvalidOperationException(string.Join(" -> ", cycle));
            }

            stack.Add(id);
            if (byId.TryGetValue(id, out var entry))
            {
                foreach (var dep in entry.DependsOn)
                {
                    Visit(dep);
                }
            }

            stack.RemoveAt(stack.Count - 1);
            visiting.Remove(id);
            visited.Add(id);
        }
    }
}
