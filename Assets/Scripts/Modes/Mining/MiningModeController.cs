using Astrodiver.Persistence;
using Astrodiver.Unlocks;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astrodiver.Modes.Mining
{
    public class MiningModeController : MonoBehaviour
    {
        private MiningModeData _data;

        [Header("Detect Settings")]
        [Tooltip("레이저·이펙트가 나가는 지점. 손(Hand) 기준 로컬 위치로 오프셋을 정한다.")]
        [SerializeField] private Transform _shootOrigin;
        [SerializeField] private MiningLaserBeam _laserBeam;
        [SerializeField] private MiningChargeParticles _chargeParticles;
        [SerializeField] private MiningLaserPalette _visualPalette;
        [SerializeField] private MiningParticleEffects _particleEffects;
        [SerializeField] private LayerMask _targetLayer;
        [Tooltip("첫 목표 탐색 시 수행하는 CircleCast의 반지름")]
        [SerializeField, Min(0.01f)] private float _initialCastRadius = 0.05f;

        [Header("Charge UI")]
        [SerializeField] private MiningChargeUI _chargeUI;

        private readonly MiningTargeting _targeting = new();
        private IAimSource _aimSource;
        private readonly List<MiningHit> _currentTargetList = new();
        private readonly List<Vector2> _beamPoints = new();

        private float _attackTickTimer;
        private float _chargeTimer;
        private float _chargedRetentionTimer;
        private int _remainingAmmo;

        // 상태 머신
        private enum ChargeState
        {
            Uncharged,
            Charging,
            Charged
        }
        public bool isAttacking; // 외부 제어 상태
        [SerializeField] private ChargeState _chargeState = ChargeState.Uncharged; // 내부 제어 상태
        public bool IsSwitchable => !isAttacking;
        public int RemainingAmmo => _remainingAmmo;
        public int TotalAmmo => Mathf.Max(0, _data.ammoCapacity);
        public bool HasAmmo => _remainingAmmo > 0;
        public event Action<int, int> AmmoChanged;

        /// <summary>
        /// 레이저 해금 여부. 해금 전에는 드릴 모드로, 빔 없이 타점 이펙트만 보여준다.
        /// 판정·피해·연쇄는 모드와 무관하게 동일하게 동작하며, 이 값은 표현에만 쓴다.
        /// </summary>
        public bool IsLaserMode
        {
            get
            {
                GameDataManager manager = GameDataManager.Instance;
                return manager?.RuntimeData != null &&
                       manager.RuntimeData.Unlocks.IsUnlocked(UnlockId.MiningLaser);
            }
        }

        /// <summary>
        /// 탐색 기준(손 궤도 중심 + 손 방향)을 지정한다. 지정되지 않으면 발사 지점(손끝) 기준으로 동작한다.
        /// </summary>
        public void SetAimSource(IAimSource aimSource) => _aimSource = aimSource;

        private Vector2 AimOrigin => _aimSource != null ? _aimSource.AimOrigin : (Vector2)_shootOrigin.position;
        private Vector2 AimDirection => _aimSource != null ? _aimSource.AimDirection : (Vector2)_shootOrigin.up;

        /// <summary>
        /// 궤도 중심에서 탐색하는 거리. 사거리는 손에서부터 체감되도록 중심~손 거리를 더한다.
        /// </summary>
        private float CastRange => (_aimSource != null ? _aimSource.HandReach : 0f) + _data.AttackRange;

        private void Start()
        {
            _data = GameDataManager.Instance.GetMiningMode();
            _remainingAmmo = TotalAmmo;

            if (_visualPalette != null) _visualPalette.ApplyTo(_laserBeam);
            if (_chargeParticles != null) _chargeParticles.ApplyPalette(_visualPalette);
            if (_particleEffects != null) _particleEffects.Initialize(_visualPalette, _data.chainCount + 1);

            PublishAmmoChanged();
        }

        private void Update()
        {
            if (_chargeState != ChargeState.Charged || !isAttacking || !HasAmmo)
            {
                HideAttackEffects();
                if (_particleEffects != null) _particleEffects.HideAll();
            }

            switch (_chargeState)
            {
                case ChargeState.Uncharged:
                    if (isAttacking && HasAmmo)
                    {
                        _chargeTimer = _data.ChargeTime;
                        _chargeState = ChargeState.Charging;
                    }
                    break;

                case ChargeState.Charging:
                    if (isAttacking && HasAmmo)
                    {
                        _chargeTimer -= Time.deltaTime * _data.ChargeSpeedMultiplier;
                        if (_chargeTimer < 0f)
                        {
                            _chargedRetentionTimer = _data.chargedRetentionTime;
                            _attackTickTimer = 0f;
                            _chargeState = ChargeState.Charged;
                        }
                    }
                    else _chargeState = ChargeState.Uncharged;
                    break;

                case ChargeState.Charged:
                    if (isAttacking && HasAmmo)
                    {
                        // 타격 대상 설정
                        SetTarget();

                        // 시각 효과 설정
                        DrawAttackEffect();
                        if (_particleEffects != null)
                        {
                            _particleEffects.SetMuzzleFiring(IsLaserMode, _shootOrigin);
                            _particleEffects.SetImpactTargets(_currentTargetList);
                        }

                        _chargedRetentionTimer = _data.chargedRetentionTime;
                        _attackTickTimer -= Time.deltaTime * _data.TickSpeedMultiplier;

                        if (_attackTickTimer < 0f)
                        {
                            _attackTickTimer = _data.tickInterval;
                            _remainingAmmo = Mathf.Max(0, _remainingAmmo - 1);
                            PublishAmmoChanged();
                            ResolveAttack();

                            if (!HasAmmo)
                            {
                                isAttacking = false;
                                _chargeState = ChargeState.Uncharged;
                            }
                        }
                    }
                    else
                    {
                        _chargedRetentionTimer -= Time.deltaTime;
                        if (_chargedRetentionTimer < 0f)
                        {
                            _chargeState = ChargeState.Uncharged;
                        }
                    }
                    break;
            }

            UpdateChargeVisuals();
        }

        private void UpdateChargeVisuals()
        {
            bool isCharging = _chargeState == ChargeState.Charging && isAttacking && HasAmmo;
            float progress = _data.ChargeTime <= Mathf.Epsilon
                ? 1f
                : 1f - Mathf.Clamp01(_chargeTimer / _data.ChargeTime);

            if (_chargeParticles != null) _chargeParticles.SetCharging(isCharging, progress);
            if (_chargeUI != null) _chargeUI.SetCharging(isCharging, progress);
        }

        private void PublishAmmoChanged()
        {
            AmmoChanged?.Invoke(RemainingAmmo, TotalAmmo);
        }

        private void ResolveAttack()
        {
            AttackTarget();
            if (_particleEffects != null)
            {
                _particleEffects.SetImpactTargets(_currentTargetList);
                _particleEffects.EmitImpactBursts(_currentTargetList);
            }
            DrawAttackEffect();
        }

        /// <summary>
        /// 공격 대상을 탐색
        /// </summary>
        private void SetTarget()
        {
            _currentTargetList.Clear();
            // 손끝은 벽 너머로 들어갈 수 있으므로, 손 궤도 중심에서
            // 손이 뻗은 방향으로 탐색해 가장 가까운 타일을 놓치지 않도록 한다.
            if (_shootOrigin == null || !_targeting.TryFindFirstTarget(
                    AimOrigin, AimDirection, _initialCastRadius,
                    CastRange, _targetLayer, out MiningHit first)) return;

            _currentTargetList.Add(first);
            for (int i = 0; i < _data.chainCount; i++)
            {
                if (!_targeting.TryFindNextMiningTarget(_currentTargetList[^1],
                        _data.ChainDetectRange, _targetLayer, _currentTargetList, out MiningHit next)) break;
                _currentTargetList.Add(next);
            }
        }

        private void AttackTarget()
        {
            // The full chain is selected before damage changes any cell/collider.
            for (int i = 0; i < _currentTargetList.Count; i++)
            {
                MiningHit target = _currentTargetList[i];
                if (target.Map == null) continue;
                float damageRate = Mathf.Pow(_data.ChainedDamageRate, i);
                int currentDamage = Mathf.RoundToInt(_data.tickDamage * damageRate);
                target.Map.TryApplyMiningDamage(target.Cell, currentDamage, out _);
            }
        }
        private void DrawAttackEffect()
        {
            if (!IsLaserMode)
            {
                HideAttackEffects();
                return;
            }

            if (_laserBeam == null || _shootOrigin == null) return;

            // 판정은 손 궤도 중심 기준이지만, 빔은 항상 손끝에서 시작해 타점과 연쇄 대상을 차례로 잇는다.
            _beamPoints.Clear();
            _beamPoints.Add(_shootOrigin.position);
            if (_currentTargetList.Count == 0)
            {
                _beamPoints.Add(AimOrigin + AimDirection * CastRange);
            }
            else
            {
                for (int i = 0; i < _currentTargetList.Count; i++)
                {
                    _beamPoints.Add(_currentTargetList[i].CellCenter);
                }
            }

            _laserBeam.Show(_beamPoints);
        }

        private void HideAttackEffects()
        {
            if (_laserBeam != null) _laserBeam.Hide();
        }

        private void OnDisable()
        {
            _currentTargetList.Clear();
            HideAttackEffects();
            if (_particleEffects != null) _particleEffects.HideAll();
        }
    }

    [Serializable]
    public struct MiningModeData
    {
        [Header("Ammo Settings")]
        [Tooltip("Maximum number of attack ticks available during one exploration session.")]
        [Min(0)] public int ammoCapacity;

        [Header("Charge Settings")]
        [Tooltip("최초 발사 시까지 필요한 충전 시간")]
        [Min(0f)] public float baseChargeTime;
        [Tooltip("충전 타이머가 흐르는 속도 배율 (1 = 기본 속도)")]
        [Min(0f)] public float chargeSpeedMultiplier;
        [Tooltip("충전 상태가 유지되는 시간")]
        [Min(0f)] public float chargedRetentionTime;

        [Header("Attack Settings")]
        [Tooltip("매 틱 당 입히는 피해량")]
        [Min(0)] public int tickDamage;
        [Tooltip("공격 키 홀드 시 타격 수행 간격")]
        [Range(0.1f, 1f)] public float tickInterval;
        [Tooltip("Attack tick timer speed multiplier (1 = base speed)")]
        [Min(0f)] public float tickSpeedMultiplier;
        [Tooltip("최초 목표 탐지 거리 (손에서부터의 거리. 실제 CircleCast는 궤도 중심에서 손까지 거리를 더해 수행)")]
        [Min(0.1f)] public float baseAttackRange;
        [Min(0f)] public float attackRangeRatio;

        [Header("Chaining Settings")]
        [Tooltip("첫 타격 이후 연쇄 가능한 최대 횟수")]
        [Min(0)] public int chainCount;
        [Tooltip("매 연쇄 당 변화되는 피해량 비율: 초기엔 감소하지만, 후반엔 오히려 증가하도록 설계")]
        [Min(0.4f)] public float chainedDamageRate;
        [Min(0f)] public float chainedDamageRateRatio;
        [Tooltip("연쇄 대상 탐색 거리")]
        [Min(0.1f)] public float baseChainRange;
        [Min(0f)] public float chainRangeRatio;

        public float ChargeTime => Mathf.Max(0f, baseChargeTime);
        public float ChargeSpeedMultiplier => Mathf.Max(0f, chargeSpeedMultiplier);
        public float TickSpeedMultiplier => Mathf.Max(0f, tickSpeedMultiplier);
        public float AttackRange => Mathf.Max(0f, baseAttackRange * attackRangeRatio);
        public float ChainedDamageRate =>
            Mathf.Max(0f, chainedDamageRate * chainedDamageRateRatio);
        public float ChainDetectRange =>
            Mathf.Max(0f, baseChainRange * chainRangeRatio);
    }
}
