using PurrNet.Modules;
using UnityEngine;
using PurrNet;
using System;
using Lobby;
using SimplySignals.Shared;

namespace Level
{
    [RequireComponent(typeof(BoxCollider))]
    public class GameStartZone : NetworkBehaviour
    {
        public event Action AllPlayersReady;

        ScenePlayersModule _scenePlayers;
        SceneID _sceneId;

        protected override void OnSpawned(bool asServer)
        {
            base.OnSpawned(asServer);

            if (!asServer) return;

            if (!networkManager.TryGetModule(out ScenesModule scenes, asServer: true)) return;
            if (!networkManager.TryGetModule(out _scenePlayers, asServer: true)) return;

            if (!scenes.TryGetSceneID(gameObject.scene, out _sceneId)) return;

            _scenePlayers.onPlayerLoadedScene += OnPlayerLoadedScene;

            CheckAllPlayersReady();
        }

        protected override void OnDespawned(bool asServer)
        {
            base.OnDespawned(asServer);

            if (_scenePlayers != null)
                _scenePlayers.onPlayerLoadedScene -= OnPlayerLoadedScene;
        }

        void OnPlayerLoadedScene(PlayerID player, SceneID scene, bool asServer)
        {
            CheckAllPlayersReady();
        }

        void CheckAllPlayersReady()
        {
            if (!_scenePlayers.TryGetPlayersInScene(_sceneId, out var playersInScene)) return;
            if (playersInScene.Count < GameLobbyInfo.ExpectedPlayerCount) return;

            _scenePlayers.onPlayerLoadedScene -= OnPlayerLoadedScene;
            AllPlayersReady?.Invoke();
            Signals.StartGame();
        }
    }
}
