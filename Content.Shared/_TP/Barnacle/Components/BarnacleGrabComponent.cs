using Content.Shared._TP.Barnacle.Systems;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Utility;

namespace Content.Shared._TP.Barnacle.Components;

/// <summary>
/// Lets an entity latch onto a target and slowly reel them in.
/// The grab itself is started by a <see cref="Events.BarnacleGrabActionEvent"/>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(BarnacleGrabSystem))]
public sealed partial class BarnacleGrabComponent : Component
{
    /// <summary>
    ///     Furthest a target can be when the grab starts.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Range = 6f;

    /// <summary>
    ///     How fast the tongue is reeled in, in metres per second.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float ReelRate = 0.75f;

    /// <summary>
    ///     The tongue stops reeling at this length.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float MinLength = 1.2f;

    /// <summary>
    ///     The tongue is never allowed to get shorter than the real distance by more than this,
    ///         so a target stuck behind something isn't yanked through it.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float MaxSlack = 0.3f;

    /// <summary>
    ///     The Damage the grabber has to take while holding someone before it lets go.
    /// </summary>
    [DataField]
    public float BreakDamage = 20f;

    /// <summary>
    ///     How long the target is knocked down for when grabbed.
    /// </summary>
    [DataField]
    public TimeSpan KnockdownTime = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     How often the server checks if the grab should break.
    /// </summary>
    [DataField]
    public TimeSpan CheckInterval = TimeSpan.FromSeconds(0.5);

    [DataField, AutoNetworkedField]
    public SpriteSpecifier TongueSprite =
        new SpriteSpecifier.Rsi(new ResPath("Objects/Weapons/Guns/Launchers/grappling_gun.rsi"), "rope");

    [DataField]
    public SoundSpecifier? GrabSound = new SoundPathSpecifier("/Audio/_TP/Animals/barnacle_spit.ogg");

    [DataField]
    public SoundSpecifier? ReleaseSound = new SoundPathSpecifier("/Audio/Items/snap.ogg");

    /// <summary>
    ///     Whoever is currently grabbed, if anyone.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? Target;

    /// <summary>
    ///     The damage taken since the current grab started.
    /// </summary>
    [ViewVariables]
    public float DamageTaken;

    [ViewVariables]
    public TimeSpan NextCheck;
}
