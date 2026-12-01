using Fire_Pixel.Utility;
using System;
using Unity.Netcode;

namespace Fire_Pixel.Networking
{
    /// <summary>
    /// Container that stores an <see cref="Action"/> which can be subscribed and auto invoked through a globalServerTimeStamp paramater.
    /// Can be used to create an event that executes on all client at the same time, with 0ms lag.
    /// </summary>
    public class SyncedAction
    {
        public int Id = -1;

        private event Action internalAction;
        private double executeAtServerTime;
#if ENABLE_DEBUG_SYSTEMS
        private bool isScheduled;
#endif


        public void Create()
        {
            SyncedActionScheduler.RegisterSyncedActionLocal(this);
        }
        public void Destroy_OnServer()
        {
#if ENABLE_DEBUG_SYSTEMS
            if (!NetworkManager.Singleton.IsServer)
            {
                DebugLogger.LogError("Destroy SyncedAction may ONLY be called on the server");
                return;
            }
#endif
            SyncedActionScheduler.Instance.UnRegisterSyncedActionRpc(Id);
        }

        public void ScheduleRpc(float delaySeconds)
        {
            SyncedActionScheduler.Instance.ScheduleSyncedActionRpc(Id, NetworkManager.Singleton.ServerTime.Time, delaySeconds);
        }

        public void ScheduleLocal(double timeStamp)
        {
#if ENABLE_DEBUG_SYSTEMS
            if (isScheduled)
            {
                DebugLogger.LogError("SyncedAction is already scheduled! You must not call Schedule() twice before it executes.");
                return;
            }
            isScheduled = true;
#endif
            executeAtServerTime = timeStamp;

            CallbackScheduler.UnRegisterCallback(OnNetworkTick, CallbackType.NetworkTick);
        }
        private void OnNetworkTick()
        {
            if (NetworkManager.Singleton.LocalTime.Time >= executeAtServerTime)
            {
                internalAction?.Invoke();
#if ENABLE_DEBUG_SYSTEMS
                isScheduled = false;
#endif

                CallbackScheduler.RegisterCallback(OnNetworkTick, CallbackType.NetworkTick);
            }
        }
        public static SyncedAction operator +(SyncedAction e, Action action)
        {
            e.internalAction += action;
            return e;
        }
        public static SyncedAction operator -(SyncedAction e, Action action)
        {
            e.internalAction -= action;
            return e;
        }
    }
}