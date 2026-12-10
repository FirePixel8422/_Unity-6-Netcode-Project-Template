using System;
using UnityEngine;

namespace CrowSupport.Events
{
    [CreateAssetMenu(fileName = "StringEvent", menuName = "ScriptableObjects/SOEvents/StringEvent", order = -896)]
    public class StringEvent : GameEvent<string>
    {
        public static StringEvent operator +(StringEvent gameEvent, Action<string> method)
        {
            gameEvent.AddListener(method);
            return gameEvent;
        }
        public static StringEvent operator -(StringEvent gameEvent, Action<string> method)
        {
            gameEvent.RemoveListener(method);
            return gameEvent;
        }
    }
}