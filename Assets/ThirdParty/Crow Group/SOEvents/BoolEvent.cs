using System;
using UnityEngine;

namespace CrowSupport.Events
{
    [CreateAssetMenu(fileName = "BoolEvent", menuName = "ScriptableObjects/SOEvents/BoolEvent", order = -897)]
    public class BoolEvent : GameEvent<bool>
    {
        public static BoolEvent operator +(BoolEvent gameEvent, Action<bool> method)
        {
            gameEvent.AddListener(method);
            return gameEvent;
        }
        public static BoolEvent operator -(BoolEvent gameEvent, Action<bool> method)
        {
            gameEvent.RemoveListener(method);
            return gameEvent;
        }
    }
}