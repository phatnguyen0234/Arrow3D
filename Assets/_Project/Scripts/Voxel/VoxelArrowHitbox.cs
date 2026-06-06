using UnityEngine;

public class VoxelArrowHitbox : MonoBehaviour
{
    public VoxelArrowMovement Owner { get; private set; }

    public void Configure(VoxelArrowMovement owner)
    {
        Owner = owner;
    }
}
