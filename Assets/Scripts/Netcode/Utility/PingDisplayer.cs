using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Fire_Pixel.Networking
{
    public class PingDisplayer : SmartNetworkBehaviour
    {
        [SerializeField] private TextMeshProUGUI textObj;
        [SerializeField] private float updateInterval = 0.5f;

        private float updateGlobalTime = 0f;
        private UnityTransport transport;
        private ulong serverClientId;


        public override void OnNetworkSpawn()
        {
            if (IsHost)
            {
                textObj.text = "[Host]";
                updateGlobalTime = Mathf.Infinity;
                Destroy(this);
                return;
            }

            base.OnNetworkSpawn();

            transport = NetworkManager.NetworkConfig.NetworkTransport as UnityTransport;
            serverClientId = NetworkManager.NetworkConfig.NetworkTransport.ServerClientId;
        }

        protected override void OnNetworkTick()
        {
            if (updateGlobalTime > Time.time) return;

            updateGlobalTime += updateInterval;

            ulong pingMs = (ulong)Mathf.CeilToInt(transport.GetCurrentRtt(serverClientId) * 0.5f);
            float effectiveMs = pingMs - (1 * (1000f / NetworkManager.Singleton.NetworkConfig.TickRate));
            textObj.text = $"{pingMs:F1}ms ({effectiveMs:F1}ms effective)";
        }
    }
}