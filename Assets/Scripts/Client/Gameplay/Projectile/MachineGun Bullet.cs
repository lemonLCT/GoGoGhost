using UnityEngine;

namespace Bullet_Master_3D.Scripts.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(TrailRenderer))]
    public class Bullet : global::Bullet
    {
#pragma warning disable 0414
        [Header("Legacy Bullet Master 3D Settings")]
        [SerializeField, HideInInspector] private float RepulsiveForce = 150f;
        [SerializeField, HideInInspector] private float _defaultSpeed = 40f;
        [SerializeField, HideInInspector] private float _speedIncrease = 10f;
        [SerializeField, HideInInspector] private int _maxCollisionsCount = 5;
        [SerializeField, HideInInspector] private float _lifeTime = 4f;
#pragma warning restore 0414

        private TrailRenderer trailRenderer;
        private Rigidbody bulletRigidbody;

        private void Awake()
        {
            trailRenderer = GetComponent<TrailRenderer>();
            bulletRigidbody = GetComponent<Rigidbody>();
            ConfigureRigidbodyForProjectileMovement();
        }

        public override void OnPoolRent()
        {
            base.OnPoolRent();
            ConfigureRigidbodyForProjectileMovement();
            ResetTrail(true);
        }

        public override void OnPoolReturn()
        {
            StopRigidbody();
            ResetTrail(false);
            base.OnPoolReturn();
        }

        private void ConfigureRigidbodyForProjectileMovement()
        {
            if (bulletRigidbody == null)
            {
                return;
            }

            bulletRigidbody.useGravity = false;
            bulletRigidbody.isKinematic = true;
            StopRigidbody();
        }

        private void StopRigidbody()
        {
            if (bulletRigidbody == null || bulletRigidbody.isKinematic)
            {
                return;
            }

            bulletRigidbody.linearVelocity = Vector3.zero;
            bulletRigidbody.angularVelocity = Vector3.zero;
        }

        private void ResetTrail(bool emitting)
        {
            if (trailRenderer == null)
            {
                return;
            }

            trailRenderer.emitting = emitting;
            trailRenderer.Clear();
        }
    }
}
