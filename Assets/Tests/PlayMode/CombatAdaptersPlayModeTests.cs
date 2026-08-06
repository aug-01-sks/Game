using System;
using System.Collections;
using NUnit.Framework;
using Rpg.Adapters.Player;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rpg.Tests.PlayMode
{
    public sealed class CombatAdaptersPlayModeTests
    {
        [Test]
        public void CompatibilityHitBox_DeserializesInheritedDamageField()
        {
            Type compatibilityType = Type.GetType("WeaponHitBoxDamage, Assembly-CSharp");
            Assert.That(compatibilityType, Is.Not.Null);

            var weapon = new GameObject("compatibility-hitbox-test");
            Component component = weapon.AddComponent(compatibilityType);
            JsonUtility.FromJsonOverwrite("{\"damage\":37}", component);

            Assert.That(((PlayerHitBoxAdapter)component).Damage, Is.EqualTo(37));
            UnityEngine.Object.DestroyImmediate(weapon);
        }

        [UnityTest]
        public IEnumerator MotorAdapter_AppliesRigidbodyMoveRotationAndImpulseAtPhysicsBoundary()
        {
            var player = new GameObject("motor-test");
            Rigidbody body = player.AddComponent<Rigidbody>();
            body.useGravity = false;
            var adapter = new PlayerMotorAdapter(body);

            adapter.Apply(new PlayerMotionCommand(2f, 0f, 1f, 0f, 180f, 3f, 0.02f));
            yield return new WaitForFixedUpdate();

            Assert.That(body.position.x, Is.GreaterThan(0f));
            Assert.That(body.velocity.y, Is.GreaterThan(0f));
            Assert.That(Vector3.Dot(body.rotation * Vector3.forward, Vector3.right), Is.GreaterThan(0.9f));
            UnityEngine.Object.Destroy(player);
        }

        [UnityTest]
        public IEnumerator HitBoxAdapter_ReportsOneSemanticHitForMultipleCollidersInOneSwing()
        {
            var weaponObject = new GameObject("weapon-test");
            var weaponBody = weaponObject.AddComponent<Rigidbody>();
            weaponBody.isKinematic = true;
            var trigger = weaponObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            var hitBox = weaponObject.AddComponent<PlayerHitBoxAdapter>();
            hitBox.ConfigureCollider(trigger);
            hitBox.ConfigureTargetLayers(1 << 3);

            var targetObject = new GameObject("target-test") { layer = 3 };
            var receiver = targetObject.AddComponent<DamageReceiverBehaviour>();
            var targetBody = targetObject.AddComponent<Rigidbody>();
            targetBody.isKinematic = true;
            targetObject.AddComponent<BoxCollider>();
            var child = new GameObject("second-collider") { layer = 3 };
            child.transform.SetParent(targetObject.transform, false);
            child.AddComponent<BoxCollider>();

            int hits = 0;
            hitBox.TargetEntered += _ => hits++;
            hitBox.BeginSwing();
            hitBox.SetDamageWindow(true);
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();

            Assert.That(hits, Is.EqualTo(1));
            Assert.That(receiver.IsDead, Is.False);
            Assert.That(hitBox.Damage, Is.EqualTo(20), "The migrated serialized damage baseline is 20.");
            UnityEngine.Object.Destroy(weaponObject);
            UnityEngine.Object.Destroy(targetObject);
        }

        private sealed class DamageReceiverBehaviour : MonoBehaviour, IDamageReceiver
        {
            public bool IsDead { get; private set; }
            public void TakeDamage(int damage) { }
        }
    }
}
