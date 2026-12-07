using UnityEngine;
using Fire_Pixel.Utility;

public class UpdateMonoBehaviour : MonoBehaviour
{
    protected virtual void OnEnable() => CallbackManager.RegisterCallback(OnUpdate, CallbackType.Update);
    protected virtual void OnDisable() => CallbackManager.UnRegisterCallback(OnUpdate, CallbackType.Update);

    /// <summary>Called every frame.</summary>
    protected virtual void OnUpdate() { }
}