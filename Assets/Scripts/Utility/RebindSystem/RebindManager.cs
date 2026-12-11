using Fire_Pixel.Utility;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class RebindManager : MonoBehaviour
{
    public static RebindManager Instance { get; private set; }

#pragma warning disable UDR0001
    public static StickyAction PostRebindsLoaded = new StickyAction();
#pragma warning restore UDR0001


    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private InputActionReference cancelRebindAction;

    [SerializeField] private RebindController keyRemapPanelPrefab;
    [SerializeField] private Transform remapPanelHolder;
    [SerializeField] private InputActionReference[] rebindableControlsList;

    [SerializeField] private GameObject rebindPopupObj;
    [SerializeField] private TextMeshProUGUI toRebindControlText;

    [SerializeField] private bool logRebindOperations = true;

    private InputActionRebindingExtensions.RebindingOperation currentOperation;

    private const string REBINDS_SAVEDATA_KEY = "Input/Rebinds";


    private void OnEnable()
    {
        cancelRebindAction.action.performed += OnCancelRebind;
        cancelRebindAction.action.Enable();
    }
    private void OnDisable()
    {
        cancelRebindAction.action.performed -= OnCancelRebind;
        cancelRebindAction.action.Disable();
    }

    private void Awake()
    {
        Instance = this;
        LoadRebinds();
    }
    private void Start()
    {
        for (int i = 0; i < rebindableControlsList.Length; i++)
        {
            InputAction action = rebindableControlsList[i].action;

            string actionName = action.name;
            string bindingId = action.bindings[0].id.ToString();

            int bindingIndex = action.bindings
                .Select((b, i) => new { binding = b, index = i })
                .FirstOrDefault(x => x.binding.id.ToString() == bindingId)?.index ?? -1;

            RebindController panel = Instantiate(keyRemapPanelPrefab, remapPanelHolder);
            panel.Init(actionName, action.GetBindingDisplayString(bindingIndex), i);
        }
    }
    private void OnDestroy()
    {
        PostRebindsLoaded = new StickyAction();
        CancelRebind();
    }

    private void OnCancelRebind(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;

        CancelRebind();
    }


    public void StartRebind(int controlId, TextMeshProUGUI rebindKeyText)
    {
        if (currentOperation != null) return;

        string actionName = rebindableControlsList[controlId].action.name;
        string bindingId = rebindableControlsList[controlId].action.bindings[0].id.ToString();

        if (!inputActions.TryFindAction(actionName, out InputAction action))
        {
            DebugLogger.Log($"Action {actionName} not found.", logRebindOperations);
            return;
        }

        int bindingIndex = action.bindings
            .Select((b, i) => new { binding = b, index = i })
            .FirstOrDefault(x => x.binding.id.ToString() == bindingId)?.index ?? -1;

        if (bindingIndex == -1)
        {
            DebugLogger.Log($"Binding ID {bindingId} not found on action {actionName}.", logRebindOperations);
            return;
        }

        // Prevent rebinding composite headers
        if (action.bindings[bindingIndex].isComposite)
        {
            DebugLogger.Log("Cannot rebind a composite root binding.", logRebindOperations);
            return;
        }

        action.Disable();
        rebindPopupObj.SetActive(true);
        toRebindControlText.text = $"Rebinding '{actionName}' ({action.GetBindingDisplayString(bindingIndex)})";

        currentOperation = action
            .PerformInteractiveRebinding(bindingIndex)
            .WithCancelingThrough(cancelRebindAction.action.bindings[0].effectivePath)
            .OnMatchWaitForAnother(0.1f)
            .OnCancel(operation =>
            {
                Cleanup(action, operation);
                rebindPopupObj.SetActive(false);
                DebugLogger.Log($"Rebind for {actionName} canceled.", logRebindOperations);
            })
            .OnComplete(operation =>
            {
                DebugLogger.Log($"Rebound {actionName} to {action.bindings[bindingIndex].effectivePath}", logRebindOperations);

                rebindKeyText.text = action.GetBindingDisplayString(bindingIndex);
                rebindPopupObj.SetActive(false);

                Cleanup(action, operation);
                SaveRebinds();
            });

        currentOperation.Start();
    }

    public void CancelRebind()
    {
        currentOperation?.Cancel();
        rebindPopupObj.SetActive(false);
    }
    private void Cleanup(InputAction action, InputActionRebindingExtensions.RebindingOperation operation)
    {
        action.Enable();

        operation.Dispose();
        currentOperation = null;
    }

    private void LoadRebinds()
    {
        if (SaveData.TryGet(REBINDS_SAVEDATA_KEY, out string rebindJson) && !string.IsNullOrEmpty(rebindJson))
        {
            inputActions.LoadBindingOverridesFromJson(rebindJson);
            DebugLogger.Log("Rebinds loaded.", logRebindOperations);
        }
        else
        {
            inputActions.RemoveAllBindingOverrides();
        }
        PostRebindsLoaded?.Invoke();
    }
    private void SaveRebinds()
    {
        string json = inputActions.SaveBindingOverridesAsJson();
        SaveData.Set(REBINDS_SAVEDATA_KEY, json);
        _ = SaveData.SaveAsync();

        DebugLogger.Log("Rebinds saved.", logRebindOperations);
    }

    public void ResetRebinds()
    {
        inputActions.RemoveAllBindingOverrides();

#if ENABLE_DEBUG_SYSTEMS
        bool success = SaveData.Delete(REBINDS_SAVEDATA_KEY);

        DebugLogger.Log("Rebinds reset " + (success ?
            "and file deleted." :
            "but no file found."),
            logRebindOperations);
#else
        SaveData.Delete(REBINDS_SAVEDATA);
#endif
    }
}
