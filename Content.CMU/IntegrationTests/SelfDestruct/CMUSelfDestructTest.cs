using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server.CMU14.SelfDestruct;
using Content.Server.CMU14.ZLevels.Core;
using Content.Shared._RMC14.Areas;
using Content.Shared._RMC14.Atmos;
using Content.Shared._RMC14.Map;
using Content.Shared.CMU14.SelfDestruct;
using Content.Shared.Interaction;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.CMU14.SelfDestruct;

[TestFixture]
public sealed class CMUSelfDestructTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, Dirty = true };

    [TestCase("AU14JobCivilianCorporateLiaison", true)]
    [TestCase("AU14JobCivilianColonist", false)]
    public async Task ConsoleOpensForAuthorizedUsers(string job, bool expected)
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var user = SSpawnAtPosition("CMMobHuman", map.GridCoords);
            var console = SSpawnAtPosition("CMUSelfDestructConsole", map.GridCoords);
            SSpawnAtPosition("CMUSelfDestructOrigin", map.GridCoords);
            var minds = Server.System<SharedMindSystem>();
            var mind = minds.CreateMind(null);
            minds.TransferTo(mind, user);
            Server.System<SharedRoleSystem>().MindAddJobRole(mind, jobPrototype: job);
            Server.PlayerMan.SetAttachedEntity(Pair.Player, user);
            SEntMan.EventBus.RaiseLocalEvent(console, new ActivateInWorldEvent(user, console, true));
            var ui = Server.System<SharedUserInterfaceSystem>();
            Assert.That(ui.IsUiOpen(console, CMUSelfDestructUi.Key, user), Is.EqualTo(expected));
            var attempt = new BoundUserInterfaceMessageAttempt(user, console, CMUSelfDestructUi.Key,
                new OpenBoundInterfaceMessage());
            SEntMan.EventBus.RaiseLocalEvent(console, attempt);
            Assert.That(attempt.Cancelled, Is.EqualTo(!expected));
            SEntMan.EventBus.RaiseLocalEvent(console, new CMUSelfDestructStartMessage { Actor = user });
            var hasState = ui.TryGetUiState<CMUSelfDestructUiState>(console, CMUSelfDestructUi.Key, out var state);
            if (expected)
            {
                Assert.That(hasState, Is.True);
                Assert.That(state!.Status, Is.EqualTo(CMUSelfDestructStatus.CountingDown));
            }
            else
                Assert.That(hasState, Is.False);
        });
    }

    [TestCase("AU14JobCivilianCorporateLiaison", true)]
    [TestCase("AU14JobCivilianCorporateAssistant", true)]
    [TestCase("RMCPMCLeader", true)]
    [TestCase("AU14JobGOVFORAdjutant", true)]
    [TestCase("AU14JobGOVFORPlatCo", true)]
    [TestCase("AU14JobGOVFORPlatOp", true)]
    [TestCase("AU14JobGOVFOROfficerIntel", true)]
    [TestCase("AU14JobCivilianColonist", false)]
    public async Task OnlySpecifiedJobsCanActivate(string job, bool expected)
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var user = SSpawnAtPosition("CMMobHuman", map.GridCoords);
            var minds = Server.System<SharedMindSystem>();
            var mind = minds.CreateMind(null);
            minds.TransferTo(mind, user);
            Server.System<SharedRoleSystem>().MindAddJobRole(mind, jobPrototype: job);
            Assert.That(Server.System<CMUSelfDestructSystem>().Authorized(user), Is.EqualTo(expected));
        });
    }

    [Test]
    public async Task FireUsesOnlyPaintedAreaAndThreatsStayOnTheirNetwork()
    {
        var lab = await Pair.CreateTestMap();
        var lower = await Pair.CreateTestMap();
        var ship = await Pair.CreateTestMap();
        EntityUid planetXeno = default;
        EntityUid lowerXeno = default;
        EntityUid shipXeno = default;
        var inside = lab.GridCoords;
        var outside = inside.Offset(new Vector2(1, 0));

        await Server.WaitAssertion(() =>
        {
            var map = Server.System<SharedMapSystem>();
            var levels = Server.System<CMUZLevelsSystem>();
            var network = levels.CreateZNetwork();
            Assert.That(levels.TryAddMapsIntoZNetwork(network,
                new() { [lab.MapUid] = 0, [lower.MapUid] = -1 }), Is.True);
            var tileDefinitions = Server.ResolveDependency<ITileDefinitionManager>();
            map.SetTile(lab.Grid.Owner, lab.Grid.Comp, inside, new Tile(tileDefinitions["Plating"].TileId));
            map.SetTile(lab.Grid.Owner, lab.Grid.Comp, outside, new Tile(tileDefinitions["Plating"].TileId));
            var gridAreas = SEntMan.EnsureComponent<AreaGridComponent>(lab.Grid.Owner);
            Server.System<AreaSystem>().ReplaceArea(gridAreas,
                map.CoordinatesToTile(lab.Grid.Owner, lab.Grid.Comp, inside), "AU14AreaStableGarrisonWeyland");
            planetXeno = SSpawnAtPosition("CMXenoDrone", outside);
            lowerXeno = SSpawnAtPosition("CMU14XenoNeomorph", lower.GridCoords);
            shipXeno = SSpawnAtPosition("CMXenoDrone", ship.GridCoords);
            var mapUid = SEntMan.GetComponent<TransformComponent>(lab.Grid.Owner).MapUid!.Value;
            Server.System<CMUSelfDestructSystem>().Detonate(mapUid, inside);
            var rmcMap = Server.System<RMCMapSystem>();
            Assert.That(rmcMap.HasAnchoredEntityEnumerator<TileFireComponent>(inside, out _), Is.True);
            Assert.That(rmcMap.HasAnchoredEntityEnumerator<TileFireComponent>(outside, out _), Is.False);
        });
        await Pair.RunTicksSync(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.Deleted(planetXeno), Is.True);
            Assert.That(SEntMan.Deleted(lowerXeno), Is.True);
            Assert.That(SEntMan.Deleted(shipXeno), Is.False);
        });
    }
}
