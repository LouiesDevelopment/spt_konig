using System.Reflection;
using System.Text.Json;
using MoreBotsServer;
using MoreBotsServer.Interop;
using MoreBotsServer.Models;
using MoreBotsServer.Services;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using Range = SemanticVersioning.Range;

namespace Konig.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.louies.konig";
    public string Name { get; init; } = "Konig Boss";
    public string Author { get; init; } = "Louies Development";
    public List<string>? Contributors { get; init; } = [];
    public SemanticVersioning.Version Version { get; init; } = new(1, 0, 0);
    public Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; } = new()
    {
        { "com.morebotsapi.tacticaltoaster", new Range("~2.1.1") },
        { "me.sol.sain", new Range("~4.5.0") },
        { "com.wtt.contentbackport", new Range("~2.0.4") },
        { "com.crackbone.artem-wtt", new Range(">=0.0.1") }
    };
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; } = false;
}

[Injectable(TypePriority = OnLoadOrder.Preload + 2)]
public sealed class KonigSain(SainInteropRegistration sain) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        sain.RegisterBotType(new MoreBotsSainBotTypeRegistration
        {
            WildSpawnType = 961065,
            BotDbKey = "bossKonig",
            Name = "König",
            Section = "König",
            DifficultyModifier = 1.0f,
            BrainsToApply = ["PMC"],
            LayersToRemove = ["Request", "PmcBear", "PmcUsec", "StationaryWS"]
        });
        return Task.CompletedTask;
    }
}

[Injectable(InjectionType = InjectionType.Singleton, TypePriority = MoreBotsServer.MoreBotsLoadOrder.LoadBots)]
public sealed class KonigLoad(MoreBotsAPI moreBots, MoreBotsCustomBotTypeService types, LocaleTable localeTable) : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        await moreBots.LoadBots(Assembly.GetExecutingAssembly());

        foreach (var lazyLocale in localeTable.Global.Values)
        {
            lazyLocale.AddTransformer(data =>
            {
                if (data != null) data["ScavRole/König"] = "König";
                return data;
            });
        }
        types.AddCustomWildSpawnTypeNames(new Dictionary<int, string> { { 961065, "bossKonig" } });
    }
}

[Injectable(InjectionType = InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad + 100)]
public sealed class KonigSetup(
    BotTable bots,
    TemplateTable templates,
    LocationTable locations,
    ISptLogger<KonigSetup> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!bots.Types.TryGetValue("bosskonig", out var bot) || bot is null)
        {
            logger.Error("[KONIG] bossKonig.json did not load, no spawns added.");
            return Task.CompletedTask;
        }

        foreach (var part in bot.BotInventory.Mods.Values.SelectMany(m => m.Values).SelectMany(v => v).Distinct())
        {
            if (!templates.Items.ContainsKey(part))
            {
                logger.Error($"[KONIG] Weapon part {part} is not loaded. Is its mod installed?");
            }
        }
        AddSpawns();
        return Task.CompletedTask;
    }

    private void AddSpawns()
    {
        var folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        var chances = JsonSerializer.Deserialize<Dictionary<string, double>>(
            File.ReadAllText(Path.Combine(folder, "db", "spawns.json")))!;

        foreach (var (map, chance) in chances)
        {
            var location = locations.GetLocation(map)?.Base;
            var zones = string.Join(",", (location?.OpenZones ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(z => !z.Contains("snipe", StringComparison.OrdinalIgnoreCase)));

            if (zones.Length == 0 && map.StartsWith("sandbox")) zones = "ZoneSandbox";

            if (location?.BossLocationSpawn is null || zones.Length == 0)
            {
                logger.Warning($"[KONIG] No spawn zones for '{map}', skipped.");
                continue;
            }

            location.BossLocationSpawn.Add(new BossLocationSpawn
            {
                SptId = "louies-konig",
                BossName = "bossKonig",
                BossChance = chance,
                BossDifficulty = "normal",
                BossEscortAmount = "0",
                BossEscortDifficulty = "normal",
                BossEscortType = "followerBully",
                BossZone = zones,
                IsBossPlayer = false,
                IsRandomTimeSpawn = false,
                Time = -1,
                Delay = 0,
                TriggerId = "",
                TriggerName = "",
                Supports = null!,
                ForceSpawn = false,
                IgnoreMaxBots = true,
                SpawnMode = ["regular", "pve"]
            });
            logger.Info($"[KONIG] {map}: {chance}% spawn chance.");
        }
    }
}
