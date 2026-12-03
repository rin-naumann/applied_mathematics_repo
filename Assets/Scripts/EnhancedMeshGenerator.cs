using UnityEngine;
using UnityEngine.SceneManagement;

// Only job: read Inspector settings, build the pieces (mesh, world, player, renderer),
// and drive them from Start()/Update(). See GameplaySystems_README.md for how they fit together.
public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material material;
    public Material hazardMaterial;
    public Material goalMaterial;
    public Material enemyMaterial;
    public Material fireballMaterial;
    public Material[] pickupMaterials;
    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("UI")]
    public bool showCullStats = false;
    public GameUI ui;

    [Header("Player")]
    public float movementSpeed = 5f;
    public float gravity = 9.8f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    [Tooltip("Player, ground, and random boxes all share this Z so the scene stays on one plane.")]
    public float constantZPosition = 0f;
    public float minX = -50f;
    public float maxX = 50f;
    public float minY = -50f;
    public float maxY = 50f;

    [Header("Ground")]
    public float groundY = -20f;
    public float groundWidth = 200f;
    public float groundDepth = 200f;

    private BoxWorld world;
    private readonly ViewCuller culler = new ViewCuller();
    private PlayerController player;
    private InstancedBoxRenderer boxRenderer, hazardRenderer, goalRenderer, enemyRenderer, fireballRenderer;
    private InstancedBoxRenderer[] pickupRenderers;
    private float elapsedTime;

    void Start()
    {
        CollisionManager.Instance.Clear();
        SetupCamera();

        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        boxRenderer = new InstancedBoxRenderer(mesh, material);
        hazardRenderer = new InstancedBoxRenderer(mesh, hazardMaterial);
        goalRenderer = new InstancedBoxRenderer(mesh, goalMaterial);
        enemyRenderer = new InstancedBoxRenderer(mesh, enemyMaterial);
        
        Mesh sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        fireballRenderer = new InstancedBoxRenderer(sphereMesh, fireballMaterial);

        pickupRenderers = new InstancedBoxRenderer[pickupMaterials.Length];
        for (int i = 0; i < pickupMaterials.Length; i++)
        {
            pickupRenderers[i] = new InstancedBoxRenderer(mesh, pickupMaterials[i]);
        }

        world = new BoxWorld(width, height, depth);

        Vector3 playerStart = new Vector3(0, 10, constantZPosition);
        world.CreatePlayer(playerStart);
        world.CreateGround(new Vector3(0, groundY, constantZPosition), groundWidth, groundDepth);
        world.BuildLevel();
        world.SpawnRandomBoxes(instanceCount - 2, new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);

        player = new PlayerController(world, cameraFollow, playerStart, movementSpeed, gravity);
    }

void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (!player.HasWon && !player.HasLost)
        {
            world.Fireballs.Update(Time.deltaTime, world.Enemies);
            elapsedTime += Time.deltaTime;
            world.Enemies.Update(Time.deltaTime);
        }

        player.Tick(Time.deltaTime);

        if (ui != null) ui.Refresh(elapsedTime, player.Health, player.HasWon, player.HasLost, player.Status);

        culler.BeginFrame();

        boxRenderer.Render(culler.Cull(world.Matrices));
        hazardRenderer.Render(culler.Cull(world.HazardMatrices));
        goalRenderer.Render(culler.Cull(world.GoalMatrices));
        enemyRenderer.Render(culler.Cull(world.Enemies.Matrices));

        for (int i = 0; i < pickupRenderers.Length; i++)
        {
            pickupRenderers[i].Render(culler.Cull(world.Pickups.GetMatrices((PowerupType)i)));
        }

        fireballRenderer.Render(culler.Cull(world.Fireballs.Matrices));

        string stats = showCullStats ? $"\nDrawn: {culler.Visible} / {culler.Total}" : "";
        if (ui != null) ui.Refresh(elapsedTime, player.Health, player.HasWon, player.HasLost, player.Status + stats);
    }

    private void SetupCamera()
    {
        if (cameraFollow != null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }
        else
        {
            // No camera in the scene yet — create one so the sample still runs.
            GameObject cameraObj = new GameObject("PlayerCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cameraFollow = cameraObj.AddComponent<PlayerCameraFollow>();
            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 0, -15);
        cameraFollow.smoothSpeed = 0.1f;
    }

    // Hook this up to a button to test spawning more boxes at runtime.
    public void AddRandomBox()
    {
        world.AddRandomBox(new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);
    }
}
