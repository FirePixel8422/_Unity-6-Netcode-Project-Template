using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fire_Pixel.Utility
{
#pragma warning disable UDR0002
#pragma warning disable UDR0004

    /// <summary>
    /// Utility class to have optimized easy access to varying callbacks by using a pooled callback system.
    /// Handles callbacks and batches them for every script by an event based register system.
    /// Does not guarantee order!!
    /// </summary>
    public static class CallbackManager
    {
        public static StickyAction PostInitialized;

        private static event Action _onUpdateEvent;
        private static event Action _onLateUpdateEvent;
        private static event Action _onFixedUpdateEvent;
        private static event Action _onNetworkTickEvent;

        private static event Action _onLateDestroyEvent;
        private static event Action _onApplicationQuitEvent;
        private static event Action _onLateApplicationQuitEvent;

        private static bool _networkTickActive;
        private static bool _quitting;


        #region Initialization

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            PostInitialized = new StickyAction();

            _onUpdateEvent = null;
            _onLateUpdateEvent = null;
            _onFixedUpdateEvent = null;
            _onNetworkTickEvent = null;

            _onLateDestroyEvent = null;
            _onApplicationQuitEvent = null;
            _onLateApplicationQuitEvent = null;

            _networkTickActive = false;
            _quitting = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            CallbackRunnerInstance runnerInstance = new GameObject(">>CallbackScheduler<<").AddComponent<CallbackRunnerInstance>();
            runnerInstance.Init();

            GameObject.DontDestroyOnLoad(runnerInstance.gameObject);
            PostInitialized?.Invoke();
        }

        #endregion


        #region Network Tick

        /// <summary>Enables the NGO NetworkTick callback.</summary>
        public static void EnableNetworkTickEvent()
        {
            if (_networkTickActive || NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.NetworkTickSystem.Tick += OnNetworkTick;
            _networkTickActive = true;
        }
        /// <summary>Disables the NGO NetworkTick callback./// </summary>
        public static void DisableNetworkTickEvent()
        {
            if (!_networkTickActive || NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.NetworkTickSystem.Tick -= OnNetworkTick;
            _networkTickActive = false;
        }

        private static void OnNetworkTick()
        {
            _onNetworkTickEvent?.Invoke();
        }

        #endregion


        /// <summary>Register a method to call every frame like Update().</summary>
        public static void RegisterCallback(Action action, CallbackType type)
        {
            switch (type)
            {
                case CallbackType.Update:
                    _onUpdateEvent += action;
                    return;

                case CallbackType.LateUpdate:
                    _onLateUpdateEvent += action;
                    return;

                case CallbackType.FixedUpdate:
                    _onFixedUpdateEvent += action;
                    return;

                case CallbackType.NetworkTick:
                    _onNetworkTickEvent += action;
                    return;

                case CallbackType.LateDestroy:
                    _onLateDestroyEvent += action;
                    return;

                case CallbackType.ApplicationQuit:
                    _onApplicationQuitEvent += action;
                    return;

                case CallbackType.LateApplicationQuit:
                    _onLateApplicationQuitEvent += action;
                    return;

                default:
                    DebugLogger.LogError($"CallbackType {type} doesnt exist. Register failed.");
                    return;
            }
        }

        /// <summary>Unregister a registered method for callback <paramref name="type"/>.</summary>
        public static void UnRegisterCallback(Action action, CallbackType type)
        {
            switch (type)
            {
                case CallbackType.Update:
                    _onUpdateEvent -= action;
                    return;

                case CallbackType.LateUpdate:
                    _onLateUpdateEvent -= action;
                    return;

                case CallbackType.FixedUpdate:
                    _onFixedUpdateEvent -= action;
                    return;

                case CallbackType.NetworkTick:
                    _onNetworkTickEvent -= action;
                    return;

                case CallbackType.LateDestroy:
                    _onLateDestroyEvent -= action;
                    return;

                case CallbackType.ApplicationQuit:
                    _onApplicationQuitEvent -= action;
                    return;

                case CallbackType.LateApplicationQuit:
                    _onLateApplicationQuitEvent -= action;
                    return;

                default:
                    DebugLogger.LogError($"CallbackType {type} doesnt exist. Unregister failed.");
                    return;
            }
        }


        /// <summary>Callback runner instance to invoke the registered callbacks.</summary>
        private class CallbackRunnerInstance : MonoBehaviour
        {
            public void Init()
            {
#if ENABLE_DEBUG_SYSTEMS
                StartCoroutine(UpdateLoopDebug());
#else
                StartCoroutine(UpdateLoop());
#endif
            }

            private IEnumerator UpdateLoop()
            {
                float fixedAccumulator = 0f;
                float fixedDelta = Time.fixedDeltaTime;

                while (true)
                {
                    _onUpdateEvent?.Invoke();

                    fixedAccumulator += Time.deltaTime;
                    while (fixedAccumulator >= fixedDelta)
                    {
                        _onFixedUpdateEvent?.Invoke();
                        fixedAccumulator -= fixedDelta;
                    }

                    _onLateUpdateEvent?.Invoke();
                    _onLateDestroyEvent?.Invoke();

                    _onLateDestroyEvent = null;

                    if (_quitting)
                    {
                        _onLateApplicationQuitEvent?.Invoke();

                        _onLateApplicationQuitEvent = null;
                        StopAllCoroutines();
                        yield break;
                    }

                    yield return null;
                }
            }

#if ENABLE_DEBUG_SYSTEMS
            private IEnumerator UpdateLoopDebug()
            {
                float fixedAccumulator = 0f;
                float fixedDelta = Time.fixedDeltaTime;

                while (true)
                {
                    InvokeSafely(_onUpdateEvent);

                    fixedAccumulator += Time.deltaTime;

                    while (fixedAccumulator >= fixedDelta)
                    {
                        InvokeSafely(_onFixedUpdateEvent);
                        fixedAccumulator -= fixedDelta;
                    }

                    InvokeSafely(_onLateUpdateEvent);
                    InvokeSafely(_onLateDestroyEvent);

                    _onLateDestroyEvent = null;

                    if (_quitting)
                    {
                        InvokeSafely(_onLateApplicationQuitEvent);

                        _onLateApplicationQuitEvent = null;
                        StopAllCoroutines();
                        yield break;
                    }

                    yield return null;
                }
            }

            private static void InvokeSafely(Action callback)
            {
                if (callback == null) return;

                Delegate[] subscribers = callback.GetInvocationList();

                for (int i = 0; i < subscribers.Length; i++)
                {
                    try
                    {
                        ((Action)subscribers[i]).Invoke();
                    }
                    catch (Exception exception)
                    {
                        DebugLogger.LogException(exception);
                    }
                }
            }
#endif

            private void OnApplicationQuit()
            {
#if ENABLE_DEBUG_SYSTEMS
                InvokeSafely(_onApplicationQuitEvent);
#else
                _onApplicationQuitEvent?.Invoke();
#endif

                _quitting = true;
            }

            private void OnDestroy()
            {
                DisableNetworkTickEvent();

                _onUpdateEvent = null;
                _onLateUpdateEvent = null;
                _onFixedUpdateEvent = null;
                _onNetworkTickEvent = null;

                _onLateDestroyEvent = null;
                _onLateApplicationQuitEvent = null;
            }
        }
    }

    public enum CallbackType : byte
    {
        Update,
        LateUpdate,
        FixedUpdate,
        NetworkTick,

        LateDestroy,
        ApplicationQuit,
        LateApplicationQuit,
    }

#pragma warning restore UDR0002
#pragma warning restore UDR0004
}