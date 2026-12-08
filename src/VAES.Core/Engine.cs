using System.Diagnostics;
using System.Numerics;
using Raylib_cs;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Systems;
using Transform = VAES.Core.Components.Transform;

namespace VAES.Core;

public class Engine
{
    private bool _isRunning;
    
    private Camera3D _camera;
    private readonly Vector3 _cameraOffset = new Vector3(10, 10, 10);
    private bool _freeCamera;

    private readonly World _world = new();
    private Entity _player = null!;
    private Entity _obstacle = null!;
    private Entity _vincenzo = null!;
    
    private readonly MovementSystem _movementSystem = new();
    private readonly RenderingSystem _renderingSystem = new();
    private readonly PatrolSystem _patrolSystem = new();
    private readonly PhysicsSystem _physicsSystem = new();
    private readonly CollisionSystem _collisionSystem = new();
    
    private Vector3 _direction;
    private Vector3 _normalizedDirection;
    private readonly float _speed = 5.0f;
    
    private long _iterations;
    private long _simulationTicks;
    private double _elapsedTime;
    private double _simulatedTime;
    
    private const double FixedDeltaTime = 1.0 / 60.0; //simulation time per ticks in seconds
    private const int MaxSimulationSteps = 5;
    private const double MaxAccumulatedTime = 0.25;
    public void Run()
    {
        Initialize();
        
        Stopwatch stopwatch = Stopwatch.StartNew();
        double previousTime = stopwatch.Elapsed.TotalSeconds;
        double accumulator = 0.0; //time that has not yet been simulated
        
        while (_isRunning)
        {
            _iterations++; // statistics
            int simulationSteps = 0;
            double currentTime = stopwatch.Elapsed.TotalSeconds;
            double deltaTime = currentTime - previousTime; //the time between each interval
            previousTime = currentTime;
            ProcessInput();
            accumulator += deltaTime; //combine all not yet simulated time
            accumulator = Math.Min(accumulator, MaxAccumulatedTime);
            while (accumulator >= FixedDeltaTime && simulationSteps < MaxSimulationSteps) // if the total not yet simulated time is larger or equal
            {
                _simulationTicks++; // statistics
                Update(FixedDeltaTime); //we update our simulation
                accumulator -= FixedDeltaTime; //we subtract the simulated time off from the not yet simulated time
                simulationSteps++;
            }
            Render();
        }
        _simulatedTime = _simulationTicks * FixedDeltaTime;
        _elapsedTime = stopwatch.Elapsed.TotalSeconds;
        Shutdown();
    }

    private void Initialize()
    {
        //
        _isRunning = true;
        Console.WriteLine("[VAES] Initializing engine...");
        Raylib.InitWindow(1280, 720, "VAES Engine");
        Raylib.SetTargetFPS(60);
        
        //
        _player = _world.CreateEntity();
        Transform transformPlayer = new Transform() { Scale = new Vector3(2.5f, 5.0f, 2.5f) };
        transformPlayer.Position = new Vector3(0, 2.5f, 10);
        _world.AddComponent(_player, transformPlayer);
        _world.AddComponent(_player, new Velocity());
        _world.AddComponent(_player, new RigidBody() { UseGravity = false, IsStatic = false, Mass = 10000000.0f});
        _world.AddComponent(_player, new BoxCollider() { Size = transformPlayer.Scale });
        _world.AddComponent(_player, new Renderable() { Color = Color.Blue, });
        
        _obstacle = _world.CreateEntity();
        Transform transformObstacle = new Transform() { Scale = new Vector3(2, 2, 2) };
        transformObstacle.Position = new Vector3(0, 10, 0);
        _world.AddComponent(_obstacle, transformObstacle);
        _world.AddComponent(_obstacle, new Velocity() { Linear = new Vector3(0,5,0)});
        _world.AddComponent(_obstacle, new RigidBody() { UseGravity = true, IsStatic = false, Mass = 1});
        _world.AddComponent(_obstacle, new BoxCollider() { Size = new Vector3(2, 2, 2), Material = PhysicsMaterials.Rubber});
        _world.AddComponent(_obstacle, new Renderable());

        _vincenzo = _world.CreateEntity();
        Transform transformVincenzo = new Transform() { Scale = new Vector3(1,1,1)};
        transformVincenzo.Position = new Vector3(-5, 2.5f, 5);
        _world.AddComponent(_vincenzo, new RigidBody() { Mass = 10, IsStatic = false, UseGravity = true});
        _world.AddComponent(_vincenzo, new Velocity() { Linear = new Vector3(5,0,0) });
        _world.AddComponent(_vincenzo, new BoxCollider() { Size = new Vector3(1,1,1), Material = new PhysicsMaterial() { Restitution = 0.0f, Friction = 0.1f }});
        _world.AddComponent(_vincenzo, transformVincenzo);
        _world.AddComponent(_vincenzo, new Renderable() { Color = Color.Pink });
        //
        
        _camera = new Camera3D()
        {
            Position = new Vector3(10, 10, 10), //position of the camera
            FovY = 45.0f, //field of view
            Target = Vector3.Zero, // target of the camera
            Up = Vector3.UnitY, // which direction is up
            Projection = CameraProjection.Perspective
        };
    }

    private void Update(double deltaTime)
    {
        //_patrolSystem.Update(_world);
        _physicsSystem.Update(_world, deltaTime);
        _movementSystem.Update(_world, deltaTime);
        _collisionSystem.Update(_world, deltaTime);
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

    private void ProcessInput()
    {
        if (Raylib.IsKeyDown(KeyboardKey.Right))
        {
            _direction.X = 1;
        }
        else if (Raylib.IsKeyDown(KeyboardKey.Left))
        {
            _direction.X = -1;
        }
        else
        {
            _direction.X = 0;
        }
        
        if (Raylib.IsKeyDown(KeyboardKey.Up))
        {
            _direction.Z = -1;
        }
        else if (Raylib.IsKeyDown(KeyboardKey.Down))
        {
            _direction.Z = 1;

        }
        else
        {
            _direction.Z = 0;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.F1))
        {
            _freeCamera = !_freeCamera;
        }
        
        if (_direction.Length() > 0)
        {
            _normalizedDirection = Vector3.Normalize(_direction);
        }
        else
        {
            _normalizedDirection = Vector3.Zero;
        }
        
        Velocity velocity = _world.GetComponent<Velocity>(_player);
        velocity.Linear = _normalizedDirection * _speed;
        
        if (Raylib.WindowShouldClose())
        {
            Stop();
        }
    }

    private void Render()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        UpdateCamera();
        Raylib.BeginMode3D(_camera);
        Raylib.DrawGrid(20,1.0f);
        _renderingSystem.Render(_world);
        Raylib.EndMode3D();
        Raylib.DrawFPS(10,10);
        Raylib.EndDrawing();
    }

    private void Stop()
    {
        _isRunning = false;
    }

    private void Shutdown()
    {
        Transform transform = _world.GetComponent<Transform>(_player);
        Raylib.CloseWindow();
        Console.WriteLine("[VAES] Shutting down engine...\n");
        Console.WriteLine($"[VAES] Elapsed time: {_elapsedTime:F4}");
        Console.WriteLine($"[VAES] Simulated time: {_simulatedTime:F4}");
        Console.WriteLine($"[VAES] Engine iterations: {_iterations:N0}");
        Console.WriteLine($"[VAES] Simulation ticks: {_simulationTicks:N0}");
        Console.WriteLine($"[VAES] Iterations per second (IPS): {_iterations / _elapsedTime}");
        Console.WriteLine($"[VAES] Ticks per second (TPS): {_simulationTicks / _elapsedTime}");
        Console.WriteLine($"[VAES] Final position: X: {transform.Position.X:F2} Y: {transform.Position.Y:F2} Z: {transform.Position.Z:F2}");
    }
}