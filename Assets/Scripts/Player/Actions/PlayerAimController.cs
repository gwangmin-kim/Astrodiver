using Astrodiver.Modes;
using Astrodiver.Player;
using UnityEngine;

namespace Astrodiver.Player.Actions
{
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerAimController : MonoBehaviour, IAimSource
    {
        [Header("Required Components")]
        [SerializeField] private PlayerInputHandler _inputHandler;

        [Header("Body Orientation Settings")]
        [SerializeField] private Transform _bodyTransform;

        [Header("Hand Movement Settings")]
        [SerializeField] private Transform _handTransform;
        [SerializeField] private Vector2 _handOffset;
        [SerializeField] private float _handRange;
        [Tooltip("손의 회전·뻗는 거리가 목표를 따라가는 시간")]
        [SerializeField] private float _handDampingTime;
        [Tooltip("손 궤도 중심이 몸 이동을 따라가는 시간. 0이면 몸에 붙어 움직인다.")]
        [SerializeField, Min(0f)] private float _handFollowDampingTime = 0.1f;

        // SmoothDamp 내부 계산용 변수
        private Vector2 _smoothDampCenterVelocity;
        private float _smoothDampReachVelocity;
        private float _smoothDampAngleVelocity;
        private Vector2 _orbitCenter;
        private float _handReach;

        /// <summary>Hand Offset이 적용된 실제 몸 중심.</summary>
        private Vector2 BodyCenter => (Vector2)transform.position + _handOffset;

        /// <summary>
        /// 손 궤도의 중심이자 조준 판정 기준점. 몸 중심을 부드럽게 따라가므로,
        /// 이동 중에도 판정 직선이 화면의 손과 일치한다.
        /// </summary>
        public Vector2 AimOrigin => _orbitCenter;

        /// <summary>손이 실제로 향하고 있는 방향. 화면에 보이는 손 방향과 일치한다.</summary>
        public Vector2 AimDirection => _handTransform.up;

        /// <summary>궤도 중심에서 손까지의 거리. 손은 항상 AimOrigin + AimDirection * HandReach 에 있다.</summary>
        public float HandReach => _handReach;

        private void Awake()
        {
            if (_inputHandler == null) _inputHandler = GetComponent<PlayerInputHandler>();
            SnapHandToBody();
        }

        /// <summary>순간이동 등으로 손이 몸을 쫓아 날아가지 않도록 궤도 중심을 즉시 몸에 맞춘다.</summary>
        public void SnapHandToBody()
        {
            _orbitCenter = BodyCenter;
            _smoothDampCenterVelocity = Vector2.zero;
            _handReach = Vector2.Distance(_handTransform.position, _orbitCenter);
        }

        private void Update()
        {
            Vector2 aimInput = _inputHandler.AimInput;
            SetHeadingDirection(aimInput);
            SetHandTransform(aimInput, Time.deltaTime);
        }

        private void SetHeadingDirection(Vector2 aimInput)
        {
            float scaleX = (aimInput.x >= 0f) ? 1f : -1f;
            Vector3 nextScale = new(scaleX, 1f, 1f);
            _bodyTransform.localScale = nextScale;
            _handTransform.localScale = nextScale;
        }

        /// <summary>
        /// 궤도 중심(몸을 부드럽게 따라감)·각도·뻗은 거리를 각각 보간하고, 손 위치는 그 셋으로 계산한다.
        /// 판정도 같은 값(AimOrigin, AimDirection, HandReach)을 쓰므로, 마우스를 빠르게 돌리거나
        /// 이동 중이어도 레이저와 판정 방향이 손과 함께 부드럽게 움직인다.
        /// </summary>
        private void SetHandTransform(Vector2 aimInput, float deltaTime)
        {
            _orbitCenter = _handFollowDampingTime > 0f
                ? Vector2.SmoothDamp(
                    _orbitCenter,
                    BodyCenter,
                    ref _smoothDampCenterVelocity,
                    _handFollowDampingTime,
                    Mathf.Infinity,
                    deltaTime)
                : BodyCenter;

            float targetReach = _handRange * Mathf.Min(1f, aimInput.magnitude);
            _handReach = Mathf.SmoothDamp(
                _handReach,
                targetReach,
                ref _smoothDampReachVelocity,
                _handDampingTime,
                Mathf.Infinity,
                deltaTime
            );

            float nextAngle = _handTransform.eulerAngles.z;
            if (aimInput.sqrMagnitude > 0.000001f)
            {
                float targetAngle = Mathf.Atan2(aimInput.y, aimInput.x) * Mathf.Rad2Deg - 90f;
                nextAngle = Mathf.SmoothDampAngle(
                    nextAngle,
                    targetAngle,
                    ref _smoothDampAngleVelocity,
                    _handDampingTime,
                    Mathf.Infinity,
                    deltaTime
                );
            }

            Quaternion nextRotation = Quaternion.Euler(0f, 0f, nextAngle);
            Vector2 direction = nextRotation * Vector2.up;
            Vector2 nextPosition = _orbitCenter + direction * _handReach;

            _handTransform.SetPositionAndRotation(nextPosition, nextRotation);
        }

    #if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.skyBlue;
            Gizmos.DrawWireSphere(transform.position + (Vector3)_handOffset, _handRange);
        }
    #endif
    }
}
