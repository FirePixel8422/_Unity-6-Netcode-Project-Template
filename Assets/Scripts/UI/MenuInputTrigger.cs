using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class MenuInputTrigger : MonoBehaviour
{
    [SerializeField] private InputActionReference triggerInput;
    [SerializeField] private UnityEvent onTrigger;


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

        onTrigger?.Invoke();
    }
}