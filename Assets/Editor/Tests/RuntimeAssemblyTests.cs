using System.Linq;
using NUnit.Framework;

public class RuntimeAssemblyTests
{
    [Test]
    public void FrameworkCompilesWithoutClientTypes()
    {
        string[] frameworkTypes =
        {
            "AudioManager", "IMusicSettings", "IPoolable", "ObjectPoolManager", "PoolConfig",
            "PooledObject", "ISaveStore", "LocalSaveStore", "BasePanel", "UIManager"
        };
        foreach (string name in frameworkTypes)
            Assert.That(RuntimeTestTypes.Require(name).Assembly.GetName().Name, Is.EqualTo("GoGoGhost.Framework"), name);

        var references = RuntimeTestTypes.Require("UIManager").Assembly.GetReferencedAssemblies().Select(a => a.Name);
        Assert.That(references, Does.Not.Contain("Assembly-CSharp"));
        Assert.That(references, Does.Not.Contain("GoGoGhost.Client"));
    }

    [Test]
    public void ClientContainsBootstrapGameplayAndPlaytestHooks()
    {
        string[] clientTypes =
        {
            "Bootstrap", "GameRoot", "SceneNames", "SceneFlow", "RunManager", "RunCheckpointService",
            "DataManager", "ItemIndex", "WeaponCardIndex", "IWeaponCatalog", "IWeaponCardLookup",
            "SaveManager", "SettingsManager",
            "PlayerController", "UIConst", "PanelRegistry", "GoGoGhostInput", "CombatTelemetry"
        };
        foreach (string name in clientTypes)
            Assert.That(RuntimeTestTypes.Require(name).Assembly.GetName().Name, Is.EqualTo("GoGoGhost.Client"), name);

        var references = RuntimeTestTypes.Require("GameRoot").Assembly.GetReferencedAssemblies().Select(a => a.Name);
        Assert.That(references, Does.Contain("GoGoGhost.Shared"));
        Assert.That(references, Does.Contain("GoGoGhost.Framework"));
        Assert.That(references, Does.Not.Contain("Assembly-CSharp"));
    }

    [Test]
    public void SharedEnumsHaveNoEngineOrClientDependencies()
    {
        string[] enums = { "EnemyStatusType", "FireMode", "ItemType", "PowerDamageType", "PowerUpgradeEffectType", "WeaponCardType" };
        foreach (string name in enums)
        {
            var type = RuntimeTestTypes.Require(name);
            Assert.That(type.IsEnum, Is.True, name);
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo("GoGoGhost.Shared"), name);
        }

        var assembly = RuntimeTestTypes.Require("ItemType").Assembly;
        var references = assembly.GetReferencedAssemblies().Select(a => a.Name);
        Assert.That(references.Any(name => name.StartsWith("Unity") || name.StartsWith("GoGoGhost.") || name == "Assembly-CSharp"), Is.False);
    }
}
