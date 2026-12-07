using System.Globalization;

namespace VAES.Core;

public class Engine
{
    private bool _isRunning;
    public void Run()
    {
        Initialize();
        while (_isRunning)
        {
            Update();
        }
        Shutdown();
    }

    private void Initialize()
    {
        _isRunning = true;
        Console.WriteLine("[VAES] Initializing engine...");
    }

    private void Update()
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
        Console.WriteLine("[VAES] Shutting down engine...");
    }
}