using System.Collections.Generic;
using UnityEngine;

// Only job: create and hold every box in the world (player, ground, random boxes),
// keeping each one's render matrix and CollisionManager entry in sync.
public class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> HazardMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> GoalMatrices { get; } = new List<Matrix4x4>();
    private AABBBounds goalBounds;
    public HashSet<int> hazardousBoxes { get; } = new HashSet<int>();
    public EnemyManager Enemies { get; }
    public PickupManager Pickups { get; }
    public FireballManager Fireballs { get; }
    public int PlayerId { get; private set; } = -1;

    private readonly float width;
    private readonly float height;
    private readonly float depth;
    private int playerMatrixIndex = -1;

    public BoxWorld(float width, float height, float depth)
    {
        this.width = width;
        this.height = height;
        this.depth = depth;
        Enemies = new EnemyManager(width, height, depth);
        Pickups = new PickupManager(width, height, depth);
        Fireballs = new FireballManager(width, height, depth);
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(position, Quaternion.identity, Vector3.one, ScaledSize(Vector3.one), isPlayer: true);
        playerMatrixIndex = Matrices.Count - 1;
    }

    public void CreateGround(Vector3 position, float groundWidth, float groundDepth)
    {
        Vector3 scale = new Vector3(groundWidth, 1f, groundDepth);
        AddBox(position, Quaternion.identity, scale, scale, isPlayer: false);
    }

    public void SpawnRandomBoxes(int count, Vector2 xRange, Vector2 yRange, float z)
    {
        for (int i = 0; i < count; i++)
        {
            AddRandomBox(xRange, yRange, z);
        }
    }

    public void AddRandomBox(Vector2 xRange, Vector2 yRange, float z)
    {
        Vector3 position = new Vector3(Random.Range(xRange.x, xRange.y), Random.Range(yRange.x, yRange.y), z);
        Quaternion rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        Vector3 scale = new Vector3(Random.Range(0.5f, 3f), Random.Range(0.5f, 3f), Random.Range(0.5f, 3f));
        AddBox(position, rotation, scale, ScaledSize(scale), isPlayer: false);
    }

    public int CreatePlatform(float leftX, float bottomY, float boxWidth, float boxHeight, bool isHazard = false)
    {
        Vector3 position = new Vector3(leftX + boxWidth / 2f, bottomY + boxHeight / 2f, 0);
        Vector3 scale = new Vector3(boxWidth, boxHeight, 1f);
        return AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false, isHazard: isHazard);
    }

    public int CreateHazardousBox(float leftX, float bottomY, float boxWidth, float boxHeight)
    {
        int id = CreatePlatform(leftX, bottomY, boxWidth, boxHeight, isHazard: true);
        hazardousBoxes.Add(id);
        return id;
    }

    public void CreateGoal(float leftX, float bottomY, float boxWidth, float boxHeight)
    {
        Vector3 position = new Vector3(leftX + boxWidth / 2f, bottomY + boxHeight / 2f, 0);
        Vector3 scale = new Vector3(boxWidth, boxHeight, 1f);

        goalBounds = new AABBBounds(position, ScaledSize(scale), -1);
        GoalMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, scale));
    }

    public bool IsPlayerAtGoal(Vector3 playerPosition)
    {
        if (goalBounds == null) return false;

        AABBBounds playerBounds = new AABBBounds(playerPosition, ScaledSize(Vector3.one), -1);
        return goalBounds.Intersects(playerBounds);
    }

    public AABBBounds GetPlayerBounds(Vector3 position) => new AABBBounds(position, ScaledSize(Vector3.one), -1);

        public void BuildLevel()
    {
        float g = -19.5f;   // top of the ground (Ground Y -20, plus half its height of 1)

        // ---- Boundary walls ----
        CreatePlatform(-12f, g, 1f, 14f);  // left wall
        CreatePlatform(53f, g, 1f, 14f);  // right wall

        // ---- Section 1: stairs over the first pit (2-unit gaps) ----
        CreatePlatform(5.5f, g, 2.25f, 1.25f);  // step 1
        CreateHazardousBox(7.75f, g, 12.5f, 0.5f);  // pit 1
        CreatePlatform(9.75f, g + 1.75f, 3f, 0.25f);  // platform A
        CreatePlatform(14.75f, g + 2.5f, 3.5f, 0.25f);  // platform B

        // ---- Section 2: tall step, corridor and overhang ----
        CreatePlatform(20.25f, g, 8.5f, 3.75f);  // tall step
        CreateHazardousBox(22.5f, g + 5.75f, 0.25f, 1.5f);  // hazard strip above the corridor entrance
        CreatePlatform(22.75f, g + 5.25f, 6f, 2f);  // overhang (the corridor roof)

        // ---- Section 3: block with an enemy ----
        CreateHazardousBox(28.75f, g, 2f, 0.5f);  // pit 2
        CreatePlatform(30.75f, g, 5.25f, 1.75f);  // block 2

        // ---- Section 4: stairs to the goal ----
        CreateHazardousBox(36f, g, 13.25f, 0.5f);  // pit 3
        CreatePlatform(38f, g + 2.5f, 1.5f, 0.25f);  // stair 1
        CreatePlatform(41.5f, g + 3.5f, 2f, 0.25f);  // stair 2
        CreatePlatform(45.5f, g + 4.25f, 1.75f, 0.25f);  // stair 3
        CreatePlatform(49.25f, g, 3.75f, 5.5f);  // goal tower
        CreateGoal(52.25f, g + 5.5f, 0.75f, 2.25f);  // goal

        // ---- Enemies: left edge, right edge, bottom, width, height, speed ----
        Enemies.Create(2.5f, 5.25f, g, 0.8f, 0.8f, 2f);  // ground, before step 1
        Enemies.Create(9.75f, 12.75f, g + 2f, 0.9f, 0.9f, 1.5f);  // platform A
        Enemies.Create(22.75f, 28.75f, g + 3.75f, 0.8f, 0.8f, 2.5f);  // the corridor
        Enemies.Create(30.75f, 36f, g + 1.75f, 1f, 1f, 3f);  // block 2
        Enemies.Create(49.5f, 52f, g + 5.5f, 1f, 1f, 2f);  // goal tower

        // ---- Powerups ----
        Pickups.Create(PowerupType.ExtraLife, 16f, g + 3.5f, 0.5f);  // over platform B
        Pickups.Create(PowerupType.Fireball, 21f, g + 6.5f, 0.5f);  // above the tall step
        Pickups.Create(PowerupType.Invincibility, 31f, g + 5.5f, 0.5f);  // in the air past the corridor exit
    }

    // Called every frame by PlayerController to write the player's new position back.
    public void MovePlayer(Vector3 position)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
        Matrices[playerMatrixIndex] = matrix;
        CollisionManager.Instance.UpdateCollider(PlayerId, position, ScaledSize(Vector3.one));
        CollisionManager.Instance.UpdateMatrix(PlayerId, matrix);
    }

    private Vector3 ScaledSize(Vector3 scale) => new Vector3(width * scale.x, height * scale.y, depth * scale.z);

    private int AddBox(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 colliderSize, bool isPlayer, bool isHazard = false)
    {
        int id = CollisionManager.Instance.RegisterCollider(position, colliderSize, isPlayer);
        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);
        if (isHazard) HazardMatrices.Add(matrix);
        else Matrices.Add(matrix);
        CollisionManager.Instance.UpdateMatrix(id, matrix);
        return id;
    }
}
