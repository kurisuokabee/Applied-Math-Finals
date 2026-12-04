
using System.Collections.Generic;
using UnityEngine;

public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    [SerializeField] private Material material;

    [Header("Box Dimensions")]
    [SerializeField] private float width = 1f;
    [SerializeField] private float height = 1f;
    [SerializeField] private float depth = 1f;

    [Header("Player")]
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float gravity = 9.8f;
    [SerializeField] private Vector3 playerStartPosition =
        new Vector3(0f, 10f, 0f);

    [Header("Enemy")]
    [SerializeField] private float enemySpeed = 2f;
    [SerializeField] private float enemyDamage = 20f;
    [SerializeField] private float enemyHealth = 50f;

    [Header("Camera")]
    [SerializeField] private PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    [SerializeField] private float constantZPosition = 0f;
    [SerializeField] private float minX = -50f;
    [SerializeField] private float maxX = 50f;
    [SerializeField] private float minY = -50f;
    [SerializeField] private float maxY = 50f;

    [Header("Ground")]
    [SerializeField] private float groundY = -20f;
    [SerializeField] private float groundWidth = 200f;
    [SerializeField] private float groundHeight = 5f;
    [SerializeField] private float groundDepth = 200f;

    [Header("Course Layout")]
    [SerializeField] private int groundBoxCount = 10;
    [SerializeField] private float goalDistance = 60f;

    [Header("Obstacles")]
    [SerializeField] private Vector3 obstacleScale =
        new Vector3(1.2f, 1.5f, 1f);

    [SerializeField] private float normalObstacleDamage = 20f;

    [Header("Pit Respawn")]
    [SerializeField] private float pitDeathY = -25f;

    [Header("End Goal")]
    [SerializeField] private Vector3 goalScale =
        new Vector3(2f, 3f, 1f);

    private Mesh cubeMesh;
    private Camera mainCamera;

    private BoxWorld world;
    private InstancedBoxRenderer renderer;
    private PlayerController player;

    private ObstacleManager obstacleManager;
    private PowerUpManager powerUpManager;
    private EnemyManager enemyManager;
    private GoalManager goalManager;

    private GroundBoxGenerator groundBoxGenerator;

    private float elapsedGameTime;

    private void Start()
    {
        if (!ValidateSettings())
            return;

        SetupMaterial();
        SetupCamera();
        CreateWorld();
    }

    private void Update()
    {
        if (player == null || world == null || renderer == null)
            return;

        if (GameRestartManager.Instance != null &&
            GameRestartManager.Instance.IsRestarting)
            return;

        float deltaTime = Time.deltaTime;

        if (goalManager == null || !goalManager.IsGameWon)
        {
            elapsedGameTime += deltaTime;
        }

        player.Tick(deltaTime);

        CheckPlayerFall();

        powerUpManager?.Tick(deltaTime);
        enemyManager?.Tick(deltaTime);

        renderer.Render(world.Matrices, world.Colors);
    }

    private bool ValidateSettings()
    {
        if (material == null)
        {
            Debug.LogError(
                "EnhancedMeshGenerator: Assign a material in the Inspector."
            );

            enabled = false;
            return false;
        }

        if (width <= 0f || height <= 0f || depth <= 0f ||
            groundWidth <= 0f || groundHeight <= 0f ||
            groundDepth <= 0f)
        {
            Debug.LogError(
                "EnhancedMeshGenerator: Dimensions must be greater than zero."
            );

            enabled = false;
            return false;
        }

        if (groundBoxCount < 8)
        {
            Debug.LogWarning(
                "EnhancedMeshGenerator: Ground box count must be at least 8."
            );

            groundBoxCount = 10;
        }

        return true;
    }

    private void SetupMaterial()
    {
        if (!material.enableInstancing)
        {
            material.enableInstancing = true;

            Debug.LogWarning(
                "EnhancedMeshGenerator: Enabled GPU Instancing on the material."
            );
        }
    }

    private void SetupCamera()
    {
        mainCamera = Camera.main;

        if (mainCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");

            mainCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";

            mainCamera.transform.position =
                new Vector3(0f, 0f, -15f);

            mainCamera.transform.rotation = Quaternion.identity;
        }

        if (cameraFollow == null)
        {
            cameraFollow =
                mainCamera.GetComponent<PlayerCameraFollow>();

            if (cameraFollow == null)
            {
                cameraFollow =
                    mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }

        cameraFollow.SetPlayerPosition(playerStartPosition);
    }

    private void CreateWorld()
    {
        cubeMesh = CubeMeshBuilder.Build(width, height, depth);

        renderer = new InstancedBoxRenderer(
            cubeMesh,
            material,
            mainCamera,
            100f
        );

        world = new BoxWorld(width, height, depth);

        // Create player collider.
        world.CreatePlayer(playerStartPosition);

        // Create ground and ground boxes.
        float groundTopY = groundY + groundHeight / 2f;

        groundBoxGenerator = new GroundBoxGenerator();

        float courseStartX = playerStartPosition.x - 10f;
        float courseEndX = playerStartPosition.x + goalDistance + 5f;

        float boxStartX = playerStartPosition.x + 8f;
        float boxEndX = playerStartPosition.x + goalDistance - 5f;

        List<GroundBoxGenerator.BoxData> groundBoxes =
            groundBoxGenerator.Generate(
                world,
                groundBoxCount,
                boxStartX,
                boxEndX,
                groundTopY,
                constantZPosition
            );

        groundBoxGenerator.CreateGroundSegments(
            world,
            groundBoxes,
            courseStartX,
            courseEndX,
            groundY,
            groundHeight,
            groundDepth,
            constantZPosition
        );

        // Create player controller.
        player = new PlayerController(
            world,
            cameraFollow,
            playerStartPosition,
            movementSpeed,
            gravity
        );

        // Create managers.
        powerUpManager = new PowerUpManager(
            world.PlayerId,
            player,
            world
        );

        enemyManager = new EnemyManager(world);
        obstacleManager = new ObstacleManager(world);
        goalManager = new GoalManager(world);

        // Spawn repeating course pattern.
        SpawnCoursePattern(groundBoxes, groundTopY);

        // Spawn goal at the end.
        SpawnCourseGoal(groundTopY);
    }

    // Pattern: Hazard -> Power-up -> Enemy.
    private void SpawnCoursePattern(
        List<GroundBoxGenerator.BoxData> boxes,
        float groundTopY)
    {
        if (boxes == null || boxes.Count < 3)
            return;

        List<PowerUpType> powerUpTypes = new List<PowerUpType>
        {
            PowerUpType.Fireball,
            PowerUpType.ExtraLife,
            PowerUpType.Invincibility
        };

        ShuffleList(powerUpTypes);

        int powerUpIndex = 0;

        for (int i = 0; i < boxes.Count - 2; i += 2)
        {
            // 1. Hazard in the first gap.
            int hazardType = Random.Range(0, 3);

            bool isLethal = hazardType == 2;

            SpawnObstacleInGap(
                boxes[i],
                boxes[i + 1],
                groundTopY,
                obstacleScale,
                isLethal
            );

            // 2. Power-up on the next box.
            PowerUpType type =
                powerUpTypes[powerUpIndex % powerUpTypes.Count];

            SpawnPowerUpOnBox(
                boxes[i + 1],
                type
            );

            powerUpIndex++;

            // 3. Enemy in the next gap.
            SpawnEnemyInGap(
                boxes[i + 1],
                boxes[i + 2],
                groundTopY
            );
        }
    }

    private void SpawnPowerUpOnBox(
        GroundBoxGenerator.BoxData box,
        PowerUpType type)
    {
        Vector3 position = new Vector3(
            box.Position.x,
            box.Top + 0.75f,
            constantZPosition
        );

        powerUpManager.SpawnPowerUp(position, type);
    }

    private void SpawnObstacleInGap(
        GroundBoxGenerator.BoxData leftBox,
        GroundBoxGenerator.BoxData rightBox,
        float groundTopY,
        Vector3 scale,
        bool isLethal)
    {
        float gapCenter =
            (leftBox.Right + rightBox.Left) / 2f;

        float gapWidth =
            rightBox.Left - leftBox.Right;

        if (gapWidth < scale.x + 0.2f)
            return;

        Vector3 position = new Vector3(
            gapCenter,
            groundTopY + scale.y / 2f,
            constantZPosition
        );

        obstacleManager.SpawnObstacle(
            position,
            scale,
            isLethal,
            normalObstacleDamage
        );
    }

    private void SpawnEnemyInGap(
        GroundBoxGenerator.BoxData leftBox,
        GroundBoxGenerator.BoxData rightBox,
        float groundTopY)
    {
        float gapCenter =
            (leftBox.Right + rightBox.Left) / 2f;

        float gapWidth =
            rightBox.Left - leftBox.Right;

        float patrolDistance = Mathf.Max(
            0.25f,
            gapWidth / 2f - 0.6f
        );

        Vector3 position = new Vector3(
            gapCenter,
            groundTopY + 0.5f,
            constantZPosition
        );

        enemyManager.SpawnEnemy(
            position,
            Vector3.one,
            gapCenter - patrolDistance,
            gapCenter + patrolDistance,
            enemySpeed,
            enemyDamage,
            enemyHealth
        );
    }

    private void SpawnCourseGoal(float groundTopY)
    {
        Vector3 goalPosition = new Vector3(
            playerStartPosition.x + goalDistance,
            groundTopY + goalScale.y / 2f,
            constantZPosition
        );

        goalManager.SpawnGoal(
            goalPosition,
            goalScale
        );
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            T temp = list[i];

            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }


    private void CheckPlayerFall()
    {
        if (player == null)
            return;

        if (player.Position.y >= pitDeathY)
            return;

        PlayerHealth health = PlayerHealth.Instance;

        if (health == null || !health.IsAlive)
            return;

        health.LoseLife();

        if (health.IsAlive)
        {
            player.Respawn(playerStartPosition);
        }
    }

    private void OnDestroy()
    {
        powerUpManager?.Clear();
        powerUpManager = null;

        enemyManager?.Clear();
        enemyManager = null;

        obstacleManager?.Clear();
        obstacleManager = null;

        goalManager?.Clear();
        goalManager = null;

        if (world != null)
        {
            world.Dispose();
            world = null;
        }

        if (cubeMesh != null)
        {
            Destroy(cubeMesh);
            cubeMesh = null;
        }
    }

    private void OnGUI()
    {
        GUI.skin.label.fontSize = 24;

        int totalSeconds = Mathf.FloorToInt(elapsedGameTime);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        GUI.Label(
            new Rect(15f, 120f, 250f, 25f),
            $"Time: {minutes:00}:{seconds:00}"
        );

        if (PlayerHealth.Instance != null)
        {
            GUI.Label(
                new Rect(15f, 45f, 350f, 25f),
                $"Health: {PlayerHealth.Instance.CurrentHealth:0}/{PlayerHealth.Instance.MaxHealth:0}"
            );

            GUI.Label(
                new Rect(15f, 70f, 250f, 25f),
                $"Lives: {PlayerHealth.Instance.CurrentLives}"
            );
        }

        if (powerUpManager != null &&
            powerUpManager.IsInvincible)
        {
            GUI.Label(
                new Rect(15f, 95f, 300f, 25f),
                $"INVINCIBLE: {powerUpManager.InvincibilityTimeRemaining:0.0}s"
            );
        }

        if (goalManager != null && goalManager.IsGameWon)
        {
            GUIStyle winStyle = new GUIStyle(GUI.skin.label);

            winStyle.fontSize = 36;
            winStyle.fontStyle = FontStyle.Bold;
            winStyle.alignment = TextAnchor.MiddleCenter;
            winStyle.normal.textColor = Color.yellow;

            GUI.Label(
                new Rect(
                    0f,
                    Screen.height * 0.4f,
                    Screen.width,
                    60f
                ),
                "YOU WIN!",
                winStyle
            );
        }

        if (powerUpManager != null &&
            powerUpManager.IsFireballActive)
        {
            GUI.Label(
                new Rect(15f, 15f, 300f, 30f),
                $"FIREBALL: {powerUpManager.FireballTimeRemaining:0.0}s"
            );
        }

        // Enemy health displays.
        if (enemyManager == null || mainCamera == null)
            return;

        foreach (Enemy enemy in enemyManager.Enemies)
        {
            if (!enemy.IsActive)
                continue;

            Vector3 worldPosition =
                enemy.Position + Vector3.up * 1.2f;

            Vector3 screenPosition =
                mainCamera.WorldToScreenPoint(worldPosition);

            if (screenPosition.z <= 0f)
                continue;

            float screenY = Screen.height - screenPosition.y;

            Rect labelRect = new Rect(
                screenPosition.x - 40f,
                screenY - 35f,
                80f,
                30f
            );

            GUI.Label(
                labelRect,
                $"{enemy.CurrentHealth:0}/{enemy.MaxHealth:0}"
            );
        }
    }
}
