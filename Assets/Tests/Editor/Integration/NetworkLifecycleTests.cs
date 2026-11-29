using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Network")]
    public class NetworkLifecycleTests
    {
        private const string SceneStateKey = "FurryChaos.FrameworkTests.SceneSetup";
        [Serializable] private sealed class SceneSnapshot { public SceneSetup[] Scenes; }
        private static void RestoreScenes()
        {
            var json = SessionState.GetString(SceneStateKey, "");
            SessionState.EraseString(SceneStateKey);
            if (string.IsNullOrEmpty(json)) return;
            var snapshot = JsonUtility.FromJson<SceneSnapshot>(json);
            if (snapshot.Scenes != null && snapshot.Scenes.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(snapshot.Scenes);
        }
        private NetworkSystem m_Network;
        private NetworkManager m_Host;
        private GameObject m_HostObject;
        private NetworkManager m_Client;
        private GameObject m_ClientObject;
        private GameObject m_SessionObject;
        private MatchConfig m_Config;
        private int m_StartedCount;
        private int m_StoppedCount;
        private void OnHostStarted() => m_StartedCount++;
        private void OnHostStopped(bool wasHost) => m_StoppedCount++;

        [SetUp]
        public void SetUp()
        {
            if (EditorApplication.isPlaying && !string.IsNullOrEmpty(SessionState.GetString(SceneStateKey, "")))
                return;
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("请在编辑模式运行联网测试");
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("请先保存场景，测试不会丢弃未保存的场景修改");
            SessionState.SetString(SceneStateKey, JsonUtility.ToJson(new SceneSnapshot
            { Scenes = EditorSceneManager.GetSceneManagerSetup() }));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private void CreateHost()
        {
            m_HostObject = new GameObject("FrameworkTestHost");
            m_HostObject.SetActive(false);
            m_Host = m_HostObject.AddComponent<NetworkManager>();
            var transport = m_HostObject.AddComponent<UnityTransport>();
            m_Host.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                ConnectionApproval = false,
                PlayerPrefab = null
            };
            transport.SetConnectionData("127.0.0.1", GetAvailablePort(), "127.0.0.1");
            m_HostObject.SetActive(true);
            m_Host.SetSingleton();
            m_Network = new NetworkSystem { m_StartHostOnAwake = false };
            m_Network.OnInit();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!EditorApplication.isPlaying)
            {
                RestoreScenes();
                yield break;
            }
            if (m_Client != null && m_Client.IsListening) m_Client.Shutdown();
            if (m_Network != null) m_Network.OnDispose();
            if (m_Host != null && m_Host.IsListening) m_Host.Shutdown();
            var deadline = Time.realtimeSinceStartup + 10;
            while ((m_Host != null && m_Host.ShutdownInProgress) ||
                   (m_Client != null && m_Client.ShutdownInProgress))
            {
                if (Time.realtimeSinceStartup > deadline) break;
                yield return null;
            }
            if (m_SessionObject != null) UnityEngine.Object.Destroy(m_SessionObject);
            if (m_ClientObject != null) UnityEngine.Object.Destroy(m_ClientObject);
            if (m_HostObject != null) UnityEngine.Object.Destroy(m_HostObject);
            if (m_Config != null) UnityEngine.Object.Destroy(m_Config);
            yield return null;
            yield return new ExitPlayMode();
            RestoreScenes();
        }

        [UnityTest]
        public IEnumerator RealHostAndClientCanConnectDisconnectAndRestartWithoutDuplicateCallbacks()
        {
            yield return new EnterPlayMode();
            CreateHost();
            m_StartedCount = 0;
            m_StoppedCount = 0;
            m_Network.OnServerStart += OnHostStarted;
            m_Network.OnClientStop += OnHostStopped;
            for (var cycle = 0; cycle < 2; cycle++)
            {
                Assert.That(m_Network.StartHost(), Is.True);
                Assert.That(m_Network.StartHost(), Is.False);
                yield return WaitFor(() => m_Host.IsListening && m_Host.IsConnectedClient, "Host 启动");
                m_ClientObject = new GameObject("FrameworkTestClient");
                m_ClientObject.SetActive(false);
                m_Client = m_ClientObject.AddComponent<NetworkManager>();
                var transport = m_ClientObject.AddComponent<UnityTransport>();
                var hostTransport = m_Host.GetComponent<UnityTransport>();
                transport.SetConnectionData("127.0.0.1", hostTransport.ConnectionData.Port);
                m_Client.NetworkConfig = new NetworkConfig
                {
                    NetworkTransport = transport,
                    EnableSceneManagement = false,
                    ConnectionApproval = false,
                    PlayerPrefab = null
                };
                m_ClientObject.SetActive(true);
                Assert.That(m_Client.StartClient(), Is.True);
                yield return WaitFor(() => m_Client.IsConnectedClient && m_Host.ConnectedClientsIds.Count == 2, "客户端连接");
                m_Client.Shutdown();
                yield return WaitFor(() => !m_Client.ShutdownInProgress && m_Host.ConnectedClientsIds.Count == 1, "客户端退出");
                UnityEngine.Object.Destroy(m_ClientObject);
                yield return null;
                m_ClientObject = null;
                m_Client = null;
                m_Network.Stop();
                yield return WaitFor(() => !m_Network.IsNetworkRunning && !m_Network.IsStopping, "Host 退出");
                Assert.That(m_StartedCount, Is.EqualTo(cycle + 1));
                Assert.That(m_StoppedCount, Is.EqualTo(cycle + 1));
            }
        }

        [UnityTest]
        public IEnumerator SessionWritesAreServerAuthoritativeAndMatchTransitionsAreIdempotent()
        {
            yield return new EnterPlayMode();
            CreateHost();
            Assert.That(m_Network.StartHost(), Is.True);
            yield return WaitFor(() => m_Host.IsListening, "Host 启动");
            m_SessionObject = new GameObject("FrameworkTestSession");
            var netObject = m_SessionObject.AddComponent<NetworkObject>();
            var session = m_SessionObject.AddComponent<InGameSession>();
            m_Config = ScriptableObject.CreateInstance<MatchConfig>();
            var serialized = new SerializedObject(session);
            serialized.FindProperty("m_Config").objectReferenceValue = m_Config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var players = new List<InGamePlayerData>
            {
                new InGamePlayerData { ClientId = 0, PlayerName = "host", Status = PlayerMatchStatus.Aboard },
                new InGamePlayerData { ClientId = 1, PlayerName = "captured", Status = PlayerMatchStatus.Captured }
            };
            session.ServerSetPlayers(players);
            Assert.That(session.Players.Count, Is.Zero, "未生成对象不能执行权威写入");
            netObject.Spawn();
            session.ServerSetPlayers(players);
            session.ServerBeginMatch();
            var matchId = session.MatchId;
            session.ServerBeginMatch();
            Assert.That(session.MatchId, Is.EqualTo(matchId));
            Assert.That(matchId, Is.Not.Empty);
            session.ServerAddCargo(1, 2, 100);
            session.ServerAddContractReward(20);
            var resultSystem = new ResultSystem(null);
            var results = resultSystem.ServerBuildResults(session, out var ransom);
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[0].Share, Is.EqualTo(Mathf.Max(0, 120 - ransom) / 2));
            session.ServerEndMatch(MatchEndReason.Departed, results, ransom);
            session.ServerEndMatch(MatchEndReason.AllCaptured, new List<PlayerResultData>(), 999);
            session.ServerAddCargo(1, 1, 999);
            session.ServerAddContractReward(999);
            Assert.That(session.EndReason, Is.EqualTo(MatchEndReason.Departed));
            Assert.That(session.Results.Count, Is.EqualTo(2));
            Assert.That(session.CargoValue, Is.EqualTo(100));
            Assert.That(session.ContractReward, Is.EqualTo(20));
            netObject.Despawn(true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BasicVisionChecksRangeAngleOcclusionAndNearestTarget()
        {
            yield return new EnterPlayMode();
            CreateHost();
            Assert.That(m_Network.StartHost(), Is.True);
            yield return WaitFor(() => m_Host.IsListening, "Host 启动");
            m_SessionObject = new GameObject("VisionTestObjects");
            var sensorObject = new GameObject("VisionSensor");
            sensorObject.transform.SetParent(m_SessionObject.transform);
            var sensor = sensorObject.AddComponent<AIVisionSensor>();
            var settings = new SerializedObject(sensor);
            settings.FindProperty("m_TargetLayers").intValue = 1 << 8;
            settings.FindProperty("m_ObstacleLayers").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
            sensor.ViewDistance = 5f;
            var eye = new GameObject("Eye").transform;
            eye.SetParent(sensor.transform);
            eye.position = new Vector3(0, 2, 0);
            eye.rotation = Quaternion.Euler(0, 90, 0);
            sensor.EyePoint = eye;
            var nearest = CreateVisionTarget(eye.position + Vector3.right * 3f);
            CreateVisionTarget(eye.position + Vector3.right * 4f);
            Physics.SyncTransforms();
            Assert.That(sensor.CanSee(null), Is.False);
            Assert.That(sensor.CanSee(nearest), Is.True);
            Assert.That(sensor.TryFindVisibleTarget(out var found), Is.True);
            Assert.That(found, Is.SameAs(nearest));

            nearest.transform.position = eye.position + Vector3.right * 6f;
            Assert.That(sensor.CanSee(nearest), Is.False, "超出距离");
            nearest.transform.position = eye.position - Vector3.right * 3f;
            Assert.That(sensor.CanSee(nearest), Is.False, "位于视野背后");
            nearest.transform.position = eye.position + Vector3.right * 3f;
            var wall = new GameObject("Wall");
            wall.transform.SetParent(m_SessionObject.transform);
            wall.transform.position = eye.position + Vector3.right;
            var wallCollider = wall.AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            Assert.That(sensor.CanSee(nearest), Is.False, "墙体遮挡");
            Assert.That(sensor.TryFindVisibleTarget(out found), Is.False);
            Assert.That(found, Is.Null);
            wallCollider.isTrigger = true;
            Physics.SyncTransforms();
            Assert.That(sensor.CanSee(nearest), Is.True, "触发器不遮挡视线");
        }

        private VisionTestTarget CreateVisionTarget(Vector3 position)
        {
            var go = new GameObject("VisionTarget");
            go.transform.SetParent(m_SessionObject.transform);
            go.transform.position = position;
            var target = go.AddComponent<VisionTestTarget>();
            var body = new GameObject("Body");
            body.layer = 8;
            body.transform.SetParent(go.transform, false);
            body.AddComponent<BoxCollider>();
            return target;
        }

        /// <summary>联网测试的感知目标替身，不模拟角色权威逻辑。</summary>
        public sealed class VisionTestTarget : MonoBehaviour, IPerceivable
        {
            public Transform Self => transform;
            public Vector3 Position => transform.position;
            public float CurrentNoiseLevel => 0f;
            public bool IsHostileTo(AIFaction faction) => true;
        }

        private static IEnumerator WaitFor(Func<bool> predicate, string step)
        {
            var deadline = Time.realtimeSinceStartup + 10;
            while (!predicate())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail($"联网测试超时：{step}");
                yield return null;
            }
        }
        private static ushort GetAvailablePort()
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return (ushort)((IPEndPoint)socket.LocalEndPoint).Port;
        }
    }
}
