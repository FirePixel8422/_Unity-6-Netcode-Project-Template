using Fire_Pixel.Utility;
using System;
using System.Collections.Generic;
using Unity.Services.Lobbies.Models;
using UnityEngine;

namespace Fire_Pixel.Networking
{
    public class LobbyUIMananager : MonoBehaviour
    {
        public static LobbyUIMananager Instance { get; private set; }

        [SerializeField] private LobbyUIPanel lobbyUIPanelPrefab;
        [SerializeField] private Transform lobbyUIHolder;

        [SerializeField, InspectorReadOnly] private List<LobbyUIPanel> lobbyUIPanels;


        private void Awake()
        {
            Instance = this;
        }
        public void CreateLobbyUI(List<Lobby> lobbies)
        {
            int lobbyCount = lobbies.Count;
            if (lobbyUIPanels.Count != lobbyCount)
            {
                int missingPanelCount = lobbyCount - lobbyUIPanels.Count;
                for (int i = 0; i < missingPanelCount; i++)
                {
                    lobbyUIPanels.Add(Instantiate(lobbyUIPanelPrefab, lobbyUIHolder));
                }
            }

            // Disable all panels first. Then re-enable if its needed. (Some panels are not needed when lobbyUIPanels.Count > lobbyCoun)
            for (int i = 0; i < lobbyUIPanels.Count; i++)
            {
                lobbyUIPanels[i].TogglePanel(false);
            }

            for (int i = 0; i < lobbyCount; i++)
            {
                Lobby lobby = lobbies[i];
                LobbyUIPanel targetUISlot = lobbyUIPanels[i];

                DateTime creationTimeUtc = lobbies[i].Created;
                DateTime creationTimeLocal = creationTimeUtc.ToLocalTime();
                string creationDate = creationTimeLocal.ToString("HH.mm");

                bool isFull = lobby.AvailableSlots == 0;
                string playerCount = (lobby.MaxPlayers - lobby.AvailableSlots).ToString() + "/" + lobby.MaxPlayers.ToString() + (isFull ? "Full!" : "");

                targetUISlot.TogglePanel(true);
                targetUISlot.UpdatePanel(lobby.Id, lobby.Name, "created: " + creationDate, isFull, playerCount);
            }
        }
    }
}


