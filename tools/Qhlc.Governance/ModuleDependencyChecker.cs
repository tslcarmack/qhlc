using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Qhlc.Governance;

/// <summary>Check source references between feature namespaces, including aliases and qualified names.</summary>
internal static class ModuleDependencyChecker
{
    public static IEnumerable<string> Validate(string repoRoot, IReadOnlyList<ModuleEntry> modules)
    {
        var owners = modules.ToDictionary(m => $"Qhlc.{m.Name}", StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in modules.Select(m => m.Assembly).Distinct())
        {
            var folder = Path.Combine(repoRoot, "src", assembly);
            if (!Directory.Exists(folder)) continue;
            foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(folder, file);
                if (relative.Split(Path.DirectorySeparatorChar)[0] is "bin" or "obj") continue;
                var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetCompilationUnitRoot();
                var scopes = root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().ToArray();
                if (scopes.Length != 1)
                {
                    yield return $"{relative}: 每个模块源文件应声明一个命名空间。";
                    continue;
                }
                var name = scopes[0].Name.ToString();
                if (!owners.TryGetValue(ModuleName(name), out var owner) || owner.Assembly != assembly)
                {
                    yield return $"{relative}: 命名空间 {name} 未登记在 {assembly}。";
                    continue;
                }

                foreach (var use in References(root).Distinct())
                {
                    if (!owners.TryGetValue(ModuleName(use), out var target) || target == owner) continue;
                    if (!owner.DependsOn.Contains(target.Id))
                        yield return $"{relative}: {owner.Id} 不允许依赖 {target.Id}。";
                    else if (!target.PublicNamespaces.Any(ns => use == ns || use.StartsWith(ns + ".", StringComparison.Ordinal)))
                        yield return $"{relative}: {owner.Id} 不能访问 {target.Id} 的内部命名空间 {use}。";
                }
            }
        }
    }

    private static string ModuleName(string name) => string.Join('.', name.Split('.').Take(2));

    private static IEnumerable<string> References(CompilationUnitSyntax root)
    {
        foreach (var node in root.DescendantNodes())
        {
            if (node is not (QualifiedNameSyntax or MemberAccessExpressionSyntax) ||
                node.Parent is QualifiedNameSyntax or MemberAccessExpressionSyntax or BaseNamespaceDeclarationSyntax)
                continue;
            var name = node.ToString().Replace("global::", "");
            if (name.StartsWith("Qhlc.", StringComparison.Ordinal)) yield return name;
        }
    }
}
