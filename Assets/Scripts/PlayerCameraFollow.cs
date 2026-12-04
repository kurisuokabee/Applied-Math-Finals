
using UnityEngine;

public class PlayerCameraFollow : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Vector3 offset =
        new Vector3(0f, 1f, -10f);

    [SerializeField] private float smoothSpeed = 0.125f;

    [Header("Follow Axes")]
    [SerializeField] private bool followX = true;
    [SerializeField] private bool followY = true;
    [SerializeField] private bool followZ = false;

    private Vector3 playerPosition;
    private bool hasPlayerPosition;

    public void SetPlayerPosition(Vector3 position)
    {
        playerPosition = position;
        hasPlayerPosition = true;
    }

    private void LateUpdate()
    {
        if (!hasPlayerPosition)
            return;

        Vector3 targetPosition = transform.position;

        if (followX)
            targetPosition.x = playerPosition.x + offset.x;

        if (followY)
            targetPosition.y = playerPosition.y + offset.y;

        if (followZ)
            targetPosition.z = playerPosition.z + offset.z;

        float smoothing = 1f - Mathf.Exp(
            -smoothSpeed * Time.deltaTime * 60f
        );

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            smoothing
        );
    }
}
