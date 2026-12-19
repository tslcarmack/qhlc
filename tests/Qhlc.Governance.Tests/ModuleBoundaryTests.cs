using Qhlc.Governance;

namespace Qhlc.Governance.Tests;

public class ModuleBoundaryTests
{
    [Theory]
    [InlineData("using W = Qhlc.World.Public;", "MOD-WORLD")]
    [InlineData("using Qhlc.Player.Internal;", "Qhlc.Player.Internal")]
    [InlineData("using Qhlc.Player.Public;", null)]
    public void Shared_assembly_respects_feature_dependencies(string import, string? violation)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var registry = root.CreateSubdirectory("governance/registry");
            var project = root.CreateSubdirectory("src/Qhlc.Gameplay");
            File.WriteAllText(Path.Combine(registry.FullName, "modules.yaml"), """
                modules:
                  - { id: MOD-COMBAT, name: combat, assembly: Qhlc.Gameplay, depends_on: [MOD-PLAYER] }
                  - { id: MOD-PLAYER, name: player, assembly: Qhlc.Gameplay, public_namespaces: [Qhlc.Player.Public] }
                  - { id: MOD-WORLD, name: world, assembly: Qhlc.Gameplay, public_namespaces: [Qhlc.World.Public] }
                """);
            File.WriteAllText(Path.Combine(project.FullName, "Qhlc.Gameplay.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(project.FullName, "Battle.cs"),
                $"{import} namespace Qhlc.Combat.Public; // using Qhlc.World.Public;");

            var errors = ArchitectureChecker.Validate(root.FullName);
            if (violation == null) Assert.Empty(errors);
            else Assert.Contains(violation, Assert.Single(errors));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
