using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rpg.Adapters.Enemy;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Rpg.Tests.PlayMode
{
    public sealed class EnemyAdaptersPlayModeTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject createdObject in createdObjects)
            {
                if (createdObject != null)
                {
                    Object.DestroyImmediate(createdObject);
                }
            }

            createdObjects.Clear();
        }

        [Test]
        public void NavigationAdapter_RejectsAgentThatIsNotOnNavMeshWithoutCallingInvalidApis()
        {
            var enemy = new GameObject("enemy-nav-invalid-test");
            createdObjects.Add(enemy);
            NavMeshAgent agent = enemy.AddComponent<NavMeshAgent>();
            var adapter = new EnemyNavigationAdapter(agent, enemy.transform);
            var position = new EnemyPosition(2f, 0f, 3f);
            var rotation = new EnemyRotation(0f, 0f, 0f, 1f);

            Assert.That(adapter.IsReady, Is.False);
            Assert.That(adapter.TrySetDestination(position), Is.False);
            Assert.That(adapter.TrySetPatrolDestination(position, 8f), Is.False);
            Assert.That(adapter.TrySetStopped(true), Is.False);
            Assert.That(adapter.TryPrepareWarp(position, rotation, out _), Is.False);
            Assert.That(adapter.TryWarp(position, rotation), Is.False);
            Assert.DoesNotThrow(adapter.EnterSafeState);

        }

        [UnityTest]
        public IEnumerator DeathCleanup_DisablesTickColliderAndGravityAndCanBeRestored()
        {
            var enemy = new GameObject("enemy-death-cleanup-test");
            createdObjects.Add(enemy);
            BoxCollider collider = enemy.AddComponent<BoxCollider>();
            Rigidbody body = enemy.AddComponent<Rigidbody>();
            body.useGravity = true;
            EnemyLifecycleAdapter lifecycle = enemy.AddComponent<EnemyLifecycleAdapter>();
            lifecycle.Configure(collider, body, true);

            int ticks = 0;
            lifecycle.TickRequested += _ => ticks++;
            yield return null;
            Assert.That(ticks, Is.GreaterThan(0));

            lifecycle.SetDead(true);
            int frozenTicks = ticks;
            yield return null;
            Assert.That(ticks, Is.EqualTo(frozenTicks));
            Assert.That(collider.enabled, Is.False);
            Assert.That(body.useGravity, Is.False);

            lifecycle.SetDead(false);
            Assert.That(collider.enabled, Is.True);
            Assert.That(body.useGravity, Is.True);

        }
    }
}
