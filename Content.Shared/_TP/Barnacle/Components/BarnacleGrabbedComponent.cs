using Content.Shared._TP.Barnacle.Systems;
using Robust.Shared.GameStates;

namespace Content.Shared._TP.Barnacle.Components;

/// <summary>
/// Added to an entity while a <see cref="BarnacleGrabComponent"/> has a hold of it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(BarnacleGrabSystem))]
public sealed partial class BarnacleGrabbedComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid Grabber;
}
