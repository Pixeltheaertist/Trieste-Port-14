using Content.Shared._TP.Barnacle.Components;
using Content.Shared._TP.Barnacle.Events;
using Content.Shared.Damage.Systems;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Controllers;
using Robust.Shared.Physics.Dynamics.Joints;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Shared._TP.Barnacle.Systems;

/// <summary>
///     Handles barnacles latching onto targets with a tongue.
///     Grabbed targets are forced to crawl until they're released.
/// </summary>
public sealed partial class BarnacleGrabSystem : VirtualController
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedJointSystem _joints = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    /// <summary>
    ///     The ID of the joint between a barnacle and whatever it has grabbed.
    /// </summary>
    public const string GrabJoint = "barnacle-grab";

    public override void Initialize()
    {
        base.Initialize();
        UpdatesBefore.Add(typeof(SharedJointSystem));
    }

    [SubscribeLocalEvent]
    private void OnGrabAction(Entity<BarnacleGrabComponent> ent, ref BarnacleGrabActionEvent args)
    {
        if (args.Handled || ent.Comp.Target != null)
            return;

        var target = args.Target;
        if (target == ent.Owner ||
            HasComp<BarnacleGrabbedComponent>(target) ||
            !_mobState.IsAlive(ent) ||
            _mobState.IsDead(target) ||
            !_interaction.InRangeUnobstructed(ent.Owner, target, ent.Comp.Range))
        {
            return;
        }

        args.Handled = true;

        if (_net.IsServer)
            Grab(ent, target);
    }

    /// <summary>
    ///     Latches the 'tongue' onto the target.
    /// </summary>
    public void Grab(Entity<BarnacleGrabComponent> ent, EntityUid target)
    {
        Release(ent, false);

        var joint = _joints.CreateDistanceJoint(ent.Owner, target, id: GrabJoint);
        joint.MinLength = ent.Comp.MinLength;
        joint.MaxLength = joint.Length;
        joint.Stiffness = 0f;           // Rigid
        joint.CollideConnected = true;  // Prevents getting pulled INSIDE of the barnacle.

        ent.Comp.Target = target;
        ent.Comp.DamageTaken = 0f;
        ent.Comp.NextCheck = _timing.CurTime + ent.Comp.CheckInterval;
        Dirty(ent);

        var grabbed = EnsureComp<BarnacleGrabbedComponent>(target);
        grabbed.Grabber = ent.Owner;
        Dirty(target, grabbed);

        var visuals = EnsureComp<JointVisualsComponent>(ent);
        visuals.Sprite = ent.Comp.TongueSprite;
        visuals.Target = target;
        Dirty(ent, visuals);

        _stun.TryCrawling(target, ent.Comp.KnockdownTime, drop: false, force: true);
        if (TryComp<KnockedDownComponent>(target, out var knocked))
            _stun.SetAutoStand((target, knocked), false);

        _audio.PlayPvs(ent.Comp.GrabSound, ent);
        _popup.PopupEntity(Loc.GetString("barnacle-grab-popup-target", ("barnacle", ent.Owner)), target, target, PopupType.LargeCaution);
        _popup.PopupEntity(Loc.GetString("barnacle-grab-popup-others", ("barnacle", ent.Owner), ("target", target)), target, Filter.PvsExcept(target), true, PopupType.MediumCaution);
    }

    /// <summary>
    ///     This makes the barnacle let go of whatever it's holding.
    /// </summary>
    public void Release(Entity<BarnacleGrabComponent> ent, bool playSound = true)
    {
        if (_net.IsClient || ent.Comp.Target is not { } target)
            return;

        ent.Comp.Target = null;
        Dirty(ent);

        if (TryComp<JointComponent>(ent, out var jointComp) && jointComp.GetJoints.ContainsKey(GrabJoint))
            _joints.RemoveJoint(ent.Owner, GrabJoint);

        RemComp<JointVisualsComponent>(ent);

        if (TryComp<BarnacleGrabbedComponent>(target, out var grabbed) && grabbed.Grabber == ent.Owner)
            RemComp(target, grabbed);

        if (playSound && !TerminatingOrDeleted(ent))
            _audio.PlayPvs(ent.Comp.ReleaseSound, ent);

        _popup.PopupEntity(Loc.GetString("barnacle-grab-popup-released", ("barnacle", ent.Owner), ("target", target)), ent, PopupType.Medium);
    }

    [SubscribeLocalEvent]
    private void OnJointRemoved(Entity<BarnacleGrabComponent> ent, ref JointRemovedEvent args)
    {
        if (args.Joint.ID != GrabJoint)
            return;

        Release(ent);
    }

    [SubscribeLocalEvent]
    private void OnDamageChanged(Entity<BarnacleGrabComponent> ent, ref DamageDealtEvent args)
    {
        if (ent.Comp.Target == null)
            return;

        var total = args.Damage.GetTotal().Float();
        if (total <= 0f)
            return;

        ent.Comp.DamageTaken += total;
        if (ent.Comp.DamageTaken < ent.Comp.BreakDamage)
            return;

        Release(ent);
    }

    [SubscribeLocalEvent]
    private void OnMobStateChanged(Entity<BarnacleGrabComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Alive)
            Release(ent);
    }

    [SubscribeLocalEvent]
    private void OnGrabberShutdown(Entity<BarnacleGrabComponent> ent, ref ComponentShutdown args)
    {
        Release(ent, false);
    }

    [SubscribeLocalEvent]
    private void OnStandUpAttempt(Entity<BarnacleGrabbedComponent> ent, ref StandUpAttemptEvent args)
    {
        if (args.Cancelled || ent.Comp.LifeStage > ComponentLifeStage.Running)
            return;

        args.Cancelled = true;
        args.Autostand = false;
        args.Message = (Loc.GetString("barnacle-grab-cant-stand"), PopupType.SmallCaution);
    }

    [SubscribeLocalEvent]
    private void OnGrabbedShutdown(Entity<BarnacleGrabbedComponent> ent, ref ComponentShutdown args)
    {
        if (TryComp<KnockedDownComponent>(ent, out var knocked))
            _stun.SetAutoStand((ent.Owner, knocked), true);

        if (TryComp<BarnacleGrabComponent>(ent.Comp.Grabber, out var grab) && grab.Target == ent.Owner)
            Release((ent.Comp.Grabber, grab), false);
    }

    public override void UpdateBeforeSolve(bool prediction, float frameTime)
    {
        base.UpdateBeforeSolve(prediction, frameTime);

        var query = EntityQueryEnumerator<BarnacleGrabComponent, JointComponent>();
        while (query.MoveNext(out var uid, out var grab, out var jointComp))
        {
            if (grab.Target is not { } target)
                continue;

            if (!jointComp.GetJoints.TryGetValue(GrabJoint, out var joint) || joint is not DistanceJoint distance)
            {
                if (_net.IsServer)
                    Release((uid, grab));
                continue;
            }

            if (_net.IsServer && ShouldBreak((uid, grab), target))
            {
                Release((uid, grab));
                continue;
            }

            var length = (_transform.GetWorldPosition(uid) - _transform.GetWorldPosition(target)).Length();

            var newMax = MathF.Max(distance.MaxLength - grab.ReelRate * frameTime, length - grab.MaxSlack);
            newMax = MathF.Max(newMax, distance.MinLength);

            if (newMax < distance.MaxLength)
            {
                distance.MaxLength = newMax;
                distance.Length = MathF.Min(distance.Length, newMax);
                _physics.WakeBody(target);
                Dirty(uid, jointComp);
            }
        }
    }

    private bool ShouldBreak(Entity<BarnacleGrabComponent> ent, EntityUid target)
    {
        if (_timing.CurTime < ent.Comp.NextCheck)
            return false;

        ent.Comp.NextCheck = _timing.CurTime + ent.Comp.CheckInterval;

        return TerminatingOrDeleted(target) ||
               _mobState.IsDead(target) ||
               !_mobState.IsAlive(ent) ||
               !_interaction.InRangeUnobstructed(ent.Owner, target, ent.Comp.Range + 1f);
    }
}
