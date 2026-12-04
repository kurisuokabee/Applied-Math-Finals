
using UnityEngine;

public static class CubeMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        Mesh mesh = new Mesh
        {
            name = "Procedural Cube"
        };

        float x = width * 0.5f;
        float y = height * 0.5f;
        float z = depth * 0.5f;

        Vector3[] vertices =
        {
            // Front
            new Vector3(-x, -y, -z),
            new Vector3( x, -y, -z),
            new Vector3( x,  y, -z),
            new Vector3(-x,  y, -z),

            // Back
            new Vector3( x, -y, z),
            new Vector3(-x, -y, z),
            new Vector3(-x,  y, z),
            new Vector3( x,  y, z),

            // Left
            new Vector3(-x, -y, z),
            new Vector3(-x, -y, -z),
            new Vector3(-x,  y, -z),
            new Vector3(-x,  y, z),

            // Right
            new Vector3(x, -y, -z),
            new Vector3(x, -y, z),
            new Vector3(x, y, z),
            new Vector3(x, y, -z),

            // Top
            new Vector3(-x, y, -z),
            new Vector3(x, y, -z),
            new Vector3(x, y, z),
            new Vector3(-x, y, z),

            // Bottom
            new Vector3(-x, -y, z),
            new Vector3(x, -y, z),
            new Vector3(x, -y, -z),
            new Vector3(-x, -y, -z)
        };

        int[] triangles = new int[36];

        for (int face = 0; face < 6; face++)
        {
            int vertexIndex = face * 4;
            int triangleIndex = face * 6;

            // Reverse winding so normals face outward.
            triangles[triangleIndex] = vertexIndex;
            triangles[triangleIndex + 1] = vertexIndex + 2;
            triangles[triangleIndex + 2] = vertexIndex + 1;

            triangles[triangleIndex + 3] = vertexIndex;
            triangles[triangleIndex + 4] = vertexIndex + 3;
            triangles[triangleIndex + 5] = vertexIndex + 2;
        }

        Vector2[] uvs = new Vector2[24];

        Vector2[] faceUVs =
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };

        for (int face = 0; face < 6; face++)
        {
            for (int i = 0; i < 4; i++)
            {
                uvs[face * 4 + i] = faceUVs[i];
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }
}
