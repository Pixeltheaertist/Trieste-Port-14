using Content.Server._TP.Maps;
using Content.Server._TP.StationEvents.Components;
using Content.Server.Atmos.Components;
using Content.Server.StationEvents.Events;
using Content.Shared._TP.Maps.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Database;
using Content.Shared.GameTicking.Components;
using Content.Shared.Inventory;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Maps;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Weather;
using Content.Shared.Whitelist;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._TP.StationEvents.Events;

/// <summary>
///     This code controls hail-events over Trieste's top-side. See <see cref="HailStormRuleComponent"/>.
///     Mobs are checked on a timer. Floors, lights, etc. are 'random', and is controlled by how hard it's hailing.
/// </summary>
public sealed partial class HailStormRule : StationEventSystem<HailStormRuleComponent>
{
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private IPrototypeManager _protoMan = default!;
    [Dependency] private ITileDefinitionManager _tileDefs = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedPoweredLightSystem _poweredLight = default!;
    [Dependency] private SharedWeatherSystem _weather = default!;
    [Dependency] private TileSystem _tile = default!;
    [Dependency] private TriesteSystem _trieste = default!;

    [Dependency] private EntityQuery<DamageableComponent> _damageableQuery;
    [Dependency] private EntityQuery<ImplicitRoofComponent> _implicitRoofQuery;
    [Dependency] private EntityQuery<MapGridComponent> _gridQuery;
    [Dependency] private EntityQuery<PoweredLightComponent> _lightQuery;
    [Dependency] private EntityQuery<PressureProtectionComponent> _pressureQuery;

    private readonly HashSet<Entity<MobStateComponent>> _tileMobs = new();

    protected override void Started(Entity<HailStormRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        var comp = ent.Comp1;
        AdminLogManager.Add(LogType.EventStarted, LogImpact.High, $"{ToPrettyString(ent.Owner)} Hail storm started.");

        comp.StartTime = Timing.CurTime;
        comp.NextMobDamage = Timing.CurTime + comp.MobDamageInterval;
        comp.NextStrike = Timing.CurTime + comp.StrikeInterval;
        comp.TileBreaks = 0;
        comp.HailMaps.Clear();

        if (!IsWeather(comp.HailWeather))
            return;

        foreach (var mapId in GetWeatherMaps())
        {
            if (_weather.TrySetWeather(mapId, comp.HailWeather, out _, TimeSpan.FromMinutes(99999)))
                comp.HailMaps.Add(mapId);
        }
    }

    protected override void Ended(Entity<HailStormRuleComponent> rule, ref GameRuleEndedEvent args)
    {
        base.Ended(rule, ref args);

        AdminLogManager.Add(LogType.EventStopped, LogImpact.High, $"{ToPrettyString(rule.Owner)} Hail storm ended.");

        rule.Comp.StartTime = null;

        foreach (var mapId in rule.Comp.HailMaps)
        {
            var normalWeather = rule.Comp.NormalWeather ?? _trieste.GetDefaultWeather(mapId);
            if (IsWeather(normalWeather))
                _weather.TrySetWeather(mapId, normalWeather, out _, TimeSpan.FromMinutes(99999));
        }

        rule.Comp.HailMaps.Clear();
    }

    protected override void ActiveTick(EntityUid uid, HailStormRuleComponent comp, GameRuleComponent gameRule, float frameTime)
    {
        if (comp.StartTime is not { } start || comp.HailMaps.Count == 0)
            return;

        var now = Timing.CurTime;
        var strength = comp.RampUpTime <= 0f
            ? 1f
            : Math.Clamp((float) (now - start).TotalSeconds / comp.RampUpTime, 0f, 1f);

        if (now >= comp.NextMobDamage)
        {
            comp.NextMobDamage = now + comp.MobDamageInterval;
            PeltMobs(comp, strength);
        }

        if (now >= comp.NextStrike)
        {
            comp.NextStrike = now + comp.StrikeInterval;
            StrikeGrids(comp, strength);
        }
    }

    #region Mobs

    private void PeltMobs(HailStormRuleComponent comp, float strength)
    {
        var query = EntityQueryEnumerator<MobStateComponent, TransformComponent>();
        while (query.MoveNext(out var mob, out var mobState, out var xform))
        {
            if (!comp.HailMaps.Contains(xform.MapID) || _mobState.IsDead(mob, mobState) || !IsExposed(mob, xform))
                continue;

            var variance = 1f + RobustRandom.NextFloat(-comp.MobDamageVariance, comp.MobDamageVariance);
            HitMob(comp, mob, comp.MobDamage * (variance * strength), bigStone: false);

            if (RobustRandom.Prob(comp.BigStoneChance * strength))
                HitMob(comp, mob, comp.BigStoneDamage, bigStone: true);
        }
    }

    /// <summary>
    ///     Whether the hail can reach a specific entity.
    ///     This ignores containers, grids, and 'roofed' entities.
    /// </summary>
    private bool IsExposed(EntityUid uid, TransformComponent xform)
    {
        if (_container.IsEntityOrParentInContainer(uid, xform: xform))
            return false;

        if (xform.GridUid is not { } gridUid)
            return true;

        if (_implicitRoofQuery.HasComp(gridUid) || !_gridQuery.TryComp(gridUid, out var grid))
            return false;

        var tileRef = _map.GetTileRef((gridUid, grid), xform.Coordinates);
        return _weather.CanWeatherAffect((gridUid, grid, null), tileRef);
    }

    private void HitMob(HailStormRuleComponent comp, EntityUid mob, DamageSpecifier damage, bool bigStone)
    {
        var multiplier = GetHeadMultiplier(comp, mob);

        if (multiplier <= 0f)
        {
            if (bigStone)
                _popup.PopupEntity(Loc.GetString("hail-storm-blocked"), mob, mob);
            return;
        }

        if (!_damageable.TryChangeDamage(mob, damage * multiplier, origin: null))
            return;

        Audio.PlayPvs(comp.MobHitSound, mob);

        if (bigStone)
        {
            _popup.PopupEntity(Loc.GetString("hail-storm-big-stone"), mob, mob, PopupType.MediumCaution);
        }
        else if (RobustRandom.Prob(comp.PeltPopupChance))
        {
            _popup.PopupEntity(Loc.GetString("hail-storm-pelted"), mob, mob, PopupType.SmallCaution);
        }
    }

    private float GetHeadMultiplier(HailStormRuleComponent comp, EntityUid mob)
    {
        if (!_inventory.TryGetSlotEntity(mob, "head", out var head))
            return 1f;

        // Sealed helmets (hardsuits, EVA) block it outright; any other headwear takes the edge off.
        return _pressureQuery.HasComp(head) ? comp.SealedHeadMultiplier : comp.HeadwearMultiplier;
    }
    #endregion

    #region Strikes
    private void StrikeGrids(HailStormRuleComponent comp, float strength)
    {
        var strikes = (int) MathF.Round(comp.StrikesPerInterval * strength);
        if (strikes <= 0)
            return;

        var query = EntityQueryEnumerator<TriesteComponent, MapGridComponent, TransformComponent>();
        while (query.MoveNext(out var gridUid, out _, out var grid, out var xform))
        {
            if (!comp.HailMaps.Contains(xform.MapID))
                continue;

            var bounds = grid.LocalAABB;
            if (bounds.IsEmpty())
                continue;

            for (var i = 0; i < strikes; i++)
            {
                var index = new Vector2i(
                    RobustRandom.Next((int) MathF.Floor(bounds.Left), (int) MathF.Ceiling(bounds.Right)),
                    RobustRandom.Next((int) MathF.Floor(bounds.Bottom), (int) MathF.Ceiling(bounds.Top)));

                Strike(comp, (gridUid, grid), index);
            }
        }
    }

    private void Strike(HailStormRuleComponent comp, Entity<MapGridComponent> grid, Vector2i index)
    {
        if (!_map.TryGetTileRef(grid, grid.Comp, index, out var tileRef)
            || tileRef.Tile.IsEmpty
            || !_weather.CanWeatherAffect((grid.Owner, grid.Comp, null), tileRef))
            return;

        var hitSomething = false;
        var shielded = false;

        var anchored = _map.GetAnchoredEntities(grid, grid.Comp, index);
        while (anchored.MoveNext(out var ent))
        {
            var uid = ent.Value;

            if (_lightQuery.TryComp(uid, out var light))
            {
                if (RobustRandom.Prob(comp.LightBreakChance) && _poweredLight.TryDestroyBulb(uid, light))
                    hitSomething = true;
                continue;
            }

            if (comp.StructureWhitelist != null
                && _damageableQuery.HasComp(uid)
                && _whitelist.IsWhitelistPass(comp.StructureWhitelist, uid))
            {
                shielded = true;
                if (_damageable.TryChangeDamage(uid, comp.StructureDamage))
                    hitSomething = true;
            }
        }

        _tileMobs.Clear();
        _lookup.GetLocalEntitiesIntersecting(grid.Owner, index, _tileMobs);
        foreach (var mob in _tileMobs)
        {
            if (_mobState.IsDead(mob, mob.Comp) || _container.IsEntityOrParentInContainer(mob))
                continue;

            HitMob(comp, mob, comp.BigStoneDamage, bigStone: true);
        }

        var coords = _map.GridTileToLocal(grid, grid.Comp, index);

        if (!shielded && comp.TileBreaks < comp.MaxTileBreaks && RobustRandom.Prob(comp.TileBreakChance))
        {
            var tileDef = (ContentTileDefinition) _tileDefs[tileRef.Tile.TypeId];
            if (comp.BreakableTiles.Contains(tileDef.ID) && _tile.DeconstructTile(tileRef))
            {
                comp.TileBreaks++;
                Audio.PlayPvs(comp.TileBreakSound, coords);
                return;
            }
        }

        if (hitSomething)
            Audio.PlayPvs(comp.StrikeSound, coords);
    }
    #endregion

    private bool IsWeather(EntProtoId weather)
    {
        if (_protoMan.TryIndex(weather, out var proto) && proto.HasComp<WeatherStatusEffectComponent>(_factory))
            return true;

        Log.Error($"Weather prototype {weather} not found!");
        return false;
    }

    /// <summary>
    ///     The maps that currently have weather.
    ///     One entry per map.
    /// </summary>
    private HashSet<MapId> GetWeatherMaps()
    {
        var maps = new HashSet<MapId>();
        var query = EntityQueryEnumerator<WeatherStatusEffectComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            maps.Add(xform.MapID);
        }

        return maps;
    }
}
