using UnityEngine;

public class Obstacle
{
    public int ColliderId { get; private set; }
    public ColliderType Type { get; private set; }
    public float Damage { get; private set; }
    public bool IsActive { get; private set; } = true;

    private readonly BoxWorld world;

    public Obstacle(
        BoxWorld world,
        Vector3 position,
        Vector3 scale,
        bool isLethal,
        float damage)
    {
        this.world = world;

        Type = isLethal
            ? ColliderType.LethalObstacle
            : ColliderType.Obstacle;

        Damage = damage;

        Color color = isLethal
            ? new Color(0.55f, 0.02f, 0.02f)
            : new Color(0.35f, 0.22f, 0.08f);

        ColliderId = world.AddObject(
            position,
            scale,
            Type,
            true,
            color
        );
    }

    public void Destroy()
    {
        if (!IsActive)
            return;

        IsActive = false;
        world.RemoveObject(ColliderId);
    }
}