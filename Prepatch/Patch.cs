using System.Collections.Generic;
using BepInEx;
using Mono.Cecil;
using MoreBotsAPI;

namespace Konig.Prepatch;

public static class KonigTypePatch
{
    public static IEnumerable<string> TargetDLLs { get; } = new[] { "Assembly-CSharp.dll" };

    public static void Patch(ref AssemblyDefinition assembly)
    {
        const int raiderBrain = 9; // pmcBot
        var konig = new CustomWildSpawnType(961065, "bossKonig", "König", raiderBrain,
            isBoss: true, isFollower: false, isHostileToEverybody: false);
        konig.SetCountAsBossForStatistics(true);
        konig.SetShouldUseFenceNoBossAttack(false, false);
        konig.SetExcludedDifficulties(new List<int> { 0, 2, 3 });
        konig.SetSAINSettings(new SAINSettings(konig.WildSpawnTypeValue)
        {
            Name = "König",
            Description = "König boss.",
            Section = "König",
            BaseBrain = "PMC",
            BrainsToApply = new List<string> { "PMC" },
        });
        CustomWildSpawnTypeManager.RegisterWildSpawnType(konig, assembly);
    }
}

[BepInDependency("com.morebotsapiprepatch.tacticaltoaster", BepInDependency.DependencyFlags.HardDependency)]
[BepInPlugin("com.louies.konig", "Konig Boss", "1.0.0")]
public sealed class Plugin : BaseUnityPlugin { }
