using System;

namespace Fire_Pixel.Utility
{
    /// <summary>
    /// Container that stores an <see cref="Action"/> which can be subscribed to and is invokable only once.
    /// If subscribed to after invoke already happened, call the subscriber instantly.
    /// </summary>
    public class StickyAction
    {
        private event Action internalAction;
        public bool HasExecuted { get; private set; }


        public void Invoke()
        {
            internalAction?.Invoke();
            internalAction = null;
            HasExecuted = true;
        }
        public static StickyAction operator +(StickyAction e, Action action)
        {
            if (!e.HasExecuted)
            {
                e.internalAction += action;
            }
            else
            {
                action?.Invoke();
            }
            return e;
        }
        public static StickyAction operator -(StickyAction e, Action action)
        {
            if (!e.HasExecuted)
            {
                e.internalAction -= action;
            }
            return e;
        }
    }

    /// <summary>
    /// Container that stores an <see cref="Action{T}"/> which can be subscribed to and is invokable only once.
    /// If subscribed to after invoke already happened, call the subscriber instantly.
    /// </summary>
    public class StickyAction<T>
    {
        private event Action<T> InternalAction;
        private T invokedValue;
        public bool HasExecuted { get; private set; }


        public void Invoke(T value)
        {
            if (HasExecuted) return;

            InternalAction?.Invoke(value);
            InternalAction = null;
            HasExecuted = true;
            invokedValue = value;
        }
        public static StickyAction<T> operator +(StickyAction<T> e, Action<T> action)
        {
            if (!e.HasExecuted)
            {
                e.InternalAction += action;
            }
            else
            {
                action?.Invoke(e.invokedValue);
            }
            return e;
        }
        public static StickyAction<T> operator -(StickyAction<T> e, Action<T> action)
        {
            if (!e.HasExecuted)
            {
                e.InternalAction -= action;
            }
            return e;
        }
    }
}