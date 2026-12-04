
using System.Collections.Generic;
using UnityEngine;

public class PlayerController
{
    public Vector3 Position => position;

    public float FacingDirection { get; private set; } = 1f;

    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;

    private readonly float speed;
    private readonly float gravity;

    private readonly float jumpForce = 8f;
    private readonly float risingGravityMultiplier = 1f;
    private readonly float fallingGravityMultiplier = 0.5f;
    private readonly float airMovementMultiplier = 0.5f;

    private readonly float groundCheckDistance = 0.05f;
    private readonly float collisionTolerance = 0.001f;

    private const float MaxCollisionStep = 0.1f;

    private Vector3 position;
    private Vector3 velocity;

    private bool isGrounded;

    public PlayerController(
        BoxWorld world,
        PlayerCameraFollow cameraFollow,
        Vector3 startPosition,
        float speed,
        float gravity)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;

        position = startPosition;
        this.speed = speed;
        this.gravity = gravity;
    }

    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0f || world == null ||
            GoalManager.Instance?.IsGameWon == true)
            return;

        ObstacleManager.Instance?.BeginPlayerTick();

        UpdateGroundedState();
        HandleJump();
        ApplyGravity(deltaTime);

        MoveHorizontal(deltaTime);

        if (GoalManager.Instance?.IsGameWon != true)
            MoveVertical(deltaTime);

        GoalManager.Instance?.CheckPlayerCollision(position);

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);

        ObstacleManager.Instance?.EndPlayerTick();
    }

    public void Respawn(Vector3 spawnPosition)
    {
        position = spawnPosition;

        velocity = Vector3.zero;
        isGrounded = false;

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }
    private void HandleJump()
    {
        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            velocity.y = jumpForce;
            isGrounded = false;
        }
    }

    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            velocity.y = 0f;
            return;
        }

        float multiplier = velocity.y > 0f
            ? risingGravityMultiplier
            : fallingGravityMultiplier;

        velocity.y -= gravity * multiplier * deltaTime;
    }

    private void MoveHorizontal(float deltaTime)
    {
        float input = 0f;

        if (Input.GetKey(KeyCode.A))
            input--;

        if (Input.GetKey(KeyCode.D))
            input++;

        if (input == 0f)
            return;

        FacingDirection = Mathf.Sign(input);

        float currentSpeed = isGrounded
            ? speed
            : speed * airMovementMultiplier;

        float displacement = input * currentSpeed * deltaTime;

        int steps = Mathf.Max(
            1,
            Mathf.CeilToInt(
                Mathf.Abs(displacement) / MaxCollisionStep
            )
        );

        float stepDistance = displacement / steps;

        for (int i = 0; i < steps; i++)
        {
            Vector3 target = position;
            target.x += stepDistance;

            if (CollisionManager.Instance.CheckCollision(
                world.PlayerId,
                target,
                out List<AABBBounds> collisions))
            {
                ObstacleManager.Instance?.HandlePlayerCollision(collisions);
                break;
            }

            position.x = target.x;

            if (GoalManager.Instance?.CheckPlayerCollision(position) == true)
                return;
        }
    }

    private void UpdateGroundedState()
    {
        if (!isGrounded)
            return;

        Vector3 checkPosition = position;
        checkPosition.y -= groundCheckDistance;

        bool hasGround = CollisionManager.Instance.CheckCollision(
            world.PlayerId,
            checkPosition,
            out _
        );

        if (!hasGround)
            isGrounded = false;
    }

    private void MoveVertical(float deltaTime)
    {
        if (isGrounded && velocity.y <= 0f)
        {
            velocity.y = 0f;
            return;
        }

        float displacement = velocity.y * deltaTime;

        if (Mathf.Approximately(displacement, 0f))
            return;

        int steps = Mathf.Max(
            1,
            Mathf.CeilToInt(
                Mathf.Abs(displacement) / MaxCollisionStep
            )
        );

        float stepDistance = displacement / steps;

        for (int i = 0; i < steps; i++)
        {
            Vector3 target = position;
            target.y += stepDistance;

            bool blocked = CollisionManager.Instance.CheckCollision(
                world.PlayerId,
                target,
                out List<AABBBounds> collisions
            );

            if (!blocked)
            {
                position.y = target.y;

                if (GoalManager.Instance?.CheckPlayerCollision(position) == true)
                    return;

                continue;
            }

            ObstacleManager.Instance?.HandlePlayerCollision(collisions);

            AABBBounds playerBounds =
                CollisionManager.Instance.GetBounds(world.PlayerId);

            if (playerBounds == null)
            {
                velocity.y = 0f;
                return;
            }

            float halfHeight = playerBounds.Extents.y;

            if (velocity.y < 0f)
            {
                LandOnSurface(
                    collisions,
                    halfHeight,
                    target.y
                );
            }
            else
            {
                HitCeiling(
                    collisions,
                    halfHeight,
                    target.y
                );
            }

            velocity.y = 0f;
            return;
        }
    }

    private void LandOnSurface(
        List<AABBBounds> collisions,
        float playerHalfHeight,
        float targetY)
    {
        float currentBottom = position.y - playerHalfHeight;
        float targetBottom = targetY - playerHalfHeight;

        float highestSurface = float.NegativeInfinity;

        foreach (AABBBounds other in collisions)
        {
            bool crossedSurface =
                currentBottom >= other.Max.y - collisionTolerance &&
                targetBottom <= other.Max.y + collisionTolerance;

            if (crossedSurface)
            {
                highestSurface = Mathf.Max(
                    highestSurface,
                    other.Max.y
                );
            }
        }

        if (!float.IsNegativeInfinity(highestSurface))
        {
            position.y = highestSurface + playerHalfHeight;
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }

    private void HitCeiling(
        List<AABBBounds> collisions,
        float playerHalfHeight,
        float targetY)
    {
        float currentTop = position.y + playerHalfHeight;
        float targetTop = targetY + playerHalfHeight;

        float lowestSurface = float.PositiveInfinity;

        foreach (AABBBounds other in collisions)
        {
            bool crossedSurface =
                currentTop <= other.Min.y + collisionTolerance &&
                targetTop >= other.Min.y - collisionTolerance;

            if (crossedSurface)
            {
                lowestSurface = Mathf.Min(
                    lowestSurface,
                    other.Min.y
                );
            }
        }

        if (!float.IsPositiveInfinity(lowestSurface))
        {
            position.y = lowestSurface - playerHalfHeight;
        }

        isGrounded = false;
    }
}
