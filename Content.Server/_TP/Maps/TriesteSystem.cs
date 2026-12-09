using Content.Shared._TP.Maps.Components;
using Content.Shared.Gravity;
using Content.Shared.Weather;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._TP.Maps;

public sealed partial class TriesteSystem : EntitySystem
{
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedWeatherSystem _weather = default!;

    /// <summary>
    /// Weather used for maps that have no <see cref="TriesteComponent"/>.
    /// </summary>
    public static readonly EntProtoId FallbackWeather = "WeatherRain";

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<TriesteComponent> ent, ref MapInitEvent args)
    {
        var mapId = Transform(ent.Owner).MapID;
        _weather.TrySetWeather(mapId, GetDefaultWeather(mapId), out _);
    }

    /// <summary>
    /// The weather a map normally has: the <see cref="TriesteComponent.StormWeather"/> on the map entity,
    /// else the first one found on an entity on that map (e.g. the station grid), else <see cref="FallbackWeather"/>.
    /// </summary>
    public EntProtoId GetDefaultWeather(MapId mapId)
    {
        if (TryComp<TriesteComponent>(_map.GetMapOrInvalid(mapId), out var mapComp))
            return mapComp.StormWeather;

        var query = EntityQueryEnumerator<TriesteComponent, TransformComponent>();
        while (query.MoveNext(out _, out var comp, out var xform))
        {
            if (xform.MapID == mapId)
                return comp.StormWeather;
        }

        return FallbackWeather;
    }
}
