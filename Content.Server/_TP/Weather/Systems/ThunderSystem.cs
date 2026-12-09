using System.Numerics;
using Content.Shared._TP.Weather;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Server._TP.Weather.Systems;

/// <summary>
///     This code controls the 'thunder' systems on Trieste.
///     Admins can modify the CCVars by turning on "CustomThunder".
///
///     The sound works by spawning an invisible marker at the origin point of the lightning,
///         which exists for an extra .8 seconds after the lightning fades,
///         allowing it to fully play the lightning sound effect without being cut off through deletion.
/// </summary>
public sealed partial class ThunderSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _entLookup = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IConfigurationManager _cfgManager = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<LightningMarkerComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextStrike = ent.Comp.ThunderFrequency + _random.NextFloat(-4f, 4f);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var customThunder = _cfgManager.GetCVar(CCVars.CustomThunder);
        var thunderRange = customThunder ? _cfgManager.GetCVar(CCVars.ThunderRange) : 0f;
        var thunderInterval = customThunder ? _cfgManager.GetCVar(CCVars.ThunderFrequency) : 0f;

        var query = EntityQueryEnumerator<LightningMarkerComponent>();
        while (query.MoveNext(out var markerUid, out var markerComp))
        {
            markerComp.NextStrike -= frameTime;
            if (markerComp.NextStrike > 0f)
                continue;

            var coords = Transform(markerUid).Coordinates;
            var lightning = markerComp.LightningPrototype;

            if (!customThunder)
            {
                thunderRange = markerComp.ThunderRange;
                thunderInterval = markerComp.ThunderFrequency;
            }

            Vector2 offset;
            EntityCoordinates newCoords;

            // Keep calculating coordinates until valid ones are found.
            do
            {
                offset = _random.NextVector2(thunderRange);
                newCoords = coords.Offset(offset);
            } while (_entLookup.GetEntitiesInRange<UnderRoofComponent>(newCoords, 2.12F).Count != 0);

            // The default lightning is a thunder flash (no strike).
            if (markerComp.Cleared)
                continue;

            // Roll a 30% chance for lightning to strike.
            if (markerComp.StormMode)
            {
                lightning = markerComp.StormStrikePrototype;
                var strikeChance = _random.Prob(0.3f);
                if (strikeChance)
                    lightning = markerComp.StormLightningPrototype;
            }

            SpawnAtPosition(lightning, newCoords);

            markerComp.NextStrike = thunderInterval + _random.NextFloat(-4f, 4f);
        }
    }
}
