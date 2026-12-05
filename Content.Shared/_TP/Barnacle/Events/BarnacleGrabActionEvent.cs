using Content.Shared.Actions;

namespace Content.Shared._TP.Barnacle.Events;

/// <summary>
///     Raised on the barnacle when it tries to grab a target with its tongue.
/// </summary>
public sealed partial class BarnacleGrabActionEvent : EntityTargetActionEvent;
