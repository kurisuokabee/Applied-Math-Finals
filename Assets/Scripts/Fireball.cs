
using System.Collections.Generic;
using UnityEngine;

public class Fireball
{
    public int ColliderId { get; private set; }
    public bool IsActive { get; private set; } = true;

    private readonly BoxWorld world;

    private Vector3 position;
    private readonly Vector3 scale;

    private readonly float speed;
    private readonly float damage;
    private readonly float lifetime;

    private float lifetimeTimer;
    private readonly float direction;

    public Fireball(
        BoxWorld world,
        Vector3 position,
        float direction,
        float speed,
        float damage,
        float lifetime,
        Vector3 scale)
    {
        this.world = world;
        this.position = position;
        this.direction = Mathf.Sign(direction);
        this.speed = speed;
        this.damage = damage;
        this.lifetime = lifetime;
        this.scale = scale;

        ColliderId = world.AddObject(
            position,
            scale,
            ColliderType.Projectile,
            false
        );
    }

    public void Tick(float deltaTime)
    {
        if (!IsActive || world == null)
            return;

        lifetimeTimer += deltaTime;

        if (lifetimeTimer >= lifetime)
        {
            Destroy();
            return;
        }

        position.x += direction * speed * deltaTime;

        world.UpdateObject(
            ColliderId,
            position,
            scale
        );

        CheckCollision();
    }

    private void CheckCollision()
    {
        if (!CollisionManager.Instance.GetOverlaps(
            ColliderId,
            position,
            out List<AABBBounds> overlaps))
            return;

        foreach (AABBBounds bounds in overlaps)
        {
            if (bounds.Type == ColliderType.Enemy)
            {
                EnemyManager.Instance?.DamageEnemy(
                    bounds.ID,
                    damage
                );

                Destroy();
                return;
            }

            if (bounds.Type == ColliderType.Obstacle ||
                bounds.Type == ColliderType.LethalObstacle ||
                bounds.Type == ColliderType.Solid)
            {
                Destroy();
                return;
            }
        }
    }

    public void Destroy()
    {
        if (!IsActive)
            return;

        IsActive = false;

        world?.RemoveObject(ColliderId);
    }
}
