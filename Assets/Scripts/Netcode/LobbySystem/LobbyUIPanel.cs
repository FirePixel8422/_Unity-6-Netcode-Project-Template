using CrowSupport.Events;
using Fire_Pixel.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fire_Pixel.Networking
{
    public class LobbyUIPanel : MonoBehaviour
    {
        [SerializeField] private StringEvent joinLobbyByIdEvent;

        private GameObject mainUI;
        private Button button;

        private TextMeshProUGUI lobbyName;
        private TextMeshProUGUI lobbyCreationDate;
        private TextMeshProUGUI lobbyPlayerCount;

        [SerializeField, InspectorReadOnly] private string lobbyId;

        private void Awake()
        {
            mainUI = transform.GetChild(0).gameObject;
            button = GetComponentInChildren<Button>(true);

            TextMeshProUGUI[] textFields = GetComponentsInChildren<TextMeshProUGUI>(true);
            lobbyName = textFields[0];
            lobbyCreationDate = textFields[1];
            lobbyPlayerCount = textFields[2];
        }

        public void TogglePanel(bool state)
        {
            mainUI.SetActive(state);
        }
        public void UpdatePanel(string lobbyId, string lobbyName, string lobbyCreationDate, bool isLobbyFull, string lobbyPlayerCount)
        {
            this.lobbyId = lobbyId;

            this.lobbyName.text = lobbyName;
            this.lobbyCreationDate.text = lobbyCreationDate;

            button.interactable = !isLobbyFull;
            this.lobbyPlayerCount.text = lobbyPlayerCount;
        }

        public void JoinLobby() => joinLobbyByIdEvent.Invoke(lobbyId);
    }
}