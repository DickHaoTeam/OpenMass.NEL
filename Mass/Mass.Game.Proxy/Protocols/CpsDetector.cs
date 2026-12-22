using System;
using System.Collections.Generic;

namespace Mass.Game.Proxy.Protocols;

public class CpsDetector
{
    private readonly Queue<long> _leftClicks = new();
    private readonly object _lock = new();

    private readonly Queue<long> _rightClicks = new();

    private double _lastLeftCps;

    private double _lastRightCps;

    public event Action<double, double>? OnCpsChange;

    public void LeftClick()
    {
        lock (_lock)
        {
            _leftClicks.Enqueue(Environment.TickCount64);
        }
    }

    public void RightClick()
    {
        lock (_lock)
        {
            _rightClicks.Enqueue(Environment.TickCount64);
        }
    }

    public void OnTick()
    {
        lock (_lock)
        {
            var num = Environment.TickCount64 - 1000;
            while (_leftClicks.Count > 0 && _leftClicks.Peek() < num) _leftClicks.Dequeue();
            while (_rightClicks.Count > 0 && _rightClicks.Peek() < num) _rightClicks.Dequeue();
            double num2 = _leftClicks.Count;
            double num3 = _rightClicks.Count;
            if (Math.Abs(num2 - _lastLeftCps) > 0.01 || Math.Abs(num3 - _lastRightCps) > 0.01)
            {
                _lastLeftCps = num2;
                _lastRightCps = num3;
                OnCpsChange?.Invoke(num2, num3);
            }
        }
    }
}
