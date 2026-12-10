using Fire_Pixel.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonInputTrigger : MonoBehaviour
{
    [SerializeField] private InputActionReference triggerInput;
    [SerializeField, InspectorReadOnly] private Button button;


    private void Awake()
    {
        button = GetComponent<Button>();
    }
    private void OnEnable()
    {
        triggerInput.action.Enable();
        triggerInput.action.performed += OnInputPressed;
    }
    private void OnDisable()
    {
        triggerInput.action.performed -= OnInputPressed;
        triggerInput.action.Disable();
    }

    private void OnInputPressed(InputAction.CallbackContext ctx)
    {
        if (ctx.performed == false) return;

        button.onClick?.Invoke();
    }
}