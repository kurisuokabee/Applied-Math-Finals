
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager
{
    public static EnemyManager Instance { get; private set; }

    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly BoxWorld world;
    public IReadOnlyList<Enemy> Enemies => enemies;
    
    public EnemyManager(BoxWorld world)
    {
        this.world = world;
        Instance = this;
    }

    public void SpawnEnemy(
        Vector3 position,
        Vector3 scale,
        float minX,
        float maxX,
        float speed,
        float damage,
        float health)
    {
        Enemy enemy = new Enemy(
            world,
            position,
            scale,
            minX,
            maxX,
            speed,
            damage,
            health
        );

        enemies.Add(enemy);
    }

    public void Tick(float deltaTime)
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = enemies[i];

            enemy.Tick(deltaTime);

            if (!enemy.IsActive)
                enemies.RemoveAt(i);
        }
    }

    public void DamageEnemy(int colliderId, float damage)
    {
        Enemy enemy = enemies.Find(
            item => item.ColliderId == colliderId
        );

        enemy?.TakeDamage(damage);

        enemies.RemoveAll(item => !item.IsActive);
    }

    public void Clear()
    {
        foreach (Enemy enemy in enemies)
        {
            enemy.Destroy();
        }

        enemies.Clear();

        if (Instance == this)
            Instance = null;
    }
}
