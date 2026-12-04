using System.Collections.Generic;
using UnityEngine;

public class ObstacleManager
{
    public static ObstacleManager Instance { get; private set; }

    private readonly BoxWorld world;

    private readonly Dictionary<int, Obstacle> obstacles =
        new Dictionary<int, Obstacle>();

    private readonly HashSet<int> currentContacts =
        new HashSet<int>();

    private readonly HashSet<int> previousContacts =
        new HashSet<int>();

    public ObstacleManager(BoxWorld world)
    {
        this.world = world;
        Instance = this;
    }

    public void SpawnObstacle(
        Vector3 position,
        Vector3 scale,
        bool isLethal,
        float damage = 20f)
    {
        Obstacle obstacle = new Obstacle(
            world,
            position,
            scale,
            isLethal,
            damage
        );

        obstacles.Add(obstacle.ColliderId, obstacle);
    }

    public void BeginPlayerTick()
    {
        currentContacts.Clear();
    }

    public void HandlePlayerCollision(
        List<AABBBounds> collisions)
    {
        foreach (AABBBounds bounds in collisions)
        {
            if (!obstacles.TryGetValue(
                bounds.ID,
                out Obstacle obstacle))
            {
                continue;
            }

            currentContacts.Add(bounds.ID);

            // Only trigger once while touching the same obstacle.
            if (previousContacts.Contains(bounds.ID))
                continue;

            if (PowerUpManager.Instance?.IsInvincible == true)
            {
                obstacle.Destroy();
                obstacles.Remove(bounds.ID);
                continue;
            }

            if (obstacle.Type == ColliderType.LethalObstacle)
            {
                PlayerHealth.Instance?.TakeDamage(
                    PlayerHealth.Instance.MaxHealth
                );
            }
            else
            {
                PlayerHealth.Instance?.TakeDamage(obstacle.Damage);
            }
        }
    }

    public void EndPlayerTick()
    {
        previousContacts.Clear();

        foreach (int id in currentContacts)
        {
            previousContacts.Add(id);
        }
    }

    public void Clear()
    {
        foreach (Obstacle obstacle in obstacles.Values)
        {
            obstacle.Destroy();
        }

        obstacles.Clear();
        currentContacts.Clear();
        previousContacts.Clear();

        if (Instance == this)
            Instance = null;
    }
}