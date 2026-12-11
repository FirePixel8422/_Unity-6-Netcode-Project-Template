using Fire_Pixel.Utility;
using System.Runtime.InteropServices;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NetworkCursorHandler : MonoBehaviour
{
    [SerializeField] private float lerpSpeed = 100;
    [SerializeField] private float spritePixelSize = 32f;
    [SerializeField] private Vector2 hotspot = new Vector2(6.25f, -11.5f);

    private const int SM_CXCURSOR = 13;
    private const int SM_CYCURSOR = 14;

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private RectTransform rectTransform;
    private Vector2 lastNormalizedPos;
    private Vector2 targetRecievedPosition = new Vector2(0, -10000);


    public void Init(Color cursorColor, bool isOwner)
    {
        Image img = GetComponent<Image>();
        img.color = cursorColor;

        rectTransform = (RectTransform)transform;
        ApplyWindowsCursorScale();

        if (isOwner)
        {
            img.enabled = false;
            CallbackManager.RegisterCallback(OnUpdateOwner, CallbackType.NetworkTick);
        }
        else
        {
            img.enabled = true;
            CallbackManager.RegisterCallback(OnUpdateNonOwner, CallbackType.Update);
        }

        NetworkManager.Singleton.OnPreShutdown += Cleanup;
    }
    private void OnDestroy() => Cleanup();
    private void Cleanup()
    {
        CallbackManager.UnRegisterCallback(OnUpdateOwner, CallbackType.NetworkTick);
        CallbackManager.UnRegisterCallback(OnUpdateNonOwner, CallbackType.Update);
    }

    private void ApplyWindowsCursorScale()
    {
        int width = GetSystemMetrics(SM_CXCURSOR);
        int height = GetSystemMetrics(SM_CYCURSOR);

        float scaleX = width / spritePixelSize;
        float scaleY = height / spritePixelSize;

        rectTransform.localScale = new Vector3(scaleX, scaleY, 1f);
    }

    private void OnUpdateOwner()
    {
        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        Vector2 normalizedPos = Mouse.current.position.value / screenSize;

        if (Vector2.Distance(normalizedPos, lastNormalizedPos) > 0.001f)
        {
            lastNormalizedPos = normalizedPos;
            NetworkCursorManager.Instance.SendMousePosition_RPC(normalizedPos);
        }
    }
    private void OnUpdateNonOwner()
    {
        rectTransform.position = Vector2.Lerp(rectTransform.position, targetRecievedPosition, lerpSpeed * Time.deltaTime);
    }
    public void RecieveMousePosition_Local(Vector2 finalMousePos)
    {
        targetRecievedPosition = finalMousePos + hotspot;
    }
}