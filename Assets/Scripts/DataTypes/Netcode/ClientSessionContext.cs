
namespace Fire_Pixel.Networking
{
    [System.Serializable]
    public struct ClientSessionContext
    {
        public ulong NetworkId;
        public int GameId;
        public int PlayerCount;
    }
}