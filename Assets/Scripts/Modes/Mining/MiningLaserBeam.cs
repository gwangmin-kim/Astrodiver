using System.Collections.Generic;
using UnityEngine;

namespace Astrodiver.Modes.Mining
{
    /// <summary>
    /// 손끝 → 첫 타점 → 연쇄 타점들을 잇는 레이저를 메시 하나로 그린다.
    /// CPU는 흔들림이 적용된 중심선과 폭 정보만 만들고, 색·글로우·흐름·떨림·픽셀화는 셰이더가 처리한다.
    /// 판정과는 독립적인 순수 표현 컴포넌트.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MiningLaserBeam : MonoBehaviour
    {
        private const float MinSegmentLength = 0.0001f;

        private static readonly int _innerColorId = Shader.PropertyToID("_InnerColor");
        private static readonly int _middleColorId = Shader.PropertyToID("_MiddleColor");
        private static readonly int _outlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int _glowIntensityId = Shader.PropertyToID("_GlowIntensity");
        private static readonly int _coreRatioId = Shader.PropertyToID("_CoreRatio");
        private static readonly int _middleRatioId = Shader.PropertyToID("_MiddleRatio");
        private static readonly int _glowExtentId = Shader.PropertyToID("_GlowExtent");
        private static readonly int _glowAlphaId = Shader.PropertyToID("_GlowAlpha");
        private static readonly int _edgeSoftnessId = Shader.PropertyToID("_EdgeSoftness");
        private static readonly int _impactBulgeId = Shader.PropertyToID("_ImpactBulge");
        private static readonly int _impactRadiusId = Shader.PropertyToID("_ImpactRadius");
        private static readonly int _flickerAmountId = Shader.PropertyToID("_FlickerAmount");
        private static readonly int _flickerSpeedId = Shader.PropertyToID("_FlickerSpeed");
        private static readonly int _flowScaleId = Shader.PropertyToID("_FlowScale");
        private static readonly int _flowSpeedId = Shader.PropertyToID("_FlowSpeed");
        private static readonly int _flowStrengthId = Shader.PropertyToID("_FlowStrength");
        private static readonly int _pixelsPerUnitId = Shader.PropertyToID("_PixelsPerUnit");

        [Header("Style")]
        [Tooltip("시작 스타일. 런타임에는 SetStyle로 교체할 수 있다.")]
        [SerializeField] private MiningLaserStyleProfile _defaultStyle;

        [Header("Sorting")]
        [SerializeField] private string _sortingLayerName = "Player";
        [SerializeField] private int _sortingOrder = 10;

        private MeshFilter _meshFilter;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private MaterialPropertyBlock _properties;
        private MiningLaserStyle _style = MiningLaserStyle.Default;
        private MiningLaserPalette _palette;
        private bool _initialized;
        private float _noiseSeed;

        private readonly List<Sample> _samples = new();
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector2> _uv0 = new();
        private readonly List<Vector3> _uv1 = new();
        private readonly List<Vector2> _uv2 = new();
        private readonly List<int> _triangles = new();

        private struct Sample
        {
            public Vector2 position;
            public float along;
            public float halfWidth;
            public float brightness;
            public float nodeDistance;
        }

        public MiningLaserStyle Style => _style;
        public bool IsVisible => _renderer != null && _renderer.enabled;

        private void Awake()
        {
            EnsureInitialized();
            Hide();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void OnDisable()
        {
            Hide();
        #if UNITY_EDITOR
            MiningLaserStyleProfile.EditorChanged -= HandleProfileChanged;
        #endif
        }

        /// <summary>레이저 모양·움직임을 교체한다. 업그레이드 단계별 스타일 적용에 사용.</summary>
        public void SetStyle(in MiningLaserStyle style)
        {
            EnsureInitialized();
            _style = style;
            PushProperties();
        }

        public void ApplyPalette(MiningLaserPalette palette)
        {
            EnsureInitialized();
            _palette = palette;
            PushProperties();
        }

        /// <summary>
        /// points[0]은 발사 지점(손끝), 이후는 첫 타점과 연쇄 타점(월드 좌표).
        /// 발사 지점은 고정되고, 타점 쪽은 폭이 부풀어 타격 위치를 강조한다.
        /// </summary>
        public void Show(IReadOnlyList<Vector2> points)
        {
            EnsureInitialized();
            if (!BuildMesh(points))
            {
                Hide();
                return;
            }

            _renderer.enabled = true;
        }

        public void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _meshFilter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _renderer.sortingLayerName = _sortingLayerName;
            _renderer.sortingOrder = _sortingOrder;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;

            _mesh = new Mesh { name = "Mining Laser Beam" };
            _mesh.MarkDynamic();
            _meshFilter.sharedMesh = _mesh;

            _properties = new MaterialPropertyBlock();
            _noiseSeed = Random.Range(0f, 1000f);
            if (_defaultStyle != null) _style = _defaultStyle.Style;
            PushProperties();
        }

        /// <summary>
        /// 구간(손끝→타점, 타점→다음 타점)마다 양 끝이 둥근 캡슐을 하나씩 만든다.
        /// 꺾이는 지점에서는 두 캡슐의 둥근 끝이 겹쳐 자연스럽게 이어지고, 겹친 글로우가 타점을 강조한다.
        /// </summary>
        private bool BuildMesh(IReadOnlyList<Vector2> points)
        {
            _vertices.Clear();
            _uv0.Clear();
            _uv1.Clear();
            _uv2.Clear();
            _triangles.Clear();
            if (points == null || points.Count < 2) return false;

            float baseHalfWidth = _style.width * 0.5f;
            float spacing = Mathf.Max(0.02f, _style.sampleSpacing);
            float padding = _style.pixelsPerUnit > 0f ? 1f / _style.pixelsPerUnit : 0f;
            float geometryScale =
                (1f + _style.impactBulge) * (1f + _style.flickerAmount) * (1f + _style.glowExtent);
            float time = Time.time;
            float along = 0f;

            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 start = points[i];
                Vector2 delta = points[i + 1] - start;
                float length = delta.magnitude;
                if (length < MinSegmentLength) continue;

                Vector2 direction = delta / length;
                Vector2 normal = new(-direction.y, direction.x);
                // 첫 구간(손끝 → 첫 타점)과 첫 연쇄는 같은 굵기로 두고, 이후 연쇄부터 줄어든다.
                float startHalfWidth = baseHalfWidth * ChainFactor(_style.chainWidthFalloff, i);
                float endHalfWidth = baseHalfWidth * ChainFactor(_style.chainWidthFalloff, i + 1);
                float startBrightness = ChainFactor(_style.chainBrightnessFalloff, i);
                float endBrightness = ChainFactor(_style.chainBrightnessFalloff, i + 1);

                _samples.Clear();
                int count = Mathf.Max(1, Mathf.CeilToInt(length / spacing));
                for (int k = 0; k <= count; k++)
                {
                    float t = (float)k / count;
                    float distance = length * t;
                    // 양 끝(손끝, 타점)은 고정하고 가운데만 흔든다.
                    float envelope = Mathf.Sin(Mathf.PI * t);
                    float offset = _style.wobbleAmplitude * envelope * Wobble(along + distance, time);

                    _samples.Add(new Sample
                    {
                        position = start + delta * t + normal * offset,
                        along = distance,
                        halfWidth = Mathf.Lerp(startHalfWidth, endHalfWidth, t),
                        brightness = Mathf.Lerp(startBrightness, endBrightness, t),
                        // 발사 지점은 타점이 아니므로 첫 구간은 끝점 쪽 거리만 사용한다.
                        nodeDistance = i == 0 ? length - distance : Mathf.Min(distance, length - distance),
                    });
                }

                AppendCapsule(direction, length, along, geometryScale, padding);
                along += length;
            }

            if (_vertices.Count == 0) return false;

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uv0);
            _mesh.SetUVs(1, _uv1);
            _mesh.SetUVs(2, _uv2);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
            return true;
        }

        private static float ChainFactor(float falloff, int pointIndex)
        {
            return Mathf.Pow(falloff, Mathf.Max(0, pointIndex - 1));
        }

        private float Wobble(float along, float time)
        {
            float phase = along * _style.wobbleFrequency - time * _style.wobbleSpeed;
            float wave = Mathf.Sin(phase * Mathf.PI * 2f);
            float noise = Mathf.PerlinNoise(phase + _noiseSeed, _noiseSeed * 0.37f + time * 0.5f) * 2f - 1f;
            return Mathf.Lerp(wave, noise, _style.wobbleNoise);
        }

        /// <summary>현재 _samples(한 구간)를 양 끝 캡을 포함한 띠 메시로 추가한다.</summary>
        private void AppendCapsule(Vector2 direction, float length, float flowOffset,
            float geometryScale, float padding)
        {
            int count = _samples.Count;
            int firstVertex = _vertices.Count;

            // 시작 캡: 구간 뒤쪽으로 연장해 둥근 끝을 셰이더가 그릴 공간을 만든다.
            Sample startCap = _samples[0];
            float startExtent = startCap.halfWidth * geometryScale + padding;
            startCap.position -= direction * startExtent;
            startCap.along -= startExtent;
            AddVertexPair(startCap, direction, length, flowOffset, geometryScale, padding);

            for (int i = 0; i < count; i++)
            {
                Vector2 previous = _samples[Mathf.Max(0, i - 1)].position;
                Vector2 next = _samples[Mathf.Min(count - 1, i + 1)].position;
                Vector2 tangent = (next - previous).normalized;
                if (tangent.sqrMagnitude < 0.5f) tangent = direction;
                AddVertexPair(_samples[i], tangent, length, flowOffset, geometryScale, padding);
            }

            Sample endCap = _samples[count - 1];
            float endExtent = endCap.halfWidth * geometryScale + padding;
            endCap.position += direction * endExtent;
            endCap.along += endExtent;
            endCap.nodeDistance = 0f;
            AddVertexPair(endCap, direction, length, flowOffset, geometryScale, padding);

            int pairCount = (_vertices.Count - firstVertex) / 2;
            for (int i = 0; i < pairCount - 1; i++)
            {
                int a = firstVertex + i * 2;
                _triangles.Add(a);
                _triangles.Add(a + 1);
                _triangles.Add(a + 2);
                _triangles.Add(a + 1);
                _triangles.Add(a + 3);
                _triangles.Add(a + 2);
            }
        }

        private void AddVertexPair(in Sample sample, Vector2 tangent, float segmentLength,
            float flowOffset, float geometryScale, float padding)
        {
            Vector2 normal = new(-tangent.y, tangent.x);
            float halfExtent = sample.halfWidth * geometryScale + padding;
            Vector2 offset = normal * halfExtent;
            float z = transform.position.z;

            // 손 반전(scale.x = -1)과 회전을 포함한 부모 변환을 그대로 되돌려 로컬 좌표로 넣는다.
            _vertices.Add(transform.InverseTransformPoint(new Vector3(
                sample.position.x + offset.x, sample.position.y + offset.y, z)));
            _vertices.Add(transform.InverseTransformPoint(new Vector3(
                sample.position.x - offset.x, sample.position.y - offset.y, z)));

            _uv0.Add(new Vector2(sample.along, halfExtent));
            _uv0.Add(new Vector2(sample.along, -halfExtent));
            // x: 구간 길이(캡 판정), y: 본체 반폭, z: 흐름 위상 오프셋(구간이 나뉘어도 흐름이 이어지도록)
            Vector3 shape = new(segmentLength, sample.halfWidth, flowOffset);
            _uv1.Add(shape);
            _uv1.Add(shape);
            Vector2 extra = new(sample.nodeDistance, sample.brightness);
            _uv2.Add(extra);
            _uv2.Add(extra);
        }

        private void PushProperties()
        {
            if (_renderer == null || _properties == null) return;

            _renderer.GetPropertyBlock(_properties);
            if (_palette != null)
            {
                _properties.SetColor(_innerColorId, _palette.InnerColor);
                _properties.SetColor(_middleColorId, _palette.MiddleColor);
                _properties.SetColor(_outlineColorId, _palette.OutlineColor);
                _properties.SetFloat(_glowIntensityId, _palette.GlowIntensity);
            }

            _properties.SetFloat(_coreRatioId, _style.coreRatio);
            _properties.SetFloat(_middleRatioId, Mathf.Max(_style.coreRatio, _style.middleRatio));
            _properties.SetFloat(_glowExtentId, _style.glowExtent);
            _properties.SetFloat(_glowAlphaId, _style.glowAlpha);
            _properties.SetFloat(_edgeSoftnessId, _style.edgeSoftness);
            _properties.SetFloat(_impactBulgeId, _style.impactBulge);
            _properties.SetFloat(_impactRadiusId, Mathf.Max(0.01f, _style.impactRadius));
            _properties.SetFloat(_flickerAmountId, _style.flickerAmount);
            _properties.SetFloat(_flickerSpeedId, _style.flickerSpeed);
            _properties.SetFloat(_flowScaleId, _style.flowScale);
            _properties.SetFloat(_flowSpeedId, _style.flowSpeed);
            _properties.SetFloat(_flowStrengthId, _style.flowStrength);
            _properties.SetFloat(_pixelsPerUnitId, _style.pixelsPerUnit);
            _renderer.SetPropertyBlock(_properties);
        }

    #if UNITY_EDITOR
        // 플레이 중 기본 스타일 에셋 값을 바꾸면 바로 반영해 튜닝할 수 있게 한다.
        private void OnEnable()
        {
            MiningLaserStyleProfile.EditorChanged += HandleProfileChanged;
        }

        private void HandleProfileChanged(MiningLaserStyleProfile profile)
        {
            if (!Application.isPlaying || !_initialized || profile != _defaultStyle) return;
            _style = profile.Style;
            PushProperties();
        }
    #endif
    }
}
