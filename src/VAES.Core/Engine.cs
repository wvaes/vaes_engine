using System.Diagnostics;

namespace VAES.Core;

public class Engine
{
    private bool _isRunning;
    private double _position;
    private readonly double _speed = 5.0;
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
            Thread.Sleep(1);
        }
        _simulatedTime = _simulationTicks * FixedDeltaTime;
        _elapsedTime = stopwatch.Elapsed.TotalSeconds;
        Shutdown();
    }

    private void Initialize()
    {
        _isRunning = true;
        Console.WriteLine("[VAES] Initializing engine...");
    }

    private void Update(double deltaTime)
    {
        _position += _speed * deltaTime;
    }

    private void ProcessInput()
    {
        if (Console.KeyAvailable)
        {
            ConsoleKeyInfo keyInfo = Console.ReadKey(true);
            Console.WriteLine($"Pressed key: {keyInfo.Key}");
            if (keyInfo.Key == ConsoleKey.Q)
            {
                Stop();
            }
        }
    }

    private void Stop()
    {
        _isRunning = false;
    }

    private void Shutdown()
    {
        Console.WriteLine("[VAES] Shutting down engine...\n");
        Console.WriteLine($"[VAES] Elapsed time: {_elapsedTime:F4}");
        Console.WriteLine($"[VAES] Simulated time: {_simulatedTime:F4}");
        Console.WriteLine($"[VAES] Engine iterations: {_iterations:N0}");
        Console.WriteLine($"[VAES] Simulation ticks: {_simulationTicks:N0}");
        Console.WriteLine($"[VAES] Iterations per second (IPS): {_iterations / _elapsedTime}");
        Console.WriteLine($"[VAES] Ticks per second (TPS): {_simulationTicks / _elapsedTime}");
        Console.WriteLine($"[VAES] Final position: {_position:F2}m");
    }
}