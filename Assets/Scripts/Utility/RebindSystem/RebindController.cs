using Fire_Pixel.Utility;
using TMPro;
using UnityEngine;

public class RebindController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI actionText;
    [SerializeField] private TextMeshProUGUI boundKeyText;

    [SerializeField, InspectorReadOnly] private int controlId;


    public void Init(string controlName, string boundKeyName, int controlId)
    {
        actionText.text = controlName;
        boundKeyText.text = boundKeyName;
        this.controlId = controlId;
    }
    public void StartRebind() => RebindManager.Instance.StartRebind(controlId, boundKeyText);
}