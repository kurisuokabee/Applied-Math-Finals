
using System.Collections.Generic;
using UnityEngine;

public class InstancedBoxRenderer
{
    private const int MaxBatchSize = 1023;

    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Camera targetCamera;
    private readonly float maximumViewDistance;

    private readonly Matrix4x4[] batch =
        new Matrix4x4[MaxBatchSize];

    private readonly Vector4[] batchColors =
        new Vector4[MaxBatchSize];

    private readonly List<Matrix4x4> visibleMatrices =
        new List<Matrix4x4>();

    private readonly List<Vector4> visibleColors =
        new List<Vector4>();

    private readonly MaterialPropertyBlock propertyBlock =
        new MaterialPropertyBlock();

    private Plane[] cameraPlanes;

    public InstancedBoxRenderer(
        Mesh mesh,
        Material material,
        Camera camera = null,
        float maximumViewDistance = 100f)
    {
        this.mesh = mesh;
        this.material = material;
        targetCamera = camera != null ? camera : Camera.main;

        this.maximumViewDistance =
            Mathf.Max(0f, maximumViewDistance);
    }

    public void Render(
        List<Matrix4x4> matrices,
        List<Vector4> colors)
    {
        if (matrices == null || colors == null ||
            matrices.Count == 0 || matrices.Count != colors.Count)
            return;

        if (mesh == null || material == null)
            return;

        visibleMatrices.Clear();
        visibleColors.Clear();

        if (targetCamera != null)
        {
            cameraPlanes = GeometryUtility.CalculateFrustumPlanes(
                targetCamera
            );
        }

        for (int i = 0; i < matrices.Count; i++)
        {
            Matrix4x4 matrix = matrices[i];

            if (IsInsideCameraRange(matrix))
            {
                visibleMatrices.Add(matrix);
            }
            else
            {
                visibleMatrices.Add(
                    Matrix4x4.TRS(
                        matrix.GetPosition(),
                        matrix.rotation,
                        Vector3.zero
                    )
                );
            }

            visibleColors.Add(colors[i]);
        }

        RenderBatches();
    }

    private bool IsInsideCameraRange(Matrix4x4 matrix)
    {
        if (targetCamera == null)
            return true;

        Vector3 position = matrix.GetPosition();

        float distance = Vector3.Distance(
            position,
            targetCamera.transform.position
        );

        if (distance > maximumViewDistance)
            return false;

        Bounds bounds = TransformBounds(
            mesh.bounds,
            matrix
        );

        return GeometryUtility.TestPlanesAABB(
            cameraPlanes,
            bounds
        );
    }

    private Bounds TransformBounds(
        Bounds localBounds,
        Matrix4x4 matrix)
    {
        Vector3 center = matrix.MultiplyPoint3x4(
            localBounds.center
        );

        Vector3 extents = localBounds.extents;

        Vector3 axisX = matrix.MultiplyVector(
            new Vector3(extents.x, 0f, 0f)
        );

        Vector3 axisY = matrix.MultiplyVector(
            new Vector3(0f, extents.y, 0f)
        );

        Vector3 axisZ = matrix.MultiplyVector(
            new Vector3(0f, 0f, extents.z)
        );

        Vector3 worldExtents = new Vector3(
            Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
            Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
            Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z)
        );

        return new Bounds(center, worldExtents * 2f);
    }

    private void RenderBatches()
    {
        for (int i = 0; i < visibleMatrices.Count; i += MaxBatchSize)
        {
            int count = Mathf.Min(
                MaxBatchSize,
                visibleMatrices.Count - i
            );

            for (int j = 0; j < count; j++)
            {
                batch[j] = visibleMatrices[i + j];
                batchColors[j] = visibleColors[i + j];
            }

            propertyBlock.Clear();

            propertyBlock.SetVectorArray("_BaseColor", batchColors);

            Graphics.DrawMeshInstanced(
                mesh,
                0,
                material,
                batch,
                count,
                propertyBlock
            );
        }
    }
}
