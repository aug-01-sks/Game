using System;
using System.Collections;
using NUnit.Framework;
using Rpg.Adapters.Enemy;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rpg.Tests.PlayMode
{
    public sealed class BattleRestorePlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return LoadScene(GameSceneIds.Main.Value, 1);
        }

        [UnityTest]
        public IEnumerator PlayerPrepareIsSideEffectFreeAndCommitRestoresHealthPoseAndVelocity()
        {
            yield return LoadBattle();
            Type healthType = Type.GetType("PlayerHealth, Assembly-CSharp");
            Type adapterType = Type.GetType("Rpg.Adapters.Battle.PlayerBattleActorAdapter, Assembly-CSharp");
            Assert.That(healthType, Is.Not.Null);
            Assert.That(adapterType, Is.Not.Null);

            Component health = UnityEngine.Object.FindObjectOfType(healthType) as Component;
            Assert.That(health, Is.Not.Null);
            Rigidbody body = health.GetComponent<Rigidbody>();
            Assert.That(body, Is.Not.Null);
            var actor = (IBattleActorPort<ActorSnapshot>)Activator.CreateInstance(adapterType, health);
            Vector3 beforePosition = body.position;
            Vector3 restoredPosition = beforePosition + new Vector3(0.75f, 0f, -0.5f);
            body.velocity = new Vector3(4f, 5f, 6f);
            int restoredHealth = Math.Max(1, actor.MaximumHealth - 25);
            var snapshot = new ActorSnapshot(
                new PoseSnapshot(
                    new VectorValue(restoredPosition.x, restoredPosition.y, restoredPosition.z),
                    new RotationValue(0f, 0f, 0f, 2f)),
                restoredHealth);

            Assert.That(actor.TryPrepareRestore(snapshot, out IPreparedBattleActorRestore prepared), Is.True);
            Assert.That(body.position, Is.EqualTo(beforePosition));
            Assert.That(body.velocity, Is.EqualTo(new Vector3(4f, 5f, 6f)));

            Assert.That(prepared.Commit(), Is.True);
            Assert.That(body.position, Is.EqualTo(restoredPosition));
            Assert.That(body.velocity, Is.EqualTo(Vector3.zero));
            Assert.That(body.angularVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(body.rotation.w, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(actor.CaptureSnapshot().Health, Is.EqualTo(restoredHealth));
        }

        [UnityTest]
        public IEnumerator EnemyNavMeshPrepareDoesNotMoveAndPreparedWarpSucceeds()
        {
            yield return LoadBattle();
            NavMeshAgent agent = UnityEngine.Object.FindObjectOfType<NavMeshAgent>();
            Assert.That(agent, Is.Not.Null);
            Assert.That(agent.isOnNavMesh, Is.True);
            var navigation = new EnemyNavigationAdapter(agent, agent.transform);
            Vector3 before = agent.transform.position;
            Vector3 target = FindDistinctNavMeshPoint(agent, before);
            Quaternion rotation = Quaternion.Euler(0f, agent.transform.eulerAngles.y + 45f, 0f);
            var position = new EnemyPosition(target.x, target.y, target.z);
            var enemyRotation = new EnemyRotation(rotation.x, rotation.y, rotation.z, rotation.w);

            Assert.That(navigation.TryPrepareWarp(position, enemyRotation, out EnemyPosition prepared), Is.True);
            Assert.That(agent.transform.position, Is.EqualTo(before));
            Assert.That(navigation.TryWarp(prepared, enemyRotation), Is.True);
            Vector3 preparedVector = new Vector3(prepared.X, prepared.Y, prepared.Z);
            Assert.That(Vector3.Distance(agent.transform.position, preparedVector), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(agent.transform.position, before), Is.GreaterThan(0.05f));
            Assert.That(Quaternion.Angle(agent.transform.rotation, rotation), Is.LessThan(0.1f));
        }

        private static Vector3 FindDistinctNavMeshPoint(NavMeshAgent agent, Vector3 origin)
        {
            float offset = Mathf.Max(agent.radius, 0.5f);
            Vector3[] directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            foreach (Vector3 direction in directions)
            {
                Vector3 candidate = origin + direction * offset;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, offset, agent.areaMask) &&
                    Vector3.Distance(hit.position, origin) > 0.05f)
                {
                    return hit.position;
                }
            }

            Assert.Fail("Could not find a distinct NavMesh point near the BattleScene enemy.");
            return origin;
        }

        private static IEnumerator LoadBattle()
        {
            yield return LoadScene(GameSceneIds.Battle.Value, 2);
        }

        private static IEnumerator LoadScene(string sceneName, int settleFrames)
        {
            Time.timeScale = 1f;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!operation.isDone)
            {
                yield return null;
            }

            for (int frame = 0; frame < settleFrames; frame++)
            {
                yield return null;
            }
        }
    }
}
