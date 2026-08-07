using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Rpg.Adapters.Battle;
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
            PlayerHealth health = UnityEngine.Object.FindObjectOfType<PlayerHealth>();
            Assert.That(health, Is.Not.Null);
            Rigidbody body = health.GetComponent<Rigidbody>();
            Assert.That(body, Is.Not.Null);
            var actor = new PlayerBattleActorAdapter(health);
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
        public IEnumerator ContinueThroughSceneBootstrapRestoresBothRealActorsBeforeOpeningGate()
        {
            yield return LoadBattle();
            ApplicationBootstrap application = ApplicationBootstrap.Ensure();
            PlayerHealth player = UnityEngine.Object.FindObjectOfType<PlayerHealth>();
            Enemy enemy = UnityEngine.Object.FindObjectOfType<Enemy>();
            EnemyStateMachine enemyState = enemy != null ? enemy.GetComponent<EnemyStateMachine>() : null;
            NavMeshAgent enemyAgent = enemy != null ? enemy.GetComponent<NavMeshAgent>() : null;
            Assert.That(player, Is.Not.Null);
            Assert.That(enemy, Is.Not.Null);
            Assert.That(enemyState, Is.Not.Null);
            Assert.That(enemyAgent, Is.Not.Null);

            var playerActor = new PlayerBattleActorAdapter(player);
            var enemyActor = new EnemyBattleActorAdapter(enemy, enemyState);
            ActorSnapshot playerBefore = playerActor.CaptureSnapshot();
            ActorSnapshot enemyBefore = enemyActor.CaptureSnapshot();
            VectorValue playerPosition = playerBefore.Pose.Position;
            Vector3 enemyTarget = FindDistinctNavMeshPoint(enemyAgent, enemyAgent.transform.position);
            var expectedPlayerPosition = new VectorValue(
                playerPosition.X + 0.75f,
                playerPosition.Y,
                playerPosition.Z - 0.5f);
            var expectedEnemyPosition = new VectorValue(enemyTarget.x, enemyTarget.y, enemyTarget.z);
            int expectedPlayerHealth = Math.Max(1, playerActor.MaximumHealth - 25);
            int expectedEnemyHealth = Math.Max(1, enemyActor.MaximumHealth - 25);
            var snapshot = new BattleSnapshot(
                GameSceneIds.Battle.Value,
                new ActorSnapshot(
                    new PoseSnapshot(expectedPlayerPosition, playerBefore.Pose.Rotation),
                    expectedPlayerHealth),
                new ActorSnapshot(
                    new PoseSnapshot(expectedEnemyPosition, enemyBefore.Pose.Rotation),
                    expectedEnemyHealth));

            string savePath = application.SaveService.SavePath;
            bool hadExistingSave = File.Exists(savePath);
            string existingSave = hadExistingSave ? File.ReadAllText(savePath) : null;
            try
            {
                Assert.That(application.SaveService.Save(snapshot), Is.True);
                application.Session.RequestContinue();

                yield return LoadScene(GameSceneIds.Battle.Value, 3);

                PlayerHealth restoredPlayer = UnityEngine.Object.FindObjectOfType<PlayerHealth>();
                Enemy restoredEnemy = UnityEngine.Object.FindObjectOfType<Enemy>();
                Assert.That(restoredPlayer, Is.Not.Null);
                Assert.That(restoredEnemy, Is.Not.Null);
                NavMeshAgent restoredEnemyAgent = restoredEnemy.GetComponent<NavMeshAgent>();
                Assert.That(restoredEnemyAgent, Is.Not.Null);
                Assert.That(restoredPlayer.CurrentHealth, Is.EqualTo(expectedPlayerHealth));
                Assert.That(restoredEnemy.CurrentHealth, Is.EqualTo(expectedEnemyHealth));
                Assert.That(
                    Vector2.Distance(
                        new Vector2(restoredPlayer.transform.position.x, restoredPlayer.transform.position.z),
                        new Vector2(expectedPlayerPosition.X, expectedPlayerPosition.Z)),
                    Is.LessThan(0.05f));
                Assert.That(
                    Vector3.Distance(restoredEnemy.transform.position, enemyTarget),
                    Is.LessThan(0.25f));
                Assert.That(restoredPlayer.GetComponent<Rigidbody>().velocity, Is.EqualTo(Vector3.zero));
                Assert.That(ApplicationBootstrap.Ensure().RuntimeGate.IsOpen, Is.True);
                var restoredNavigation = new EnemyNavigationAdapter(
                    restoredEnemyAgent,
                    restoredEnemy.transform);
                Assert.That(
                    restoredNavigation.TryReadPath(
                        out bool pathPending,
                        out float remainingDistance,
                        out _),
                    Is.True,
                    "Continue must restore a readable NavMesh path before AI is enabled.");
                Assert.That(pathPending || !float.IsInfinity(remainingDistance), Is.True);
            }
            finally
            {
                if (hadExistingSave)
                {
                    File.WriteAllText(savePath, existingSave);
                }
                else if (File.Exists(savePath))
                {
                    File.Delete(savePath);
                }

                application.Session.RequestNewGame();
            }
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

        [UnityTest]
        public IEnumerator PatrolDestinationResumesStoppedAgent()
        {
            yield return LoadBattle();
            NavMeshAgent agent = UnityEngine.Object.FindObjectOfType<NavMeshAgent>();
            Assert.That(agent, Is.Not.Null);
            Assert.That(agent.isOnNavMesh, Is.True);
            var navigation = new EnemyNavigationAdapter(agent, agent.transform);
            Vector3 home = agent.transform.position;

            navigation.EnterSafeState();
            Assert.That(agent.isStopped, Is.True);
            Assert.That(
                navigation.TrySetPatrolDestination(
                    new EnemyPosition(home.x, home.y, home.z),
                    8f),
                Is.True);
            Assert.That(agent.isStopped, Is.False);
            Assert.That(
                navigation.TryReadPath(out bool pathPending, out float remainingDistance, out _),
                Is.True,
                "A patrol destination must leave a readable path after resuming a stopped agent.");
            Assert.That(pathPending || !float.IsInfinity(remainingDistance), Is.True);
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
