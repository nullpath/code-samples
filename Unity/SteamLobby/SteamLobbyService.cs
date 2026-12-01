using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace Code.Lobby
{
    public static class SteamLobbyService
    {
        const int MaxPlayers = 4;
        const string CodeKey = "code";
        const string HostKey = "host_id";
        const string NameKey = "name";
        const string StartedKey = "started";

        static Callback<LobbyCreated_t> _lobbyCreated;
        static Callback<LobbyEnter_t> _lobbyEnter;
        static Callback<LobbyMatchList_t> _lobbyMatchList;
        static Callback<LobbyDataUpdate_t> _lobbyDataUpdate;
        static Callback<LobbyChatUpdate_t> _lobbyChatUpdate;
        static Callback<GameLobbyJoinRequested_t> _gameLobbyJoinRequested;

        static bool _initialized;
        static bool _joinFirstResult;
        static bool _gameStartedNotified;

        public static CSteamID CurrentLobby { get; private set; }
        public static bool IsInLobby => CurrentLobby.IsValid();

        public static bool IsHost => IsInLobby &&
                                     SteamMatchmaking.GetLobbyOwner(CurrentLobby) == SteamUser.GetSteamID();

        public static string Code => IsInLobby
            ? SteamMatchmaking.GetLobbyData(CurrentLobby, CodeKey)
            : string.Empty;

        public static string HostSteamId => IsInLobby
            ? SteamMatchmaking.GetLobbyData(CurrentLobby, HostKey)
            : string.Empty;

        public static event Action<List<LobbyInfo>> OnLobbyListReceived;
        public static event Action OnLobbyEntered;
        public static event Action OnLobbyLeft;
        public static event Action OnMembersChanged;
        public static event Action<string> OnGameStarted;
        public static event Action<string> OnError;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Shutdown();

            OnLobbyListReceived = null;
            OnLobbyEntered = null;
            OnLobbyLeft = null;
            OnMembersChanged = null;
            OnGameStarted = null;
            OnError = null;
        }

        public static bool Initialize()
        {
            if (_initialized)
                return true;

            if (!SteamManager.Initialized)
            {
                OnError?.Invoke("Steam is not running");
                return false;
            }

            _lobbyCreated = Callback<LobbyCreated_t>.Create(HandleLobbyCreated);
            _lobbyEnter = Callback<LobbyEnter_t>.Create(HandleLobbyEnter);
            _lobbyMatchList = Callback<LobbyMatchList_t>.Create(HandleLobbyMatchList);
            _lobbyDataUpdate = Callback<LobbyDataUpdate_t>.Create(HandleLobbyDataUpdate);
            _lobbyChatUpdate = Callback<LobbyChatUpdate_t>.Create(HandleLobbyChatUpdate);
            _gameLobbyJoinRequested = Callback<GameLobbyJoinRequested_t>.Create(HandleInviteJoin);

            _initialized = true;
            return true;
        }

        public static void Shutdown()
        {
            _lobbyCreated?.Dispose();
            _lobbyEnter?.Dispose();
            _lobbyMatchList?.Dispose();
            _lobbyDataUpdate?.Dispose();
            _lobbyChatUpdate?.Dispose();
            _gameLobbyJoinRequested?.Dispose();

            _lobbyCreated = null;
            _lobbyEnter = null;
            _lobbyMatchList = null;
            _lobbyDataUpdate = null;
            _lobbyChatUpdate = null;
            _gameLobbyJoinRequested = null;

            CurrentLobby = default;
            _joinFirstResult = false;
            _gameStartedNotified = false;
            _initialized = false;
        }

        public static void CreateLobby(bool isPublic = true)
        {
            if (!Initialize() || IsInLobby)
                return;

            ELobbyType type = isPublic
                ? ELobbyType.k_ELobbyTypePublic
                : ELobbyType.k_ELobbyTypeFriendsOnly;

            SteamMatchmaking.CreateLobby(type, MaxPlayers);
        }

        public static void SetGameStarted()
        {
            if (!IsHost)
                return;

            SteamMatchmaking.SetLobbyData(CurrentLobby, StartedKey, "1");
        }

        public static void RefreshList()
        {
            if (!Initialize())
                return;

            _joinFirstResult = false;
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(
                ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.RequestLobbyList();
        }

        public static void JoinByCode(string code)
        {
            if (!Initialize() || IsInLobby || string.IsNullOrWhiteSpace(code))
                return;

            _joinFirstResult = true;
            SteamMatchmaking.AddRequestLobbyListStringFilter(
                CodeKey, code.Trim().ToUpper(), ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(
                ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.RequestLobbyList();
        }

        public static void JoinLobby(CSteamID lobbyId)
        {
            if (!Initialize() || IsInLobby)
                return;

            SteamMatchmaking.JoinLobby(lobbyId);
        }

        public static List<string> GetMemberNames()
        {
            List<string> names = new List<string>();

            if (!IsInLobby)
                return names;

            int count = SteamMatchmaking.GetNumLobbyMembers(CurrentLobby);
            for (int i = 0; i < count; i++)
            {
                CSteamID member = SteamMatchmaking.GetLobbyMemberByIndex(CurrentLobby, i);
                names.Add(SteamFriends.GetFriendPersonaName(member));
            }

            return names;
        }

        public static int GetMaxPlayers() => IsInLobby
            ? SteamMatchmaking.GetLobbyMemberLimit(CurrentLobby)
            : MaxPlayers;

        public static void Leave()
        {
            if (!IsInLobby)
                return;

            SteamMatchmaking.LeaveLobby(CurrentLobby);
            CurrentLobby = default;
            _gameStartedNotified = false;
            OnLobbyLeft?.Invoke();
        }

        static void HandleLobbyCreated(LobbyCreated_t result)
        {
            if (result.m_eResult != EResult.k_EResultOK)
            {
                OnError?.Invoke("Failed to create lobby: " + result.m_eResult);
                return;
            }

            string code = GenerateCode();

            CSteamID lobbyId = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(lobbyId, CodeKey, code);
            SteamMatchmaking.SetLobbyData(lobbyId, HostKey, SteamUser.GetSteamID().m_SteamID.ToString());
            SteamMatchmaking.SetLobbyData(lobbyId, NameKey, SteamFriends.GetPersonaName() + "'s lobby");
        }

        static void HandleLobbyEnter(LobbyEnter_t result)
        {
            if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                OnError?.Invoke("Failed to join lobby");
                return;
            }

            CurrentLobby = new CSteamID(result.m_ulSteamIDLobby);
            _gameStartedNotified = false;
            OnLobbyEntered?.Invoke();

            TryNotifyGameStarted();
        }

        static void HandleLobbyMatchList(LobbyMatchList_t result)
        {
            if (_joinFirstResult)
            {
                _joinFirstResult = false;

                if (result.m_nLobbiesMatching == 0)
                {
                    OnError?.Invoke("No lobby found with this code");
                    return;
                }

                JoinLobby(SteamMatchmaking.GetLobbyByIndex(0));
                return;
            }

            List<LobbyInfo> lobbies = new List<LobbyInfo>();
            for (int i = 0; i < result.m_nLobbiesMatching; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                lobbies.Add(new LobbyInfo
                {
                    Id = id,
                    Name = SteamMatchmaking.GetLobbyData(id, NameKey),
                    Players = SteamMatchmaking.GetNumLobbyMembers(id),
                    MaxPlayers = SteamMatchmaking.GetLobbyMemberLimit(id)
                });
            }

            OnLobbyListReceived?.Invoke(lobbies);
        }

        static void HandleLobbyDataUpdate(LobbyDataUpdate_t result)
        {
            if (result.m_ulSteamIDLobby != CurrentLobby.m_SteamID)
                return;

            TryNotifyGameStarted();
        }

        static void HandleLobbyChatUpdate(LobbyChatUpdate_t result)
        {
            if (result.m_ulSteamIDLobby != CurrentLobby.m_SteamID)
                return;

            OnMembersChanged?.Invoke();
        }

        static void HandleInviteJoin(GameLobbyJoinRequested_t request)
        {
            JoinLobby(request.m_steamIDLobby);
        }

        static void TryNotifyGameStarted()
        {
            if (_gameStartedNotified || !IsInLobby || IsHost)
                return;

            if (SteamMatchmaking.GetLobbyData(CurrentLobby, StartedKey) != "1")
                return;

            _gameStartedNotified = true;
            OnGameStarted?.Invoke(HostSteamId);
        }

        static string GenerateCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            char[] code = new char[5];

            for (int i = 0; i < code.Length; i++)
                code[i] = chars[UnityEngine.Random.Range(0, chars.Length)];

            return new string(code);
        }
    }
}