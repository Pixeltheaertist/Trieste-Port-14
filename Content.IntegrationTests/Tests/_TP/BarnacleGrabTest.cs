#nullable enable
using System.Numerics;
using Content.IntegrationTests.Tests.Movement;
using Content.Server.NPC.HTN;
using Content.Shared._TP.Barnacle.Components;
using Content.Shared._TP.Barnacle.Systems;
using Content.Shared.Stunnable;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._TP;

[TestOf(typeof(BarnacleGrabSystem))]
public sealed class BarnacleGrabTest : MovementTest
{
    private static readonly EntProtoId BarnacleProto = "TP14MobSeaBarnacle";

    protected override int Tiles => 6;

    [Test]
    public async Task GrabReelsInAndForcesCrawl()
    {
        var grabSys = SEntMan.System<BarnacleGrabSystem>();
        var pCoords = SEntMan.GetCoordinates(PlayerCoords);
        var barnacle = await SpawnEntity(BarnacleProto, pCoords.Offset(new Vector2(5, 0)));

        // We turn its AI off so it doesn't bite the player.
        await Server.WaitPost(() => SEntMan.RemoveComponent<HTNComponent>(barnacle));

        float Distance() =>
            (Transform.GetWorldPosition(barnacle) - Transform.GetWorldPosition(SPlayer)).Length();

        var barnacleStart = Transform.GetWorldPosition(barnacle);
        var startDistance = Distance();

        await Server.WaitPost(() =>
        {
            var comp = SEntMan.GetComponent<BarnacleGrabComponent>(barnacle);
            grabSys.Grab((barnacle, comp), SPlayer);
        });
        await RunTicks(1);

        Assert.Multiple(() =>
        {
            Assert.That(SEntMan.HasComponent<BarnacleGrabbedComponent>(SPlayer), "Player was not marked as grabbed.");
            Assert.That(SEntMan.HasComponent<KnockedDownComponent>(SPlayer), "Player was not knocked down by the grab.");
        });

        // This is longer than the event's knockdown time, 
        //  so they should have stood back up by now.
        await Pair.RunSeconds(3f);

        Assert.Multiple(() =>
        {
            Assert.That(Distance(), Is.LessThan(startDistance - 1.5f), "Player was not reeled in.");
            Assert.That(Transform.GetWorldPosition(barnacle), Is.EqualTo(barnacleStart), "Barnacle was dragged toward the player.");
            Assert.That(SEntMan.HasComponent<KnockedDownComponent>(SPlayer), "Player stood up while grabbed.");
        });

        // Reel the player the rest of the way in.
        await Pair.RunSeconds(5f);
        Assert.That(Distance(), Is.LessThan(1.5f), "Player was not reeled all the way in.");

        await Server.WaitPost(() =>
        {
            var comp = SEntMan.GetComponent<BarnacleGrabComponent>(barnacle);
            grabSys.Release((barnacle, comp));
        });
        await RunTicks(1);

        Assert.That(SEntMan.HasComponent<BarnacleGrabbedComponent>(SPlayer), Is.False, "Player still grabbed after release.");

        // The player is now free to stand back up.
        await Pair.RunSeconds(4f);
        Assert.That(SEntMan.HasComponent<KnockedDownComponent>(SPlayer), Is.False, "Player did not stand up after being released.");
    }
}
