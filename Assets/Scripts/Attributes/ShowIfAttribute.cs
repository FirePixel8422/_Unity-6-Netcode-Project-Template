using System;
using UnityEngine;

namespace Fire_Pixel.Utility
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ShowIfAttribute : PropertyAttribute
    {
        public readonly string Condition;
        public readonly bool CompareState;
        public readonly int EnumValue;

        public ShowIfAttribute(string condition, bool compareState = true)
        {
            Condition = condition;
            CompareState = compareState;
            EnumValue = -1;
        }

        public ShowIfAttribute(string condition, int enumValue)
        {
            Condition = condition;
            CompareState = true;
            EnumValue = Convert.ToInt32(enumValue);
        }
    }
}