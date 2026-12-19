using Content.Server._TP.StationEvents.Events;
using Content.Shared.Damage;
using Content.Shared.Maps;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._TP.StationEvents.Components;

/// <summary>
///     A hail storm over the top-side of Trieste.
///     Damages mobs, catwalks, lights, and lattice tiles.
/// </summary>
[RegisterComponent, Access(typeof(HailStormRule))]
public sealed partial class HailStormRuleComponent : Component
{
    /// <summary>
    ///     The weather set during the storm.
    /// </summary>
    [DataField]
    public EntProtoId HailWeather = "WeatherHail";

    /// <summary>
    ///     The weather it reverts to at the end.
    ///      Null returns each map to its normal weather.
    /// </summary>
    [DataField]
    public EntProtoId? NormalWeather;

    /// <summary>
    ///     How many Seconds for weather to reach full mass. (Same as the weather fade-in)
    /// </summary>
    [DataField]
    public float RampUpTime = 15f;

    #region Mobs
    /// <summary>
    ///     How often exposed mobs take <see cref="MobDamage"/>.
    /// </summary>
    [DataField]
    public TimeSpan MobDamageInterval = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     Damage dealt to each exposed mob every <see cref="MobDamageInterval"/>.
    /// </summary>
    [DataField]
    public DamageSpecifier MobDamage = new() { DamageDict = { ["Blunt"] = 2.5 } };

    /// <summary>
    ///     How much damage is multiplied by a random value.
    ///     1 + this.
    /// </summary>
    [DataField]
    public float MobDamageVariance = 0.2f;

    /// <summary>
    ///     The chance per <see cref="MobDamageInterval"/> for an exposed mob to also take a <see cref="BigStoneDamage"/> hit.
    /// </summary>
    [DataField]
    public float BigStoneChance = 0.05f;

    /// <summary>
    ///     A big chunk of hail.
    /// </summary>
    [DataField]
    public DamageSpecifier BigStoneDamage = new() { DamageDict = { ["Blunt"] = 10 } };

    /// <summary>
    ///     The chance to show the 'hit' popup.
    /// </summary>
    [DataField]
    public float PeltPopupChance = 0.25f;

    /// <summary>
    ///     The damage multiplied when any 'normal' hat is worn.
    /// </summary>
    [DataField]
    public float HeadwearMultiplier = 0.25f;

    /// <summary>
    ///     The damage multiplied when any hardsuit helmet is worn.
    /// </summary>
    [DataField]
    public float SealedHeadMultiplier;

    [DataField]
    public SoundSpecifier? MobHitSound = new SoundPathSpecifier("/Audio/Effects/gen_hit.ogg",
        AudioParams.Default.WithVolume(-6f).WithVariation(0.15f));
    #endregion

    #region Strikes
    /// <summary>
    ///     How often a volley of strikes lands on the grid.
    /// </summary>
    [DataField]
    public TimeSpan StrikeInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     How many random tiles are picked per grid.
    /// </summary>
    [DataField]
    public int StrikesPerInterval = 15;

    /// <summary>
    ///     The chance for a strike to brak a light.
    /// </summary>
    [DataField]
    public float LightBreakChance = 1f;

    /// <summary>
    ///     Anchored entities on a struck tile that take <see cref="StructureDamage"/>.
    /// A tile with one of these on it shields its floor from breaking.
    /// </summary>
    [DataField]
    public EntityWhitelist? StructureWhitelist;

    [DataField]
    public DamageSpecifier StructureDamage = new() { DamageDict = { ["Blunt"] = 7.5 } };

    /// <summary>
    ///     The tiles a strike can break, and the chance for it to.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<ContentTileDefinition>> BreakableTiles = new() { "Lattice" };

    [DataField]
    public float TileBreakChance = 0.04f;

    /// <summary>
    ///     How many tiles one storm can break.
    ///     Just so an unulucky storm isn't a shredder.
    /// </summary>
    [DataField]
    public int MaxTileBreaks = 10;

    [DataField]
    public SoundSpecifier? StrikeSound = new SoundPathSpecifier("/Audio/Effects/gen_hit.ogg",
        AudioParams.Default.WithVariation(0.2f));

    [DataField]
    public SoundSpecifier? TileBreakSound = new SoundPathSpecifier("/Audio/Effects/clang.ogg");
    #endregion

    [ViewVariables]
    public TimeSpan? StartTime;

    [ViewVariables]
    public TimeSpan NextMobDamage;

    [ViewVariables]
    public TimeSpan NextStrike;

    [ViewVariables]
    public int TileBreaks;

    /// <summary>
    /// Maps the hail was put on.
    /// </summary>
    [ViewVariables]
    public HashSet<MapId> HailMaps = new();
}
