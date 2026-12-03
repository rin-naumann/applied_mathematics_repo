using System.Collections.Generic;
using UnityEngine;

public class Enemy
{
    public Vector3 Position;
    public Vector3 Scale;
    public AABBBounds Bounds;
    public float LeftLimit;     // smallest centre X
    public float RightLimit;    // largest centre X
    public float Speed;
    public int Direction = 1;   // 1 = right, -1 = left
    public bool Alive = true;
}

// Only job: hold the enemies, move them back and forth, and report who the player touches.
public class EnemyManager
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly float meshWidth, meshHeight, meshDepth;

    public EnemyManager(float meshWidth, float meshHeight, float meshDepth)
    {
        this.meshWidth = meshWidth;
        this.meshHeight = meshHeight;
        this.meshDepth = meshDepth;
    }

    // leftX / rightX are the outer edges of the whole patrol area, bottomY is where it stands.
    public Enemy Create(float leftX, float rightX, float bottomY, float boxWidth, float boxHeight, float speed)
    {
        Vector3 scale = new Vector3(boxWidth, boxHeight, 1f);
        Vector3 size = new Vector3(meshWidth * scale.x, meshHeight * scale.y, meshDepth * scale.z);
        Vector3 position = new Vector3(leftX + boxWidth / 2f, bottomY + boxHeight / 2f, 0f);

        Enemy enemy = new Enemy
        {
            Position = position,
            Scale = scale,
            Bounds = new AABBBounds(position, size, -1),
            LeftLimit = leftX + boxWidth / 2f,
            RightLimit = rightX - boxWidth / 2f,
            Speed = speed
        };
        enemies.Add(enemy);
        return enemy;
    }

    public void Update(float deltaTime)
    {
        Matrices.Clear();

        foreach (Enemy e in enemies)
        {
            if (!e.Alive) continue;

            e.Position.x += e.Direction * e.Speed * deltaTime;

            if (e.Position.x >= e.RightLimit)
            {
                e.Position.x = e.RightLimit;
                e.Direction = -1;
            }
            else if (e.Position.x <= e.LeftLimit)
            {
                e.Position.x = e.LeftLimit;
                e.Direction = 1;
            }

            e.Bounds.UpdateBounds(e.Position, e.Bounds.Size);
            Matrices.Add(Matrix4x4.TRS(e.Position, Quaternion.identity, e.Scale));
        }
    }

    // Returns the first living enemy overlapping the box, or null.
    public Enemy GetTouching(AABBBounds other)
    {
        foreach (Enemy e in enemies)
        {
            if (e.Alive && e.Bounds.Intersects(other)) return e;
        }
        return null;
    }
}