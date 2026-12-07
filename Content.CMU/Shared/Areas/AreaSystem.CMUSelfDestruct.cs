using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared._RMC14.Areas;

public sealed partial class AreaSystem
{
    public List<EntityCoordinates> CMUGetAreaTiles(EntityUid map, EntProtoId<AreaComponent> prototype)
    {
        var result = new List<EntityCoordinates>();
        var grids = EntityQueryEnumerator<AreaGridComponent, MapGridComponent, TransformComponent>();
        while (grids.MoveNext(out var uid, out var areas, out var grid, out var transform))
        {
            if (transform.MapUid != map)
                continue;
            foreach (var (tile, area) in areas.Areas)
            {
                if (area == prototype)
                    result.Add(_map.GridTileToLocal(uid, grid, tile).Offset(grid.TileSizeHalfVector));
            }
        }
        return result;
    }
}
