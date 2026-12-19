using UnityEngine;

namespace Bearista.Art
{
    /// <summary>
    /// Drop-in bridge for Otter_Waiter.prefab:
    /// 1) Auto-drives Idle / Walk / Walk_Carry animations (even without touching PlayerController.cs!).
    /// 2) Exposes Drink_Socket and 1-line AttachDrink / DetachDrink helpers for PlayerInteraction.cs.
    /// </summary>
    [DisallowMultipleComponent]
    public class OtterAnimatorBridge : MonoBehaviour
    {
        [Header("References (Auto-assigned by BearistaArtAutoSetup)")]
        public Animator animator;
        public Transform drinkSocket;

        [Header("Auto Movement Detection")]
        [Tooltip("When true, automatically switches Idle <-> Walk/Walk_Carry by measuring world movement speed.")]
        public bool autoDetectMovement = true;
        public float walkSpeedThreshold = 0.08f;

        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");

        private Vector3 _lastPosition;
        private bool _isWalking;
        private bool _isCarrying;
        private Transform _heldDrink;

        public bool IsWalking => _isWalking;
        public bool IsCarrying => _isCarrying;
        public Transform HeldDrink => _heldDrink;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (drinkSocket == null)
            {
                drinkSocket = FindDeepChild(transform, "Drink_Socket");
            }
            _lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (autoDetectMovement && Time.deltaTime > 0.0001f)
            {
                Vector3 delta = transform.position - _lastPosition;
                delta.y = 0f;
                float planarSpeed = delta.magnitude / Time.deltaTime;
                SetMoving(planarSpeed > walkSpeedThreshold);
                _lastPosition = transform.position;
            }
        }

        /// <summary>
        /// Manually control walking animation state (disable autoDetectMovement if driving directly from PlayerController).
        /// </summary>
        public void SetMoving(bool walking)
        {
            if (_isWalking == walking) return;
            _isWalking = walking;
            if (animator != null)
            {
                animator.SetBool(IsWalkingHash, _isWalking);
            }
        }

        /// <summary>
        /// Switch between normal Walk and one-hand cup-carrying Walk_Carry.
        /// </summary>
        public void SetCarrying(bool carrying)
        {
            if (_isCarrying == carrying) return;
            _isCarrying = carrying;
            if (animator != null)
            {
                animator.SetBool(IsCarryingHash, _isCarrying);
            }
        }

        /// <summary>
        /// Parent a Coffee_Mug instance directly onto Drink_Socket at zero local offset and switch to carrying animation.
        /// </summary>
        public void AttachDrink(GameObject drinkObject)
        {
            if (drinkObject == null) return;
            if (drinkSocket == null)
            {
                drinkSocket = FindDeepChild(transform, "Drink_Socket");
            }
            Transform targetParent = drinkSocket != null ? drinkSocket : transform;
            drinkObject.transform.SetParent(targetParent, worldPositionStays: false);
            drinkObject.transform.localPosition = Vector3.zero;
            drinkObject.transform.localRotation = Quaternion.identity;
            _heldDrink = drinkObject.transform;
            SetCarrying(true);
        }

        /// <summary>
        /// Detach the currently held drink (e.g. when placing it onto a table or destroying it) and return to normal arms.
        /// </summary>
        public GameObject DetachDrink(bool destroyObject = false)
        {
            GameObject obj = _heldDrink != null ? _heldDrink.gameObject : null;
            if (_heldDrink != null)
            {
                _heldDrink.SetParent(null, worldPositionStays: true);
                if (destroyObject)
                {
                    Destroy(obj);
                    obj = null;
                }
                _heldDrink = null;
            }
            SetCarrying(false);
            return obj;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName) return child;
                Transform found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
