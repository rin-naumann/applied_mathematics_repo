using System.Collections.Generic;
using UnityEngine;

public class Fireball
{
    public Vector3 Position;
    public int Direction;      // 1 = right, -1 = left
    public float TimeLeft;
    public AABBBounds Bounds;
}

// Only job: move fireballs in straight lines and remove them when they hit something.
public class FireballManager
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

    private const float Speed = 12f;
    private const float Lifetime = 3f;

    private readonly List<Fireball> fireballs = new List<Fireball>();
    private readonly Vector3 scale = new Vector3(0.4f, 0.4f, 1f);
    private readonly Vector3 size;
    private readonly int probeId;

    public FireballManager(float meshWidth, float meshHeight, float meshDepth)
    {
        size = new Vector3(meshWidth * scale.x, meshHeight * scale.y, meshDepth * scale.z);
        probeId = CollisionManager.Instance.RegisterCollider(new Vector3(0f, 10000f, 0f), size);
    }

    public int Count => fireballs.Count;

    public void Spawn(Vector3 position, int direction)
    {
        fireballs.Add(new Fireball
        {
            Position = position,
            Direction = direction,
            TimeLeft = Lifetime,
            Bounds = new AABBBounds(position, size, -1)
        });
    }

    public void Update(float deltaTime, EnemyManager enemies)
    {
        Matrices.Clear();

        // Count backwards so removing an item doesn't skip the next one.
        for (int i = fireballs.Count - 1; i >= 0; i--)
        {
            Fireball f = fireballs[i];

            f.Position.x += f.Direction * Speed * deltaTime;
            f.TimeLeft -= deltaTime;
            f.Bounds.UpdateBounds(f.Position, size);

            bool hitWall = CollisionManager.Instance.CheckCollision(probeId, f.Position, out _);

            Enemy hitEnemy = enemies.GetTouching(f.Bounds);
            if (hitEnemy != null) hitEnemy.Alive = false;

            if (hitWall || hitEnemy != null || f.TimeLeft <= 0f)
            {
                fireballs.RemoveAt(i);
                continue;
            }

            Matrices.Add(Matrix4x4.TRS(f.Position, Quaternion.identity, scale));
        }
    }
}