
using System.Collections.Generic;
using UnityEngine;

public class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } =
        new List<Matrix4x4>();

    public List<Vector4> Colors { get; } =
        new List<Vector4>();

    public int PlayerId { get; private set; } = -1;

    private readonly List<int> colliderIds =
        new List<int>();

    private readonly Dictionary<int, int> matrixIndices =
        new Dictionary<int, int>();

    private int playerMatrixIndex = -1;

    private const int MaxSpawnAttempts = 30;

    // Player 
    private static readonly Color PlayerColor =
        new Color(0.05f, 0.25f, 0.75f);

    // Enemy 
    private static readonly Color EnemyColor =
        new Color(0.7f, 0.05f, 0.05f);

    // Regular boxes 
    private static readonly Color BoxColor =
        new Color(0.12f, 0.12f, 0.12f);

    // Fireball 
    private static readonly Color FireballColor =
        new Color(0.9f, 0.25f, 0.02f);

    public BoxWorld(float width, float height, float depth)
    {
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddObject(
            position,
            Vector3.one,
            ColliderType.Player,
            false,
            PlayerColor
        );

        playerMatrixIndex = matrixIndices[PlayerId];
    }

    public void CreateGround(
        Vector3 position,
        float groundWidth,
        float groundHeight,
        float groundDepth)
    {
        Vector3 scale = new Vector3(
            groundWidth,
            groundHeight,
            groundDepth
        );

        AddObject(
            position,
            scale,
            ColliderType.Solid,
            true,
            BoxColor
        );
    }

    public void CreatePlatform(
        Vector3 position,
        Vector3 scale)
    {
        AddObject(
            position,
            scale,
            ColliderType.Solid,
            true,
            new Color(0.18f, 0.18f, 0.18f)
        );
    }

    public void SpawnRandomBoxes(
        int count,
        Vector2 xRange,
        Vector2 yRange,
        float z)
    {
        for (int i = 0; i < count; i++)
        {
            AddRandomBox(xRange, yRange, z);
        }
    }

    public void AddRandomBox(
        Vector2 xRange,
        Vector2 yRange,
        float z)
    {
        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            Vector3 position = new Vector3(
                Random.Range(xRange.x, xRange.y),
                Random.Range(yRange.x, yRange.y),
                z
            );

            Vector3 scale = new Vector3(
                Random.Range(0.5f, 3f),
                Random.Range(0.5f, 3f),
                Random.Range(0.5f, 3f)
            );

            if (IsPositionOccupied(position, scale))
                continue;

            AddObject(
                position,
                scale,
                ColliderType.Solid,
                true,
                BoxColor
            );

            return;
        }

        Debug.LogWarning(
            "BoxWorld: Could not find a valid position for a random box."
        );
    }

    private bool IsPositionOccupied(
        Vector3 position,
        Vector3 size)
    {
        AABBBounds candidate = new AABBBounds(
            position,
            size,
            -1,
            ColliderType.Solid,
            true
        );

        foreach (AABBBounds other in
                 CollisionManager.Instance.GetAllBounds())
        {
            if (candidate.Intersects(other))
                return true;
        }

        return false;
    }

    public int AddObject(
        Vector3 position,
        Vector3 scale,
        ColliderType type,
        bool isSolid,
        Color? color = null)
    {
        int id = CollisionManager.Instance.RegisterCollider(
            position,
            scale,
            type,
            isSolid
        );

        Matrix4x4 matrix = Matrix4x4.TRS(
            position,
            Quaternion.identity,
            scale
        );

        Color objectColor = color ?? GetDefaultColor(type);

        int matrixIndex = Matrices.Count;

        Matrices.Add(matrix);
        Colors.Add(objectColor);
        colliderIds.Add(id);
        matrixIndices.Add(id, matrixIndex);

        CollisionManager.Instance.UpdateMatrix(id, matrix);

        return id;
    }

    private Color GetDefaultColor(ColliderType type)
    {
        switch (type)
        {
            case ColliderType.Player:
                return PlayerColor;

            case ColliderType.Enemy:
                return EnemyColor;

            case ColliderType.Projectile:
                return FireballColor;

            default:
                return BoxColor;
        }
    }

    public void UpdateObject(
        int id,
        Vector3 position,
        Vector3 scale)
    {
        if (!matrixIndices.TryGetValue(id, out int index))
            return;

        Matrix4x4 matrix = Matrix4x4.TRS(
            position,
            Quaternion.identity,
            scale
        );

        Matrices[index] = matrix;

        CollisionManager.Instance.UpdateCollider(
            id,
            position,
            scale
        );

        CollisionManager.Instance.UpdateMatrix(id, matrix);
    }

    public void RemoveObject(int id)
    {
        if (!matrixIndices.TryGetValue(id, out int index))
            return;

        Matrices.RemoveAt(index);
        Colors.RemoveAt(index);

        matrixIndices.Remove(id);
        colliderIds.Remove(id);

        CollisionManager.Instance.RemoveCollider(id);

        foreach (int otherId in colliderIds)
        {
            if (matrixIndices[otherId] > index)
                matrixIndices[otherId]--;
        }

        if (id == PlayerId)
        {
            PlayerId = -1;
            playerMatrixIndex = -1;
        }
        else if (playerMatrixIndex > index)
        {
            playerMatrixIndex--;
        }
    }

    public void MovePlayer(Vector3 position)
    {
        if (playerMatrixIndex < 0 || PlayerId < 0)
            return;

        
        UpdateObject(
            PlayerId,
            position,
            Vector3.one
        );
    }

    public void Dispose()
    {
        foreach (int id in colliderIds)
        {
            CollisionManager.Instance.RemoveCollider(id);
        }

        colliderIds.Clear();
        matrixIndices.Clear();
        Matrices.Clear();
        Colors.Clear();

        PlayerId = -1;
        playerMatrixIndex = -1;
    }
}
