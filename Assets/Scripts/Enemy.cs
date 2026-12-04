
using UnityEngine;
using System.Collections.Generic;

public class Enemy
{
    public int ColliderId { get; private set; }
    public bool IsActive { get; private set; } = true;

    private readonly BoxWorld world;
    private readonly float minX;
    private readonly float maxX;
    private readonly float speed;
    private readonly float damage;
    private readonly float maxHealth;

    private Vector3 position;
    private readonly Vector3 scale;

    private float currentHealth;
    private float direction = 1f;

    private float damageCooldownTimer;
    private const float DamageCooldown = 1f;

    public Vector3 Position => position;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    public Enemy(
        BoxWorld world,
        Vector3 position,
        Vector3 scale,
        float minX,
        float maxX,
        float speed,
        float damage,
        float health)
    {
        this.world = world;
        this.position = position;
        this.scale = scale;
        this.minX = minX;
        this.maxX = maxX;
        this.speed = speed;
        this.damage = damage;
        maxHealth = health;
        currentHealth = health;

        ColliderId = world.AddObject(
            position,
            scale,
            ColliderType.Enemy,
            true
        );
    }

    public void Tick(float deltaTime)
    {
        if (!IsActive || world == null)
            return;

        if (damageCooldownTimer > 0f)
            damageCooldownTimer -= deltaTime;

        position.x += direction * speed * deltaTime;

        if (position.x >= maxX)
        {
            position.x = maxX;
            direction = -1f;
        }
        else if (position.x <= minX)
        {
            position.x = minX;
            direction = 1f;
        }

        world.UpdateObject(ColliderId, position, scale);

        CheckPlayerCollision();
    }

    private void CheckPlayerCollision()
    {
        if (!IsActive)
            return;

        if (PlayerHealth.Instance == null ||
            !PlayerHealth.Instance.IsAlive)
            return;

        if (!CollisionManager.Instance.GetOverlaps(
            ColliderId,
            position,
            out List<AABBBounds> overlaps))
            return;

        foreach (AABBBounds bounds in overlaps)
        {
            if (bounds.Type != ColliderType.Player)
                continue;

            // Invincible player destroys the enemy.
            if (PowerUpManager.Instance?.IsInvincible == true)
            {
                Destroy();
                return;
            }

            // Prevent continuous damage.
            if (damageCooldownTimer > 0f)
                return;

            PlayerHealth.Instance.TakeDamage(damage);

            damageCooldownTimer = DamageCooldown;

            return;
        }
    }

    public void TakeDamage(float amount)
    {
        if (!IsActive || amount <= 0f)
            return;

        currentHealth -= amount;

        if (currentHealth <= 0f)
            Destroy();
    }

    public void Destroy()
    {
        if (!IsActive)
            return;

        IsActive = false;

        world?.RemoveObject(ColliderId);
    }
}
