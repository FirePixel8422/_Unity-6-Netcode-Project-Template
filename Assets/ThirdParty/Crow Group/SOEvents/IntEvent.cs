using System;
using UnityEngine;

namespace CrowSupport.Events
{
    [CreateAssetMenu(fileName = "IntEvent", menuName = "ScriptableObjects/SOEvents/IntEvent", order = -899)]
    public class IntEvent : GameEvent<int>
    {
        public static IntEvent operator +(IntEvent gameEvent, Action<int> method)
        {
            gameEvent.AddListener(method);
            return gameEvent;
        }
        public static IntEvent operator -(IntEvent gameEvent, Action<int> method)
        {
            gameEvent.RemoveListener(method);
            return gameEvent;
        }
    }
}