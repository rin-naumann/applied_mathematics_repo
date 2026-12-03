using UnityEngine;
using System.Collections.Generic;

// Only job: read input, apply gravity, and move the player against CollisionManager.
// This is where jump (assignment requirement 1) belongs.
public class PlayerController
{
    public bool HasWon { get; private set; }

    public int MaxHealth { get; } = 3;
    public int Health { get; private set; }
    public bool HasLost => Health <= 0;

    private float invulnerableTimer;
    private const float HitInvulnerableSeconds = 1f;

    private float invincibleTimer;
    private const float InvincibleSeconds = 10f;
    public bool IsInvincible => invincibleTimer > 0f;

    private int fireballAmmo;
    private int facing = 1;
    private const int FireballsPerPickup = 5;

    public string Status
    {
        get
        {
            string text = "";
            if (IsInvincible) text += $"Invincible: {invincibleTimer:0.0}s\n";
            if (fireballAmmo > 0) text += $"Fireballs: {fireballAmmo} (F)";
            return text;
        }
    }

    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;

    private Vector3 position;
    private Vector3 velocity;
    private float jumpSpeed = 20f;
    private bool isGrounded;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition, float speed, float gravity)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        Health = MaxHealth;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        if (HasWon || HasLost) return;

        if (invulnerableTimer > 0f) invulnerableTimer -= deltaTime;
        if (invincibleTimer > 0f) invincibleTimer -= deltaTime;

        CheckGrounded();
        ApplyGravity(deltaTime);
        Jump();
        Shoot();
        MoveHorizontal(deltaTime);
        MoveVertical(deltaTime);

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);

        CheckEnemies();
        CheckPickups();

        if (position.y < -40f) Die();

        if (world.IsPlayerAtGoal(position))
        {
            HasWon = true;
            Debug.Log("You win!");
        }
    }

    private void ApplyGravity(float deltaTime)
    {
        float currentGravity = velocity.y > 0 ? gravity * 3 : gravity;
        
        if (!isGrounded) velocity.y -= currentGravity * deltaTime;
        else velocity.y = 0;
    }

    private void MoveHorizontal(float deltaTime)
    {
        float currentSpeed = speed * (isGrounded ? 1 : 0.5f);

        float input = 0;
        if (Input.GetKey(KeyCode.A)) input -= 1;
        if (Input.GetKey(KeyCode.D)) input += 1;
        if (input != 0) facing = (int)input;

        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!IsBlocked(target)) position.x = target.x;
        else if (TouchesHazard(target)) Die();
    }

    private void Jump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded) velocity.y = jumpSpeed;
    }

    private void MoveVertical(float deltaTime)
    {

        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (!IsBlocked(target)) position.y = target.y;
        else if (TouchesHazard(target)) Die();
        else velocity.y = 0;
    }

    private void CheckGrounded()
    {
        Vector3 target = position;
        target.y -= 0.05f;
        if (TouchesHazard(target)) Die();
        isGrounded = IsBlocked(target) && velocity.y <= 0;
    }

    private void CheckPickups()
    {
        Pickup pickup = world.Pickups.GetTouching(world.GetPlayerBounds(position));
        if (pickup == null) return;

        world.Pickups.Collect(pickup);
        ApplyPowerup(pickup.Type);
    }

    private void CheckEnemies()
    {
        AABBBounds playerBounds = world.GetPlayerBounds(position);

        Enemy touching;
        while ((touching = world.Enemies.GetTouching(playerBounds)) != null)
        {
            if (IsInvincible) touching.Alive = false;
            else { TakeDamage(1); break; }
        }
    }

    private void ApplyPowerup(PowerupType type)
    {
        switch (type)
        {
            case PowerupType.ExtraLife:
                Health++;
                Debug.Log("Extra life! Health: " + Health);
                break;

            case PowerupType.Invincibility:
                invincibleTimer = InvincibleSeconds;
                Debug.Log("Invincible!");
                break;

            case PowerupType.Fireball:
                fireballAmmo += FireballsPerPickup;
                Debug.Log("Fireballs: " + fireballAmmo);
                break;
        }
    }

    private bool TouchesHazard(Vector3 proposedPosition)
    {
        if (CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out List<int> collidingIds))
        {
            foreach (int id in collidingIds) if (world.hazardousBoxes.Contains(id)) return true;
        }
        return false;
    }

    private bool IsBlocked(Vector3 proposedPosition)
    {
        return CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out _);
    }

    private void Shoot()
    {
        if (!Input.GetKeyDown(KeyCode.F) || fireballAmmo <= 0) return;

        fireballAmmo--;
        Vector3 origin = position + new Vector3(facing * 0.75f, 0f, 0f);   // just outside the player's box
        world.Fireballs.Spawn(origin, facing);
    }

    public void TakeDamage(int amount)
    {
        if (HasWon || HasLost) return;
        if (invulnerableTimer > 0f) return;

        Health = Mathf.Max(0, Health - amount);
        invulnerableTimer = HitInvulnerableSeconds;
        Debug.Log("Health: " + Health);
    }

    private void Die()
    {
        Health = 0;
        Debug.Log("You died!");
    }
}
