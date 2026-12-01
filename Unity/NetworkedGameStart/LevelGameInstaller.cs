using PurrNet;
using UnityEngine;

namespace Level
{
    [RequireComponent(typeof(GameStartClock))]
    [RequireComponent(typeof(GameStartUI))]
    [RequireComponent(typeof(GameStartZone))]
    public class LevelGameInstaller : NetworkBehaviour
    {
        GameStartClock _clock;
        GameStartUI _startUI;
        GameStartZone _startZone;

        void Awake()
        {
            _clock = GetComponent<GameStartClock>();
            _startUI = GetComponent<GameStartUI>();
            _startZone = GetComponent<GameStartZone>();

            _startZone.AllPlayersReady += StartCountdown;
            _startUI.CountdownFinished += ClearZone;
        }

        void ClearZone()
        {
            if (!isServer) return;
            Destroy(gameObject);
        }
        
        void StartCountdown() => PlayCountdownRpc(_clock.GetServerNow() + _startUI.CountdownDuration);
        [ObserversRpc(runLocally: true)]
        void PlayCountdownRpc(double targetServerTime) => _startUI.PlayCountdown((float)(targetServerTime - _clock.GetServerNow()));
    }
}
