using System;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
using static Fire_Pixel.Utility.ScheduleManager;

namespace Fire_Pixel.Utility
{
    /// <summary>
    /// Provides an efficient way to schedule delayed method invocations.
    /// Supports callbacks with zero or one parameter, executed after a specified delay in seconds.
    /// </summary>
    public static class ScheduleManager
    {
        public static StickyAction PostInitialized;

        private static ExposedList<ScheduleQueueBase> _queues;
        private static ScheduleConfig _scheduleConfig;

        private const string POOL_CONFIGS_KEY = "ScheduleConfig";
        private const bool ENABLE_DEBUG = true;


        #region Initialization

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            PostInitialized = new StickyAction();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (!SaveData.TryGet(POOL_CONFIGS_KEY, out _scheduleConfig))
            {
                _scheduleConfig = new ScheduleConfig(0);
            }

            int typeCount = _scheduleConfig.TypeAllocations.Count;
            _queues?.Clear();
            _queues = new ExposedList<ScheduleQueueBase>(typeCount);

            for (int i = 0; i < typeCount; i++)
            {
                TypeAllocation allocation = _scheduleConfig.TypeAllocations[i];
                Type type = Type.GetType(allocation.TypeName);

                if (string.IsNullOrEmpty(allocation.TypeName))
                {
                    CreatePool(allocation.Capacity);
                    continue;
                }

                if (type == null) continue;

                typeof(ScheduleManager)
                    .GetMethod(nameof(CreateTypedPool), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, null, new[] { typeof(int) }, null)
                    .MakeGenericMethod(type)
                    .Invoke(null, new object[] { allocation.Capacity });
            }

            CallbackManager.PostInitialized += RegisterToCallbackScheduler;
        }
        private static void RegisterToCallbackScheduler()
        {
            CallbackManager.UnRegisterCallback(Update, CallbackType.Update);
            CallbackManager.RegisterCallback(Update, CallbackType.Update);

            PostInitialized?.Invoke();
        }

        #endregion


        private static ScheduleQueue CreatePool(int capacity)
        {
            ScheduleQueue queue = new ScheduleQueue(capacity);
            _queues.Add(queue);
            return queue;
        }
        private static ScheduleQueue<T> CreateTypedPool<T>(int capacity)
        {
            ScheduleQueue<T> queue = new ScheduleQueue<T>(capacity);
            _queues.Add(queue);
            return queue;
        }

        public static void Update()
        {
            float time = Time.time;
            for (int i = 0; i < _queues.Count; i++)
            {
                _queues[i].Update(time);
            }
        }


        #region Schedule/Cancel Callbacks

        /// <summary>
        /// Schedules a callback stored with <paramref name="groupId"/>.
        /// </summary>
        /// <returns>The created and scheduled <see cref="CallbackEntryBase"/>.</returns>
        public static CallbackEntryBase Schedule(Action callback, float delay, int groupId = 0)
        {
            if (!ScheduleQueue.TryGetInstance(out ScheduleQueue queue))
            {
                queue = CreatePool(1);

                _scheduleConfig.AddTypeConfig(null);
                SaveData.Set(POOL_CONFIGS_KEY, _scheduleConfig);
                _ = SaveData.SaveAsync();
            }
            return queue.Add(callback, Time.time + delay, groupId);
        }
        /// <summary>
        /// Schedules a callback stored with <paramref name="groupId"/>.
        /// </summary>
        /// <returns>The created and scheduled <see cref="CallbackEntryBase"/>.</returns>
        public static CallbackEntryBase Schedule<T>(Action<T> callback, T param, float delay, int groupId = 0)
        {
            if (!ScheduleQueue<T>.TryGetInstance(out ScheduleQueue<T> queue))
            {
                queue = CreateTypedPool<T>(1);

                _scheduleConfig.AddTypeConfig(typeof(T));
                SaveData.Set(POOL_CONFIGS_KEY, _scheduleConfig);
                _ = SaveData.SaveAsync();
            }
            return queue.Add(callback, param, Time.time + delay, groupId);
        }

        /// <summary>Cancels all scheduled tasks with <paramref name="groupId"/>.</summary>
        public static void CancelAllSchedulesInGroup(int groupId)
        {
            for (int i = 0; i < _queues.Count; i++)
            {
                _queues[i].RemoveAllInGroup(groupId);
            }
        }

        #endregion


        #region Extension Methods (MB)

        /// <summary>
        /// Schedule function <paramref name="callback"/> to execute after <paramref name="delay"/> seconds. Schedules a Callback on <see cref="ScheduleManager"/> with groupId: <see cref="MonoBehaviour"/>.InstanceID.
        /// </summary>
        /// <returns>The created and scheduled <see cref="CallbackEntryBase"/>.</returns>
        public static CallbackEntryBase Schedule(this MonoBehaviour mb, Action callback, float delay)
        {
            return Schedule(callback, delay, mb.GetInstanceID());
        }

        /// <summary>
        /// Schedule function <paramref name="callback"/> to execute after <paramref name="delay"/> seconds. Schedules a Callback on <see cref="ScheduleManager"/> with groupId: <see cref="MonoBehaviour"/>.InstanceID.
        /// </summary>
        /// <returns>The created and scheduled <see cref="CallbackEntryBase"/>.</returns>
        public static CallbackEntryBase Schedule<T>(this MonoBehaviour mb, Action<T> callback, T param, float delay)
        {
            return Schedule(callback, param, delay, mb.GetInstanceID());
        }

        /// <summary>
        /// Cancel all scheduled <see cref="CallbackEntryBase"/>'s on <see cref="ScheduleManager"/> with groupId: <see cref="MonoBehaviour"/>.InstanceID.
        /// </summary>
        public static void CancelAllSchedules(this MonoBehaviour mb)
        {
            CancelAllSchedulesInGroup(mb.GetInstanceID());
        }

        #endregion


        #region ScheduleQueues

        public abstract class ScheduleQueueBase
        {
            protected bool _isUpdating;

            public abstract void Update(float time);
            public abstract void RemoveAllInGroup(int groupId);
        }
        public class ScheduleQueue : ScheduleQueueBase
        {
            public static ScheduleQueue Instance { get; private set; }
            public static bool TryGetInstance(out ScheduleQueue queue)
            {
                queue = Instance;
                return Instance != null;
            }

            private CallbackEntry[] _callbackEntries;
            private int _entryCount;

            public ScheduleQueue(int capacity)
            {
                Instance = this;

                _callbackEntries = new CallbackEntry[capacity];
                for (int i = 0; i < capacity; i++)
                {
                    _callbackEntries[i] = new CallbackEntry();
                }
                DebugLogger.Log($"Created new SchedulePool for: 'void (parameterless)', Capacity: '{capacity}'.", ENABLE_DEBUG);
            }

            public CallbackEntryBase Add(Action callback, float invokeTime, int groupId)
            {
                if (_entryCount == _callbackEntries.Length)
                {
                    Resize(math.max(1, _entryCount * 2));
                }
                _callbackEntries[_entryCount].Init(callback, invokeTime, groupId, _entryCount);

                return _callbackEntries[_entryCount++];
            }
            private void Resize(int newCapacity)
            {
                Array.Resize(ref _callbackEntries, newCapacity);
                for (int i = _entryCount; i < newCapacity; i++)
                {
                    _callbackEntries[i] = new CallbackEntry();
                }

                _scheduleConfig.UpdateTypeConfig(null, newCapacity);

                DebugLogger.Log($"Resized SchedulePool for: 'void (parameterless)' to '{newCapacity}'", ScheduleManager.ENABLE_DEBUG);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void RemoveAtSwapBack(int targetId)
            {
                if (targetId < 0 || targetId >= _entryCount)
                {
                    DebugLogger.LogError($"Fatal Error: Index (value='{targetId}') was out of bounds, skipping!");
                    return;
                }
                if (_isUpdating)
                {
                    _callbackEntries[targetId].MarkPendingRemoval();
                    return;
                }

                RemoveAtSwapBackImmediate(targetId);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void RemoveAtSwapBackImmediate(int targetId)
            {
                CallbackEntry removedEntry = _callbackEntries[targetId];
                removedEntry.Clear();

                int lastId = --_entryCount;
                if (targetId != lastId)
                {
                    CallbackEntry lastEntry = _callbackEntries[lastId];
                    _callbackEntries[targetId] = lastEntry;
                    lastEntry.SetId(targetId);
                    _callbackEntries[lastId] = removedEntry;
                }
            }
            public override void RemoveAllInGroup(int groupId)
            {
                for (int i = _entryCount - 1; i >= 0; i--)
                {
                    if (_callbackEntries[i].GroupId != groupId) continue;

                    RemoveAtSwapBack(i);
                }
            }

            public override void Update(float time)
            {
                try
                {
                    _isUpdating = true;
                    for (int i = _entryCount - 1; i >= 0; i--)
                    {
                        CallbackEntry entry = _callbackEntries[i];
                        if (entry.IsPendingRemoval) continue;

                        try
                        {
                            if (entry.TryInvoke(time))
                            {
                                entry.MarkPendingRemoval();
                            }
                        }
                        catch (Exception e)
                        {
                            DebugLogger.LogException(e);
                            entry.MarkPendingRemoval();
                        }
                    }
                }
                catch (Exception e)
                {
                    DebugLogger.LogException(e);
                }
                finally
                {
                    _isUpdating = false;
                    for (int i = _entryCount - 1; i >= 0; i--)
                    {
                        if (!_callbackEntries[i].IsPendingRemoval) continue;

                        RemoveAtSwapBackImmediate(i);
                        i++;
                    }
                }
            }
        }
        public class ScheduleQueue<T> : ScheduleQueueBase
        {
            public static ScheduleQueue<T> Instance { get; private set; }
            public static bool TryGetInstance(out ScheduleQueue<T> queue)
            {
                queue = Instance;
                return Instance != null;
            }

            private CallbackEntry<T>[] _callbackEntries;
            private int _entryCount;

            public ScheduleQueue(int capacity)
            {
                Instance = this;

                _callbackEntries = new CallbackEntry<T>[capacity];
                for (int i = 0; i < capacity; i++)
                {
                    _callbackEntries[i] = new CallbackEntry<T>();
                }
                DebugLogger.Log($"Created new SchedulePool for: '{typeof(T).Name}', Capacity: '{capacity}'.", ENABLE_DEBUG);
            }

            public CallbackEntry<T> Add(Action<T> callback, T param, float invokeTime, int groupId)
            {
                if (_entryCount == _callbackEntries.Length)
                {
                    Resize(math.max(1, _entryCount * 2));
                }
                _callbackEntries[_entryCount].Init(callback, param, invokeTime, groupId, _entryCount);

                return _callbackEntries[_entryCount++];
            }
            private void Resize(int newCapacity)
            {
                Array.Resize(ref _callbackEntries, newCapacity);
                for (int i = _entryCount; i < newCapacity; i++)
                {
                    _callbackEntries[i] = new CallbackEntry<T>();
                }

                _scheduleConfig.UpdateTypeConfig(typeof(T), newCapacity);

                DebugLogger.Log($"Resized SchedulePool for: '{typeof(T).Name}' to '{newCapacity}'", ScheduleManager.ENABLE_DEBUG);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void RemoveAtSwapBack(int targetId)
            {
                if (targetId < 0 || targetId >= _entryCount)
                {
                    DebugLogger.LogError($"Fatal Error: Index (value='{targetId}') was out of bounds, skipping!");
                    return;
                }
                if (_isUpdating)
                {
                    _callbackEntries[targetId].MarkPendingRemoval();
                    return;
                }

                RemoveAtSwapBackImmediate(targetId);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void RemoveAtSwapBackImmediate(int targetId)
            {
                CallbackEntry<T> removedEntry = _callbackEntries[targetId];
                removedEntry.Clear();

                int lastId = --_entryCount;
                if (targetId != lastId)
                {
                    CallbackEntry<T> lastEntry = _callbackEntries[lastId];
                    _callbackEntries[targetId] = lastEntry;
                    lastEntry.SetId(targetId);
                    _callbackEntries[lastId] = removedEntry;
                }
            }
            public override void RemoveAllInGroup(int groupId)
            {
                for (int i = _entryCount - 1; i >= 0; i--)
                {
                    if (_callbackEntries[i].GroupId != groupId) continue;

                    RemoveAtSwapBack(i);
                }
            }

            public override void Update(float time)
            {
                try
                {
                    _isUpdating = true;
                    for (int i = _entryCount - 1; i >= 0; i--)
                    {
                        CallbackEntry<T> entry = _callbackEntries[i];
                        if (entry.IsPendingRemoval) continue;

                        try
                        {
                            if (entry.TryInvoke(time))
                            {
                                entry.MarkPendingRemoval();
                            }
                        }
                        catch (Exception e)
                        {
                            DebugLogger.LogException(e);
                            entry.MarkPendingRemoval();
                        }
                    }
                }
                catch (Exception e)
                {
                    DebugLogger.LogException(e);
                }
                finally
                {
                    _isUpdating = false;
                    for (int i = _entryCount - 1; i >= 0; i--)
                    {
                        if (!_callbackEntries[i].IsPendingRemoval) continue;

                        RemoveAtSwapBackImmediate(i);
                        i++;
                    }
                }
            }
        }

        #endregion


        #region SaveSystem Data

        [Serializable]
        public struct TypeAllocation
        {
            public string TypeName;
            public int Capacity;

            public TypeAllocation(Type type, int capacity)
            {
                TypeName = type?.AssemblyQualifiedName;
                Capacity = capacity;
            }
        }
        [Serializable]
        public struct ScheduleConfig
        {
            public ExposedList<TypeAllocation> TypeAllocations;

            public ScheduleConfig(int capacity)
            {
                TypeAllocations = new ExposedList<TypeAllocation>(capacity);
            }

            public readonly void AddTypeConfig(Type type)
            {
                for (int i = 0; i < TypeAllocations.Count; i++)
                {
                    if (TypeAllocations[i].TypeName == type?.AssemblyQualifiedName)
                    {
                        DebugLogger.LogError("Fatal Error: duplicate type was added to ScheduleConfig. skipping!");
                        return;
                    }
                }
                TypeAllocations.Add(new TypeAllocation(type, 1));
            }
            public readonly void UpdateTypeConfig(Type type, int capacity)
            {
                string typeName = type?.AssemblyQualifiedName;

                for (int i = 0; i < TypeAllocations.Count; i++)
                {
                    if (TypeAllocations[i].TypeName != typeName) continue;

                    TypeAllocations[i] = new TypeAllocation(type, capacity);
                    SaveData.Set(POOL_CONFIGS_KEY, _scheduleConfig);
                    _ = SaveData.SaveAsync();
                    return;
                }
            }
        }

        #endregion
    }

    #region CallbackEntries

    public abstract class CallbackEntryBase
    {
        public float InvokeTime { get; protected set; }
        public int GroupId { get; protected set; }
        public int Id { get; protected set; }
        internal void SetId(int newId) => Id = newId;
        internal bool IsScheduled => Id != -1;

        internal bool IsPendingRemoval { get; private set; }
        internal void MarkPendingRemoval()
        {
            IsPendingRemoval = true;
            Id = -1;
        }
        internal void ResetPendingRemoval() => IsPendingRemoval = false;

        internal abstract void Cancel();
    }
    public class CallbackEntry : CallbackEntryBase
    {
        internal Action Callback { get; private set; }

        internal void Init(Action callback, float invokeTime, int groupId, int id)
        {
            Callback = callback;
            InvokeTime = invokeTime;
            GroupId = groupId;
            Id = id;
        }
        internal void Clear()
        {
            Id = -1;
            ResetPendingRemoval();
            Callback = null;
        }

        internal override void Cancel()
        {
            if (!IsScheduled)
            {
                DebugLogger.LogError($"Fatal error, {this} is not scheduled.");
                return;
            }
            if (!ScheduleQueue.TryGetInstance(out ScheduleQueue queue))
            {
                DebugLogger.LogError($"Fatal error, SchedulePool for: 'void (parameterless)' does not exist.");
                return;
            }
            queue.RemoveAtSwapBack(Id);
        }
        internal bool TryInvoke(float time)
        {
            if (time < InvokeTime) return false;

            Callback?.Invoke();
            return true;
        }
    }
    public class CallbackEntry<T> : CallbackEntryBase
    {
        internal Action<T> Callback { get; private set; }
        internal T Param { get; private set; }

        internal void Init(Action<T> callback, T param, float invokeTime, int groupId, int id)
        {
            Callback = callback;
            Param = param;
            InvokeTime = invokeTime;
            GroupId = groupId;
            Id = id;
        }
        internal void Clear()
        {
            Id = -1;
            ResetPendingRemoval();
            Callback = null;
            Param = default;
        }

        internal override void Cancel()
        {
            if (!IsScheduled)
            {
                DebugLogger.LogError($"Fatal error, {this} is not scheduled.");
                return;
            }
            if (!ScheduleQueue<T>.TryGetInstance(out ScheduleQueue<T> queue))
            {
                DebugLogger.LogError($"Fatal error, SchedulePool for: '{typeof(T).Name}' does not exist.");
                return;
            }
            queue.RemoveAtSwapBack(Id);
        }
        internal bool TryInvoke(float time)
        {
            if (time < InvokeTime) return false;

            Callback?.Invoke(Param);
            return true;
        }
    }

    #endregion
}