
using System.Collections.Generic;
using UnityEngine;

public enum ColliderType
{
    Player,
    Solid,
    Enemy,
    PowerUp,
    Obstacle,
    LethalObstacle,
    Goal,
    Projectile
}

public class AABBBounds
{
    public Vector3 Center { get; private set; }
    public Vector3 Size { get; private set; }
    public Vector3 Extents { get; private set; }
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }

    public int ID { get; private set; }
    public ColliderType Type { get; private set; }
    public bool IsSolid { get; private set; }

    public Matrix4x4 Matrix { get; set; }

    public AABBBounds(
        Vector3 center,
        Vector3 size,
        int id,
        ColliderType type,
        bool isSolid)
    {
        ID = id;
        Type = type;
        IsSolid = isSolid;

        UpdateBounds(center, size);
    }

    public void UpdateBounds(Vector3 center, Vector3 size)
    {
        Center = center;
        Size = size;
        Extents = size * 0.5f;

        Min = center - Extents;
        Max = center + Extents;
    }

    public bool Intersects(AABBBounds other)
    {
        return !(Max.x <= other.Min.x || Min.x >= other.Max.x ||
                 Max.y <= other.Min.y || Min.y >= other.Max.y ||
                 Max.z <= other.Min.z || Min.z >= other.Max.z);
    }
}

public class CollisionManager : MonoBehaviour
{
    private static CollisionManager instance;

    public static CollisionManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("CollisionManager");
                instance = go.AddComponent<CollisionManager>();
            }

            return instance;
        }
    }

    private readonly Dictionary<int, AABBBounds> colliders =
        new Dictionary<int, AABBBounds>();

    private int nextID;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public int RegisterCollider(
        Vector3 center,
        Vector3 size,
        ColliderType type,
        bool isSolid)
    {
        int id = nextID++;

        colliders[id] = new AABBBounds(
            center,
            size,
            id,
            type,
            isSolid
        );

        return id;
    }

    public void UpdateCollider(
        int id,
        Vector3 center,
        Vector3 size)
    {
        if (colliders.TryGetValue(id, out AABBBounds bounds))
        {
            bounds.UpdateBounds(center, size);
        }
    }

    public void UpdateMatrix(int id, Matrix4x4 matrix)
    {
        if (colliders.TryGetValue(id, out AABBBounds bounds))
        {
            bounds.Matrix = matrix;
        }
    }

    public void RemoveCollider(int id)
    {
        colliders.Remove(id);
    }

    public AABBBounds GetBounds(int id)
    {
        colliders.TryGetValue(id, out AABBBounds bounds);
        return bounds;
    }

    public IEnumerable<AABBBounds> GetAllBounds()
    {
        return colliders.Values;
    }

    public void ClearColliders()
    {
        colliders.Clear();
    }

    public bool CheckCollision(
        int id,
        Vector3 newCenter,
        out List<AABBBounds> collidingBounds)
    {
        collidingBounds = new List<AABBBounds>();

        if (!colliders.TryGetValue(id, out AABBBounds current))
            return false;

        AABBBounds candidate = new AABBBounds(
            newCenter,
            current.Size,
            -1,
            current.Type,
            current.IsSolid
        );

        foreach (var pair in colliders)
        {
            if (pair.Key == id)
                continue;

            AABBBounds other = pair.Value;

            if (!other.IsSolid)
                continue;

            if (candidate.Intersects(other))
            {
                collidingBounds.Add(other);
            }
        }

        return collidingBounds.Count > 0;
    }

    public bool GetOverlaps(
        int id,
        Vector3 newCenter,
        out List<AABBBounds> overlappingBounds)
    {
        overlappingBounds = new List<AABBBounds>();

        if (!colliders.TryGetValue(id, out AABBBounds current))
            return false;

        AABBBounds candidate = new AABBBounds(
            newCenter,
            current.Size,
            -1,
            current.Type,
            current.IsSolid
        );

        foreach (var pair in colliders)
        {
            if (pair.Key == id)
                continue;

            if (candidate.Intersects(pair.Value))
            {
                overlappingBounds.Add(pair.Value);
            }
        }

        return overlappingBounds.Count > 0;
    }
}
