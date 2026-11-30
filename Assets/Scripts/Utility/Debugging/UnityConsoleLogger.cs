using System;
using System.Collections.Generic;
using UnityEngine;
using Fire_Pixel.Utility;

[Flags]
public enum ShowMessagesType
{
    None = 0,
    Log = 1 << 0,
    Warning = 1 << 1,
    Error = 1 << 2,
    Assert = 1 << 3,
    Exception = 1 << 4,
}

public class UnityConsoleLogger : UpdateMonoBehaviour
{
    [SerializeField] private ShowMessagesType _showMessages = ShowMessagesType.Error | ShowMessagesType.Assert | ShowMessagesType.Exception;

    private readonly Queue<(string message, LogType type)> _pendingLogs = new();
    private readonly object _logLock = new();

    protected override void OnEnable()
    {
        base.OnEnable();
        Application.logMessageReceivedThreaded += OnUnityLog;
    }
    protected override void OnDisable()
    {
        base.OnDisable();
        Application.logMessageReceivedThreaded -= OnUnityLog;
    }
    private void OnDestroy()
    {
        Application.logMessageReceivedThreaded -= OnUnityLog;
    }

    private void OnUnityLog(string condition, string stackTrace, LogType type)
    {
        if (!ShouldShow(type))
            return;

        string message = type == LogType.Exception ? $"{condition}\n{stackTrace}" : condition;

        lock (_logLock)
            _pendingLogs.Enqueue((message, type));
    }

    private bool ShouldShow(LogType type)
    {
        ShowMessagesType flag = type switch
        {
            LogType.Log => ShowMessagesType.Log,
            LogType.Warning => ShowMessagesType.Warning,
            LogType.Error => ShowMessagesType.Error,
            LogType.Assert => ShowMessagesType.Assert,
            LogType.Exception => ShowMessagesType.Exception,
            _ => ShowMessagesType.None
        };

        return (_showMessages & flag) != 0;
    }

    protected override void OnUpdate()
    {
        lock (_logLock)
        {
            while (_pendingLogs.Count > 0)
            {
                var (message, type) = _pendingLogs.Dequeue();

                Color color = type switch
                {
                    LogType.Warning => Color.yellow,
                    LogType.Error or LogType.Assert or LogType.Exception => Color.red,
                    _ => Color.white
                };

                DebugConsole.Log(message, color);
            }
        }
    }
}