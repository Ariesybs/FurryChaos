using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;

public class SetupInGameSessionTask : ILoadingTask
{
    public string Name => "SetupInGameSessionTask";
    public async UniTask Run(IProgress<float> progress, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var root = GameRoot.Instance;
        if (root.GameNet.IsServer)
        {
            var lobby = root.GameFlow.LobbySystem.LobbySession;
            if (lobby == null || !lobby.IsSpawned)
                throw new InvalidOperationException("大厅会话尚未就绪");
            var players = new List<InGamePlayerData>();
            foreach (var player in lobby.GetLobbyPlayers())
                players.Add(new InGamePlayerData
                {
                    ClientId = player.ClientId,
                    PlayerName = player.PlayerName,
                    CharacterName = player.CharacterName
                });
            var go = await root.GameLoader.AssetLoader.InstantiatePrefabAsync("InGameSession", ct);
            var netObj = go.GetComponent<NetworkObject>();
            try
            {
                ct.ThrowIfCancellationRequested();
                var session = go.GetComponent<InGameSession>();
                if (netObj == null || session == null || session.Config == null)
                    throw new InvalidOperationException("InGameSession 缺少组件或 MatchConfig");
                netObj.Spawn();
                session.ServerSetPlayers(players);
                lobby.NetworkObject.Despawn(true);
            }
            catch
            {
                if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
                else UnityEngine.Object.Destroy(go);
                throw;
            }
        }
        await UniTask.WaitUntil(() => root.GameFlow.InGameSystem.Session != null, cancellationToken: ct);
        progress?.Report(1f);
    }
}
