using Fire_Pixel.Utility;
using Unity.Netcode;

public class NetworkTickEnabler : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        CallbackManager.EnableNetworkTickEvent();
        Destroy(this);
    }
}