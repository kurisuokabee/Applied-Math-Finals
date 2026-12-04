
using UnityEngine;

public class PowerUp
{
    public int ColliderId { get; private set; }
    public Vector3 Position { get; private set; }
    public PowerUpType Type { get; private set; }

    private readonly BoxWorld world;
    private readonly Vector3 scale;

    public PowerUp(
        BoxWorld world,
        Vector3 position,
        PowerUpType type,
        Vector3 scale)
    {
        this.world = world;
        Position = position;
        Type = type;
        this.scale = scale;

        ColliderId = world.AddObject(
            position,
            scale,
            ColliderType.PowerUp,
            false,
            GetPowerUpColor(type)
        );
    }

    private Color GetPowerUpColor(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Fireball:
                return new Color(0.9f, 0.25f, 0.02f);

            case PowerUpType.ExtraLife:
                return new Color(0.02f, 0.55f, 0.12f);

            case PowerUpType.Invincibility:
                return new Color(0.4f, 0.08f, 0.7f);

            default:
                return Color.gray;
        }
    }

    public void Collect()
    {
        world?.RemoveObject(ColliderId);
    }
}
