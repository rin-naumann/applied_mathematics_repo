using System.Collections.Generic;
using UnityEngine;

public enum PowerupType { ExtraLife, Invincibility, Fireball }

public class Pickup
{
    public PowerupType Type;
    public AABBBounds Bounds;
    public Matrix4x4 Matrix;
    public bool Collected;
}

// Only job: hold the pickups, hand out their draw matrices and report which one the player touches.
public class PickupManager
{
    private readonly List<Pickup> pickups = new List<Pickup>();
    private readonly List<Matrix4x4>[] matrices;   // one list per PowerupType
    private readonly float meshWidth, meshHeight, meshDepth;

    public PickupManager(float meshWidth, float meshHeight, float meshDepth)
    {
        this.meshWidth = meshWidth;
        this.meshHeight = meshHeight;
        this.meshDepth = meshDepth;

        int typeCount = System.Enum.GetValues(typeof(PowerupType)).Length;
        matrices = new List<Matrix4x4>[typeCount];
        for (int i = 0; i < typeCount; i++) matrices[i] = new List<Matrix4x4>();
    }

    public List<Matrix4x4> GetMatrices(PowerupType type) => matrices[(int)type];

    // A small square pickup sitting at leftX with its underside at bottomY.
    public void Create(PowerupType type, float leftX, float bottomY, float boxSize)
    {
        Vector3 scale = new Vector3(boxSize, boxSize, 1f);
        Vector3 size = new Vector3(meshWidth * scale.x, meshHeight * scale.y, meshDepth * scale.z);
        Vector3 position = new Vector3(leftX + boxSize / 2f, bottomY + boxSize / 2f, 0f);

        pickups.Add(new Pickup
        {
            Type = type,
            Bounds = new AABBBounds(position, size, -1),
            Matrix = Matrix4x4.TRS(position, Quaternion.identity, scale)
        });
        Rebuild();
    }

    // Returns the first uncollected pickup overlapping the box, or null.
    public Pickup GetTouching(AABBBounds other)
    {
        foreach (Pickup p in pickups)
        {
            if (!p.Collected && p.Bounds.Intersects(other)) return p;
        }
        return null;
    }

    public void Collect(Pickup pickup)
    {
        pickup.Collected = true;
        Rebuild();
    }

    private void Rebuild()
    {
        foreach (List<Matrix4x4> list in matrices) list.Clear();

        foreach (Pickup p in pickups)
        {
            if (!p.Collected) matrices[(int)p.Type].Add(p.Matrix);
        }
    }
}