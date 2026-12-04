using System.Collections.Generic;
using UnityEngine;

public class GoalManager
{
    public static GoalManager Instance { get; private set; }

    public bool IsGameWon { get; private set; }

    private readonly BoxWorld world;
    private int goalColliderId = -1;

    public GoalManager(BoxWorld world)
    {
        this.world = world;
        Instance = this;
    }

    public void SpawnGoal(Vector3 position, Vector3 scale)
    {
        if (goalColliderId >= 0)
            world.RemoveObject(goalColliderId);

        goalColliderId = world.AddObject(
            position,
            scale,
            ColliderType.Goal,
            false,
            new Color(0.85f, 0.65f, 0.05f)
        );
    }

    public bool CheckPlayerCollision(Vector3 playerPosition)
    {
        if (IsGameWon || world == null || world.PlayerId < 0)
            return IsGameWon;

        bool hasOverlap = CollisionManager.Instance.GetOverlaps(
            world.PlayerId,
            playerPosition,
            out List<AABBBounds> overlaps
        );

        if (!hasOverlap)
            return false;

        foreach (AABBBounds bounds in overlaps)
        {
            if (bounds.Type == ColliderType.Goal)
            {
                Win();
                return true;
            }
        }

        return false;
    }

    private void Win()
    {
        if (IsGameWon)
            return;

        IsGameWon = true;
        Debug.Log("YOU WIN!");
    }

    public void Clear()
    {
        if (goalColliderId >= 0)
        {
            world.RemoveObject(goalColliderId);
            goalColliderId = -1;
        }

        if (Instance == this)
            Instance = null;
    }
}