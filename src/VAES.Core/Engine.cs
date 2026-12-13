using System.Diagnostics;
using System.Numerics;
using Raylib_cs;
using rlImGui_cs;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Editor;
using VAES.Core.Persistence;
using VAES.Core.Systems;
using Transform = VAES.Core.Components.Transform;

namespace VAES.Core;

public class Engine
{
    private BepuPhysicsSystem _bepuPhysicsSystem = new();
    private readonly CharacterControllerSystem _characterControllerSystem = new();
    private readonly EngineEditor _engineEditor = new();
    private readonly RenderingSystem _renderingSystem = new();
    private readonly NpcSystem _npcSystem = new();
    private readonly MoistureSystem _moistureSystem = new();
    private readonly WaterSystem _waterSystem = new();
    private readonly CombustionSystem _combustionSystem = new();
    private readonly TemperatureSystem _temperatureSystem = new();
    private readonly WorldSerializer _worldSerializer = new();

    private World _world = new();
    private Entity _player = null!;
    private Camera3D _camera;
    private readonly Vector3 _cameraOffset = new(10, 10, 10);
    private bool _freeCamera;
    private bool _isRunning;
    private bool _physicsRebuildRequired;

    private static readonly string SaveDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VAES", "Saves");
    private static readonly string SaveFilePath = Path.Combine(SaveDirectory, "world-.json");

    private const double FixedDeltaTime = 1.0 / 60.0;
    private const int MaxSimulationSteps = 5;
    private const double MaxAccumulatedTime = 0.25;
    private long _iterations;
    private long _simulationTicks;
    private double _elapsedTime;
    private double _simulatedTime;

    public void Run()
    {
        Initialize();
        Stopwatch stopwatch = Stopwatch.StartNew();
        double previousTime = stopwatch.Elapsed.TotalSeconds;
        double accumulator = 0.0;

        try
        {
            while (_isRunning)
            {
                _iterations++;
                double currentTime = stopwatch.Elapsed.TotalSeconds;
                double deltaTime = currentTime - previousTime;
                previousTime = currentTime;

                ProcessInput();
                if (!_isRunning)
                {
                    break;
                }

                if (_engineEditor.IsPaused)
                {
                    _physicsRebuildRequired = true;
                    accumulator = 0.0;
                }
                else if (EnsurePhysicsReady())
                {
                    accumulator = Math.Min(accumulator + deltaTime, MaxAccumulatedTime);
                    int simulationSteps = 0;
                    while (accumulator >= FixedDeltaTime && simulationSteps < MaxSimulationSteps)
                    {
                        Update(FixedDeltaTime);
                        accumulator -= FixedDeltaTime;
                        simulationSteps++;
                        _simulationTicks++;
                    }
                }
                else
                {
                    accumulator = 0.0;
                }

                Render();
                if (_engineEditor.IsPaused)
                {
                    _physicsRebuildRequired = true;  
                }
            }
        }
        finally
        {
            _elapsedTime = stopwatch.Elapsed.TotalSeconds;
            _simulatedTime = _simulationTicks * FixedDeltaTime;
            Shutdown();
        }
    }

    private void Initialize()
    {
        Directory.CreateDirectory(SaveDirectory);
        _isRunning = true;
        Console.WriteLine("[VAES] Initializing engine...");
        Raylib.InitWindow(1280, 720, "VAES Engine");
        Raylib.SetTargetFPS(60);
        rlImGui.Setup(true);
        _camera = new Camera3D
        {
            Position = new Vector3(10, 10, 10),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 45.0f,
            Projection = CameraProjection.Perspective
        };

        CreateGround();
        CreatePlayer();
        CreateEnvironment();
        CreateNpc();
        ValidateWorld(_world);
        _bepuPhysicsSystem.RegisterEntities(_world);
    }

    private void CreateGround()
    {
        Entity ground = _world.CreateEntity();
        _world.AddComponent(ground, new Transform { Position = new Vector3(0, -0.5f, 0), Scale = new Vector3(100, 1, 100) });
        _world.AddComponent(ground, new BoxCollider { Size = new Vector3(100, 1, 100) });
    }

    private void CreatePlayer()
    {
        _player = _world.CreateEntity();
        Vector3 size = new(2.5f, 5.0f, 2.5f);
        _world.AddComponent(_player, new Player());
        _world.AddComponent(_player, new Transform { Position = new Vector3(0, 2.5f, 10), Scale = size });
        _world.AddComponent(_player, new Velocity());
        _world.AddComponent(_player, new RigidBody { Mass = 75.0f, UseGravity = true, LockRotation = true });
        _world.AddComponent(_player, new BoxCollider { Size = size });
        _world.AddComponent(_player, new Renderable { Color = Color.Red });
        _world.AddComponent(_player, new CharacterController { MoveSpeed = 5.0f, JumpSpeed = 5.0f });
        _world.AddComponent(_player, new Temperature { Celsius = 500.0f });
        _world.AddComponent(_player, new Moisture());
        _world.AddComponent(_player, new Combustible());
    }

    private void CreateEnvironment()
    {
        for (int i = 0; i < 4; i++)
        {
            Entity entity = _world.CreateEntity();
            _world.AddComponent(entity, new Transform { Position = new Vector3(i * 2, 0.5f, 5), Scale = Vector3.One });
            _world.AddComponent(entity, new Velocity());
            _world.AddComponent(entity, new RigidBody { IsStatic = true, UseGravity = false, Mass = 1.0f });
            _world.AddComponent(entity, new BoxCollider { Size = Vector3.One, Material = PhysicsMaterials.Rubber });
            _world.AddComponent(entity, new Renderable { Color = i == 0 ? Color.Blue : Color.Green });
            _world.AddComponent(entity, new Moisture());
            _world.AddComponent(entity, new Combustible { IgnitionTemperature = 300.0f, IsBurning = i == 0 });
            _world.AddComponent(entity, new Temperature { Celsius = i == 0 ? 1000.0f : 20.0f });
        }

        Entity waterZone = _world.CreateEntity();
        _world.AddComponent(waterZone, new Transform { Position = new Vector3(0, 0.5f, 0), Scale = new Vector3(5, 1, 5) });
        _world.AddComponent(waterZone, new BoxCollider { Size = new Vector3(5, 1, 5), IsTrigger = true });
        _world.AddComponent(waterZone, new Renderable { Color = new Color(0, 100, 255, 80) });
        _world.AddComponent(waterZone, new Water());

        Entity obstacle = _world.CreateEntity();
        Vector3 obstacleSize = new(3.0f, 3.0f, 1.0f);
        _world.AddComponent(obstacle, new Transform { Position = new Vector3(-3.5f, 1.5f, 3.5f), Scale = obstacleSize });
        _world.AddComponent(obstacle, new BoxCollider { Size = obstacleSize });
        _world.AddComponent(obstacle, new RigidBody { IsStatic = true, UseGravity = false });
        _world.AddComponent(obstacle, new Renderable { Color = Color.Gray });
    }

    private void CreateNpc()
    {
        Entity npc = _world.CreateEntity();
        _world.AddComponent(npc, new Transform { Position = new Vector3(-5, 0.5f, 5), Scale = Vector3.One });
        _world.AddComponent(npc, new Velocity());
        _world.AddComponent(npc, new RigidBody { Mass = 75.0f, UseGravity = true, LockRotation = true });
        _world.AddComponent(npc, new BoxCollider { Size = Vector3.One });
        _world.AddComponent(npc, new Renderable { Color = Color.Purple });
        _world.AddComponent(npc, new Npc { ObstacleAvoidanceEnabled = false });
        _world.AddComponent(npc, new CharacterController { MoveSpeed = 2.0f });
        _world.AddComponent(npc, new Temperature());
        _world.AddComponent(npc, new Moisture());
        _world.AddComponent(npc, new Combustible());
    }

    private void Update(double deltaTime)
    {
        _npcSystem.Update(_world, deltaTime);
        _characterControllerSystem.UpdateMovement(_world, _bepuPhysicsSystem);
        _bepuPhysicsSystem.Update(_world, deltaTime);
        _characterControllerSystem.UpdateGroundedState(_world, _bepuPhysicsSystem);
        _moistureSystem.Update(_world, deltaTime);
        _waterSystem.Update(_world, deltaTime);
        _combustionSystem.Update(_world, deltaTime);
        _temperatureSystem.Update(_world, deltaTime);
    }

    private void ProcessPlayerInput()
    {
        Vector3 direction = Vector3.Zero;
        if (Raylib.IsKeyDown(KeyboardKey.Right))
        {
            direction.X = 1;
        }
        else if (Raylib.IsKeyDown(KeyboardKey.Left))
        {
            direction.X = -1;
        }
        if (Raylib.IsKeyDown(KeyboardKey.Up))
        {
            direction.Z = -1;
        }
        else if (Raylib.IsKeyDown(KeyboardKey.Down))
        {
            direction.Z = 1;
        }

        CharacterController controller = _world.GetComponent<CharacterController>(_player);
        if (direction == Vector3.Zero)
        {
            controller.MoveDirection = Vector3.Zero;
        }
        else
        {
            controller.MoveDirection = Vector3.Normalize(direction);
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            controller.JumpRequested = true;
        }
    }

    private void ClearPlayerInput()
    {
        CharacterController controller = _world.GetComponent<CharacterController>(_player);
        controller.MoveDirection = Vector3.Zero;
        controller.JumpRequested = false;
    }

    private void ProcessInput()
    {
        if (Raylib.WindowShouldClose())
        {
            _isRunning = false;
            return;
        }
        
        if (Raylib.IsKeyPressed(KeyboardKey.F1))
        {
            _freeCamera = !_freeCamera;
        }
        
        if (Raylib.IsKeyPressed(KeyboardKey.F2))
        {
            ClearPlayerInput();
            _engineEditor.Toggle();
            if (_engineEditor.IsPaused)
            {
                _physicsRebuildRequired = true;
            }
        }

        if (_engineEditor.IsEnabled && Raylib.IsKeyPressed(KeyboardKey.F3))
        {
            _engineEditor.TogglePause();
        }
        
        if (Raylib.IsKeyPressed(KeyboardKey.F5))
        {
            SaveWorld();
        }
        if (Raylib.IsKeyPressed(KeyboardKey.F9))
        {
            LoadWorld();
        }
        if (!_engineEditor.IsEnabled)
        {
            ProcessPlayerInput();
        }
    }

    private void UpdateCamera()
    {
        if (_freeCamera)
        {
            Raylib.UpdateCamera(ref _camera, CameraMode.Free);
        }
        else
        {
            Transform transform = _world.GetComponent<Transform>(_player);
            _camera.Target = transform.Position;
            _camera.Position = transform.Position + _cameraOffset;
        }
    }

    private void Render()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        UpdateCamera();
        Raylib.BeginMode3D(_camera);
        _renderingSystem.Render(_world);
        Raylib.DrawGrid(100, 1.0f);
        Raylib.EndMode3D();
        _renderingSystem.RenderText(_world, _camera);
        Raylib.DrawFPS(10, 10);
        CharacterController controller = _world.GetComponent<CharacterController>(_player);
        Raylib.DrawText($"Grounded: {controller.IsGrounded}", 10, 35, 20, controller.IsGrounded ? Color.Green : Color.Red);
        _engineEditor.Render(_world, SaveWorld, LoadWorld);
        Raylib.EndDrawing();
    }

    // it rebuilds after editing, not every tick
    private bool EnsurePhysicsReady()
    {
        if (!_physicsRebuildRequired)
        {
            return true;
        }
        
        try
        {
            ReplacePhysicsWorld(_world);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VAES] Cannot resume physics: {ex.Message}");
            if (!_engineEditor.IsEnabled)
            {
                _engineEditor.Toggle();
            }
            else if (!_engineEditor.IsPaused)
            {
                _engineEditor.TogglePause();
            }
            return false;
        }
    }

    private void ReplacePhysicsWorld(World world)
    {
        Entity player = ValidateWorld(world);
        BepuPhysicsSystem replacement = new();
        try
        {
            replacement.RegisterEntities(world);
        }
        catch
        {
            replacement.Dispose();
            throw;
        }

        BepuPhysicsSystem old = _bepuPhysicsSystem;
        _bepuPhysicsSystem = replacement;
        _world = world;
        _player = player;
        _physicsRebuildRequired = false;
        old.Dispose();
    }

    private void SaveWorld()
    {
        try
        {
            ValidateWorld(_world);
            _worldSerializer.Save(_world, SaveFilePath);
            Console.WriteLine($"[VAES] World saved: {SaveFilePath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VAES] Failed to save world: {ex.Message}");
        }
    }

    private void LoadWorld()
    {
        try
        {
            World loaded = _worldSerializer.Load(SaveFilePath);
            foreach (Entity entity in loaded.GetEntitiesWith<CharacterController>())
            {
                CharacterController controller = loaded.GetComponent<CharacterController>(entity);
                controller.JumpRequested = false;
                controller.IsGrounded = false;
            }
            ReplacePhysicsWorld(loaded);
            ClearPlayerInput();
            _engineEditor.ClearSelection();
            Console.WriteLine("[VAES] World loaded successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VAES] Failed to load world: {ex.Message}");
        }
    }

    private void Shutdown()
    {
        _bepuPhysicsSystem.Dispose();
        rlImGui.Shutdown();
        Raylib.CloseWindow();
        Console.WriteLine("[VAES] Shutting down engine...");
        Console.WriteLine($"[VAES] Elapsed time: {_elapsedTime:F4}");
        Console.WriteLine($"[VAES] Simulated time: {_simulatedTime:F4}");
        Console.WriteLine($"[VAES] Engine iterations: {_iterations:N0}");
        Console.WriteLine($"[VAES] Simulation ticks: {_simulationTicks:N0}");
        if (_elapsedTime > 0)
        {
            Console.WriteLine($"[VAES] Iterations per second (IPS): {_iterations / _elapsedTime}");
            Console.WriteLine($"[VAES] Ticks per second (TPS): {_simulationTicks / _elapsedTime}");
        }
        if (_world.HasComponent<Transform>(_player))
        {
            Vector3 position = _world.GetComponent<Transform>(_player).Position;
            Console.WriteLine($"[VAES] Final position: X: {position.X:F2} Y: {position.Y:F2} Z: {position.Z:F2}");
        }
    }
    
    private static Entity ValidateWorld(World world)
    {
        Entity player = world.GetEntitiesWith<Player>().Single();
        if (!world.HasComponent<CharacterController>(player))
        {
            throw new InvalidDataException("The player requires a CharacterController.");
        }
        
        foreach (Entity entity in world.GetAllEntities())
        {
            bool hasCollider = world.HasComponent<BoxCollider>(entity);
            bool hasBody = world.HasComponent<RigidBody>(entity);
            bool hasTransform = world.HasComponent<Transform>(entity);
            bool hasVelocity = world.HasComponent<Velocity>(entity);
            if (hasTransform)
            {
                Transform transform = world.GetComponent<Transform>(entity);
                if (!IsFinite(transform.Position) || !IsFinite(transform.Rotation) || !IsFinite(transform.Scale))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid transform.");
                }
            }
            if (hasCollider)
            {
                BoxCollider collider = world.GetComponent<BoxCollider>(entity);
                if (!hasTransform || !IsFinite(collider.Size) || !IsFinite(collider.Offset)
                    || collider.Size.X <= 0 || collider.Size.Y <= 0 || collider.Size.Z <= 0)
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid collider or missing transform.");
                }
            }
            if (hasBody)
            {
                RigidBody body = world.GetComponent<RigidBody>(entity);
                if (!hasCollider || !hasTransform ||
                    (!body.IsStatic && (!hasVelocity || !float.IsFinite(body.Mass) || body.Mass <= 0)))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid rigid body or missing components.");
                }
            }
            if (hasVelocity)
            {
                Velocity velocity = world.GetComponent<Velocity>(entity);
                if (!IsFinite(velocity.Linear) || !IsFinite(velocity.Angular))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid velocity.");
                }
            }
            if (world.HasComponent<CharacterController>(entity))
            {
                if (!hasBody || !hasCollider || !hasTransform || !hasVelocity
                    || world.GetComponent<RigidBody>(entity).IsStatic ||
                    world.GetComponent<BoxCollider>(entity).IsTrigger)
                {
                    throw new InvalidDataException($"Entity {entity.Id}: a character requires a dynamic, solid body.");
                }
                
                CharacterController controller = world.GetComponent<CharacterController>(entity);
                if (!float.IsFinite(controller.MoveSpeed) || controller.MoveSpeed < 0
                                                          || !float.IsFinite(controller.JumpSpeed) ||
                                                          controller.JumpSpeed < 0 ||
                                                          !IsFinite(controller.MoveDirection))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid character movement settings.");
                }
            }

            if (world.HasComponent<Water>(entity) && (!hasTransform || !hasCollider))
            {
                throw new InvalidDataException($"Entity {entity.Id}: water requires a transform and collider.");
            }
        }
        return player;
    }

    private static bool IsFinite(Vector3 value)
    {
        return float.IsFinite(value.X) 
               && float.IsFinite(value.Y) 
               && float.IsFinite(value.Z);
    }
}
