using System.Collections.Generic;
using UnityEngine;

public class VoxelArrowOccupancyManager : MonoBehaviour
{
    private readonly Dictionary<VoxelSurfacePointKey, VoxelArrowMovement> occupied =
        new Dictionary<VoxelSurfacePointKey, VoxelArrowMovement>();

    public bool TryGetOwner(VoxelSurfacePointKey key, out VoxelArrowMovement owner)
    {
        return occupied.TryGetValue(key, out owner);
    }

    public void ClearAll()
    {
        occupied.Clear();
    }

    public bool RegisterArrowPath(VoxelArrowMovement arrow, IReadOnlyList<VoxelSurfacePoint> path)
    {
        if (arrow == null || path == null)
        {
            return false;
        }

        for (int i = 0; i < path.Count; i++)
        {
            VoxelSurfacePointKey key = new VoxelSurfacePointKey(path[i]);
            if (occupied.TryGetValue(key, out VoxelArrowMovement owner) && owner != null && owner != arrow)
            {
                Debug.LogWarning($"Voxel occupancy conflict on register at {path[i]} between {owner.name} and {arrow.name}.");
                return false;
            }
        }

        for (int i = 0; i < path.Count; i++)
        {
            occupied[new VoxelSurfacePointKey(path[i])] = arrow;
        }

        return true;
    }

    public void UnregisterArrowPath(VoxelArrowMovement arrow, IReadOnlyList<VoxelSurfacePoint> path)
    {
        if (arrow == null || path == null)
        {
            return;
        }

        for (int i = 0; i < path.Count; i++)
        {
            VoxelSurfacePointKey key = new VoxelSurfacePointKey(path[i]);
            if (occupied.TryGetValue(key, out VoxelArrowMovement owner) && owner == arrow)
            {
                occupied.Remove(key);
            }
        }
    }

    public bool TryCommitStep(
        VoxelArrowMovement arrow,
        VoxelSurfacePoint tail,
        VoxelSurfacePoint nextHead,
        out VoxelArrowMovement owner)
    {
        owner = null;
        if (arrow == null)
        {
            return false;
        }

        VoxelSurfacePointKey nextKey = new VoxelSurfacePointKey(nextHead);
        if (occupied.TryGetValue(nextKey, out owner))
        {
            return false;
        }

        occupied.Remove(new VoxelSurfacePointKey(tail));
        occupied[nextKey] = arrow;
        return true;
    }

    public void RemoveTail(VoxelArrowMovement arrow, VoxelSurfacePoint tail)
    {
        if (arrow == null)
        {
            return;
        }

        VoxelSurfacePointKey tailKey = new VoxelSurfacePointKey(tail);
        if (occupied.TryGetValue(tailKey, out VoxelArrowMovement owner) && owner == arrow)
        {
            occupied.Remove(tailKey);
        }
    }
}
