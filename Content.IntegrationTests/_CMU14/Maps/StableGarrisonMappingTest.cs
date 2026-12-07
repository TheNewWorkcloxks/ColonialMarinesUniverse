using System.Linq;
using Content.Shared.Maps;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests._CMU14.Maps;

[TestFixture]
public sealed class StableGarrisonMappingTest
{
    [Test]
    public async Task ReduxLevelsLoadForMapping()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        await pair.Server.WaitAssertion(() =>
        {
            var entities = pair.Server.EntMan;
            var map = pair.Server.ResolveDependency<IPrototypeManager>().Index<GameMapPrototype>("StableGarrisonRedux");
            var loader = entities.System<MapLoaderSystem>();
            var maps = entities.System<SharedMapSystem>();
            var options = new DeserializationOptions { StoreYamlUids = true };

            foreach (var path in map.MapsBelow.Prepend(map.MapPath).Concat(map.MapsAbove))
            {
                Assert.That(loader.TryLoadMap(path, out var loaded, out _, options), Is.True, $"Failed to load {path}");
                maps.DeleteMap(loaded!.Value.Comp.MapId);
            }
        });
    }
}
