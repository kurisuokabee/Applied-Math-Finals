
using System.Collections.Generic;
using UnityEngine;

public class PowerUpManager
{
    private readonly List<PowerUp> powerUps = new List<PowerUp>();
    private readonly List<Fireball> fireballs = new List<Fireball>();

    private readonly int playerColliderId;
    private readonly PlayerController player;
    private readonly BoxWorld world;

    private float invincibilityTimer;
    private float fireballTimer;

    private const float InvincibilityDuration = 5f;
    private const float FireballDuration = 10f;

    public static PowerUpManager Instance { get; private set; }

    public bool IsInvincible => invincibilityTimer > 0f;
    public float InvincibilityTimeRemaining => Mathf.Max(0f, invincibilityTimer);
    public bool IsFireballActive => fireballTimer > 0f;

    public float FireballTimeRemaining => Mathf.Max(0f, fireballTimer);

    public PowerUpManager(
        int playerColliderId,
        PlayerController player,
        BoxWorld world)
    {
        this.playerColliderId = playerColliderId;
        this.player = player;
        this.world = world;

        Instance = this;
    }

    public void SpawnPowerUp(Vector3 position, PowerUpType type)
    {
        PowerUp powerUp = new PowerUp(
            world,
            position,
            type,
            new Vector3(0.8f, 0.8f, 0.8f)
        );

        powerUps.Add(powerUp);
    }

    public void Tick(float deltaTime)
    {
        if (invincibilityTimer > 0f)
            invincibilityTimer -= deltaTime;

        if (fireballTimer > 0f)
        {
            fireballTimer -= deltaTime;

            if (Input.GetMouseButtonDown(0))
                ShootFireball();
        }

        UpdateFireballs(deltaTime);
        CheckPowerUpCollection();
    }

    private void CheckPowerUpCollection()
    {
        AABBBounds playerBounds =
            CollisionManager.Instance.GetBounds(playerColliderId);

        if (playerBounds == null)
            return;

        if (!CollisionManager.Instance.GetOverlaps(
            playerColliderId,
            playerBounds.Center,
            out List<AABBBounds> overlaps))
            return;

        foreach (AABBBounds bounds in overlaps)
        {
            if (bounds.Type != ColliderType.PowerUp)
                continue;

            PowerUp powerUp = powerUps.Find(
                item => item.ColliderId == bounds.ID
            );

            if (powerUp == null)
                continue;

            ActivatePowerUp(powerUp.Type);
            powerUp.Collect();
            powerUps.Remove(powerUp);
            break;
        }
    }

    private void ActivatePowerUp(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Fireball:
                fireballTimer = FireballDuration;
                break;

            case PowerUpType.ExtraLife:
                PlayerHealth.Instance?.AddLife();
                break;

            case PowerUpType.Invincibility:
                invincibilityTimer = InvincibilityDuration;
                break;
        }
    }

    private void ShootFireball()
    {
        float direction = player.FacingDirection;

        Vector3 spawnPosition =
            player.Position + new Vector3(direction * 0.8f, 0f, 0f);

        Fireball fireball = new Fireball(
            world,
            spawnPosition,
            direction,
            12f,
            25f,
            3f,
            new Vector3(0.5f, 0.5f, 0.5f)
        );

        fireballs.Add(fireball);
    }

    private void UpdateFireballs(float deltaTime)
    {
        for (int i = fireballs.Count - 1; i >= 0; i--)
        {
            fireballs[i].Tick(deltaTime);

            if (!fireballs[i].IsActive)
                fireballs.RemoveAt(i);
        }
    }

    public void Clear()
    {
        foreach (PowerUp powerUp in powerUps)
            powerUp.Collect();

        foreach (Fireball fireball in fireballs)
            fireball.Destroy();

        powerUps.Clear();
        fireballs.Clear();

        Instance = null;
    }
}
