#nullable enable
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared._TP.Kitchen.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;

namespace Content.IntegrationTests.Tests._TP;

public sealed class TP14CoffeeHeatTest : InteractionTest
{
    [Test]
    public async Task HeatKeepsPrepButNewGroundsReset()
    {
        var sol = SEntMan.System<SharedSolutionContainerSystem>();
        await SpawnTarget("TP14CoffeeBasket");
        var basket = STarget!.Value;

        await Server.WaitPost(() =>
        {
            sol.TryGetDrainableSolution(basket, out var s, out _);
            sol.TryAddReagent(s!.Value, "GroundCoffeeMedium", FixedPoint2.New(15), out _);
        });

        await InteractUsing("TP14CoffeeMixer");
        await InteractUsing("TP14CoffeePress");
        Assert.That(SEntMan.GetComponent<CoffeeBasketComponent>(basket).Prep, Is.EqualTo(CoffeePrep.Stirred | CoffeePrep.Tamped));

        // What JellidSystem.UpdateHeldThermals does every second to the active-hand item.
        await Server.WaitPost(() =>
        {
            foreach (var (_, s) in sol.EnumerateSolutions(basket))
                for (var i = 0; i < 20; i++)
                    sol.AddThermalEnergy(s, 30f);
        });
        await RunTicks(5);
        Assert.That(SEntMan.GetComponent<CoffeeBasketComponent>(basket).Prep, Is.EqualTo(CoffeePrep.Stirred | CoffeePrep.Tamped), "heat wiped prep");

        await Server.WaitPost(() =>
        {
            sol.TryGetDrainableSolution(basket, out var s, out _);
            sol.TryAddReagent(s!.Value, "GroundCoffeeMedium", FixedPoint2.New(5), out _);
        });
        await RunTicks(5);
        Assert.That(SEntMan.GetComponent<CoffeeBasketComponent>(basket).Prep, Is.EqualTo(CoffeePrep.None), "new grounds should reset prep");
    }
}
