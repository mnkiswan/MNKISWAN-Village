using System.Collections;
using Kingdom;
using NUnit.Framework;
using Unity.BossRoom.ConnectionManagement;
using Unity.Multiplayer.Samples.Utilities;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unity.BossRoom.Tests.Runtime
{
    // Covers the shipped route. Multiplayer acceptance additionally runs separate Windows players.
    public class HostAndDisconnectTest
    {
        [UnityTest]
        public IEnumerator HostReservesGroundRoleAndWaitsForPartner()
        {
            SceneManager.LoadSceneAsync("Startup");
            yield return new TestUtilities.WaitForSceneLoad("Startup");
            yield return new TestUtilities.WaitForSceneLoad("MainMenu");
            yield return null;
            var connection = Object.FindAnyObjectByType<ConnectionManager>();
            Assert.AreEqual(2, connection.MaxConnectedPlayers);
            connection.StartHostIp("MNKI", "127.0.0.1", 7777);
            yield return new TestUtilities.WaitForSceneLoad("MonkeyKingdom");
            yield return new WaitForSeconds(1);
            Assert.IsTrue(NetworkManager.Singleton.IsHost);
            Assert.IsTrue(Hero.King && Hero.King.IsSpawned && Hero.King.IsOwner);
            Assert.IsFalse(Hero.King.Flying);
            Assert.IsFalse(Hero.Swan);
            Assert.IsNotNull(Camera.main);
            Assert.IsNotNull(Object.FindAnyObjectByType<Court>());
            Hero.King.ReadyRpc();
            yield return new WaitForSeconds(.5f);
            Assert.IsTrue(Hero.King.Ready.Value);
            Assert.AreEqual(0, Hero.King.Phase.Value);
            Assert.AreEqual(0, Hero.King.Units.Count);
            connection.RequestShutdown();
            yield return new TestUtilities.WaitForSceneLoad("MainMenu");
            yield return new WaitForSeconds(1);
            Assert.IsFalse(NetworkManager.Singleton.IsListening);
        }

        [UnityTearDown]
        public IEnumerator DestroySceneGameObjects()
        {
            foreach (var sceneGameObject in Object.FindObjectsByType<GameObject>())
                if (sceneGameObject) Object.DestroyImmediate(sceneGameObject);
            yield break;
        }
    }
}
