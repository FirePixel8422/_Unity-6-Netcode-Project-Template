using System;
using UnityEngine;

namespace CrowSupport.Events
{
    [CreateAssetMenu(fileName = "FloatEvent", menuName = "ScriptableObjects/SOEvents/FloatEvent", order = -898)]
    public class FloatEvent : GameEvent<float>
    {
        public static FloatEvent operator +(FloatEvent gameEvent, Action<float> method)
        {
            gameEvent.AddListener(method);
            return gameEvent;
        }
        public static FloatEvent operator -(FloatEvent gameEvent, Action<float> method)
        {
            gameEvent.RemoveListener(method);
            return gameEvent;
        }
    }
}