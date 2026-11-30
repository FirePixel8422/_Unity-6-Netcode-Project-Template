using Unity.Netcode;

namespace Fire_Pixel.Networking
{
    [System.Serializable]
    public struct MatchSettings : INetworkSerializable
    {
        public bool IsPrivateLobby;

        public readonly int GetSavedInt(int id)
        {
            return id switch
            {
                0 => IsPrivateLobby ? 1 : 0,
                _ => -1,
            };
        }
        public void SetIntData(int id, int value)
        {
            switch (id)
            {
                case 0:
                    IsPrivateLobby = value == 1;
                    break;
                default:
                    DebugLogger.LogError("Error assigning value in MatchSettings.cs");
                    break;
            }
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref IsPrivateLobby);
        }
    }
}