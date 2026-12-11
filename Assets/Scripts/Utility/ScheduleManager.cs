using System;
using UnityEngine;

namespace Fire_Pixel.Utility
{
    public static class ScheduleManager
    {
        private static ExposedList<ScheduleQueueBase> _queues;
        private static ScheduleConfig _scheduleConfig;

        private const string POOL_CONFIGS_KEY = "ScheduleConfig";
        private const bool ENABLE_DEBUG = true;


        #region Initialization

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


        /// <summary>Cancels target scheduled task.</summary>
        public static void CancelScheduledCallback(CallbackEntry callbackEntry)
        {
            if (!ScheduleQueue.TryGetInstance(out ScheduleQueue queue))
            {
                DebugLogger.LogError($"Fatal error, SchedulePool for: 'void (parameterless)' does not exist.");
                return;
            }
            queue.RemoveById(callbackEntry.Id);
        }
        /// <summary>Cancels target scheduled task.</summary>
        public static void CancelScheduledCallback<T>(CallbackEntry<T> callbackEntry)
        {
            if (!ScheduleQueue<T>.TryGetInstance(out ScheduleQueue<T> queue))
            {
                DebugLogger.LogError($"Fatal error, SchedulePool for: 'void (parameterless)' does not exist.");
                return;
            }
            queue.RemoveById(callbackEntry.Id);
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
                DebugLogger.LogWarning($"Created new SchedulePool for: 'void (parameterless)', Capacity: '{capacity}'.", ENABLE_DEBUG);
            }

            public CallbackEntryBase Add(Action callback, float invokeTime, int groupId)
            {
                if (_entryCount == _callbackEntries.Length)
                {
                    Resize(_entryCount * 2);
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

                DebugLogger.LogWarning($"Resized SchedulePool for: 'void (parameterless)' to '{newCapacity}'", ENABLE_DEBUG);
            }

            public void RemoveById(int targetId)
            {
                _entryCount -= 1;
                if (_entryCount != 0 && targetId != _entryCount)
                {
                    _callbackEntries[targetId] = _callbackEntries[_entryCount];
                    _callbackEntries[targetId].SetId(targetId);
                }
            }
            public override void RemoveAllInGroup(int groupId)
            {
                for (int i = _entryCount - 1; i >= 0; i--)
                {
                    if (_callbackEntries[i].GroupId != groupId) continue;

                    _entryCount -= 1;
                    if (_entryCount != 0 && i != _entryCount)
                    {
                        _callbackEntries[i] = _callbackEntries[_entryCount];
                        _callbackEntries[i].SetId(i);
                    }
                }
            }

            public override void Update(float time)
            {
                for (int i = _entryCount - 1; i >= 0; i--)
                {
                    if (!_callbackEntries[i].TryInvoke(time)) continue;

                    _entryCount -= 1;
                    if (_entryCount != 0 && i != _entryCount)
                    {
                        _callbackEntries[i] = _callbackEntries[_entryCount];
                        _callbackEntries[i].SetId(i);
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
                    Resize(_entryCount * 2);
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

                DebugLogger.Log($"Resized SchedulePool for: '{typeof(T).Name}' to '{newCapacity}'", ENABLE_DEBUG);
            }

            public void RemoveById(int targetId)
            {
                _entryCount -= 1;
                if (_entryCount != 0 && targetId != _entryCount)
                {
                    _callbackEntries[targetId] = _callbackEntries[_entryCount];
                    _callbackEntries[targetId].SetId(targetId);
                }
            }
            public override void RemoveAllInGroup(int groupId)
            {
                for (int i = _entryCount - 1; i >= 0; i--)
                {
                    if (_callbackEntries[i].GroupId != groupId) continue;

                    _entryCount -= 1;
                    if (_entryCount != 0 && i != _entryCount)
                    {
                        _callbackEntries[i] = _callbackEntries[_entryCount];
                        _callbackEntries[i].SetId(i);
                    }
                }
            }

            public override void Update(float time)
            {
                for (int i = _entryCount - 1; i >= 0; i--)
                {
                    if (!_callbackEntries[i].TryInvoke(time)) continue;

                    _entryCount -= 1;
                    if (_entryCount != 0 && i != _entryCount)
                    {
                        _callbackEntries[i] = _callbackEntries[_entryCount];
                        _callbackEntries[i].SetId(i);
                    }
                }
            }
        }

        #endregion


        #region CallbackEntries

        public abstract class CallbackEntryBase
        {
            public float InvokeTime { get; protected set; }
            public int GroupId { get; protected set; }
            public int Id { get; protected set; }
            public bool IsScheduled => Id != -1;

            public abstract void Cancel();
        }
        public class CallbackEntry : CallbackEntryBase
        {
            public Action Callback { get; private set; }

            public void Init(Action callback, float invokeTime, int groupId, int id)
            {
                Callback = callback;
                InvokeTime = invokeTime;
                GroupId = groupId;
                Id = id;
            }
            public void SetId(int newId) => Id = newId;

            public override void Cancel()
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
                queue.RemoveById(Id);
            }
            public bool TryInvoke(float time)
            {
                if (time < InvokeTime) return false;

                Callback.Invoke();
                return true;
            }
        }
        public class CallbackEntry<T> : CallbackEntryBase
        {
            public Action<T> Callback { get; private set; }
            public T Param { get; private set; }

            public void Init(Action<T> callback, T param, float invokeTime, int groupId, int id)
            {
                Callback = callback;
                Param = param;
                InvokeTime = invokeTime;
                GroupId = groupId;
                Id = id;
            }
            public void SetId(int newId) => Id = newId;

            public override void Cancel()
            {
                if (!IsScheduled)
                {
                    DebugLogger.LogError($"Fatal error, {this} is not scheduled.");
                    return;
                }
                if (!ScheduleQueue<T>.TryGetInstance(out ScheduleQueue<T> queue))
                {
                    DebugLogger.LogError($"Fatal error, SchedulePool for: 'void (parameterless)' does not exist.");
                    return;
                }
                queue.RemoveById(Id);
            }
            public bool TryInvoke(float time)
            {
                if (time < InvokeTime) return false;

                Callback.Invoke(Param);
                return true;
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
                    return;
                }
            }
        }

        #endregion
    }
}