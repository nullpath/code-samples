using PurrNet;
using UnityEngine;

namespace Level
{
    public class GameStartClock : NetworkBehaviour
    {
        public static double LocalNow => Time.realtimeSinceStartupAsDouble;

        double _offset;

        public double GetServerNow() => isServer ? LocalNow : LocalNow + _offset;

        protected override void OnSpawned(bool asServer)
        {
            if (!isServer)
                AskHostTime(LocalNow);
        }

        [ServerRpc(requireOwnership: false)]
        void AskHostTime(double clientSentAt, RPCInfo info = default)
        {
            ReplyHostTime(info.sender, clientSentAt, LocalNow);
        }

        [TargetRpc]
        void ReplyHostTime(PlayerID target, double clientSentAt, double hostTime)
        {
            double now = LocalNow;
            double roundTrip = now - clientSentAt;
            _offset = (hostTime + roundTrip / 2) - now;
        }
    }
}