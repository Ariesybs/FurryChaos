using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

public class SpawnActorTask : ILoadingTask
{
    public string Name => "SpawnActorTask";
    public async UniTask Run(IProgress<float> progress, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var root = GameRoot.Instance;
        var session = root.GameFlow.InGameSystem.Session;
        if (session == null) throw new InvalidOperationException("游戏会话不存在");
        if (root.GameNet.IsServer)
        {
            var points = UnityEngine.Object.FindAnyObjectByType<ActorSpawnMgr>()?.GetPlayerSpawnPositions();
            var players = session.Players;
            if (players.Count == 0 || points == null || points.Count < players.Count)
                throw new InvalidOperationException("玩家列表为空或出生点不足");
            for (var i = 0; i < players.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                if (points[i] == null) throw new InvalidOperationException($"出生点 {i} 未配置");
                var go = await root.GameLoader.AssetLoader.InstantiatePrefabAsync("Cat", points[i].position, points[i].rotation, ct);
                var netObj = go.GetComponent<NetworkObject>();
                try
                {
                    ct.ThrowIfCancellationRequested();
                    if (netObj == null) throw new InvalidOperationException("Cat 缺少 NetworkObject");
                    netObj.SpawnAsPlayerObject(players[i].ClientId);
                }
                catch
                {
                    if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
                    else UnityEngine.Object.Destroy(go);
                    throw;
                }
                progress?.Report((i + 1f) / players.Count);
            }
            session.ServerMarkSpawned();
        }
        await UniTask.WaitUntil(() => session != null && session.PlayersSpawned.Value, cancellationToken: ct);
        progress?.Report(1f);
    }
}
