using Astrodiver.Definitions;
using Astrodiver.Rendering;
using Astrodiver.Stages.Generation;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astrodiver.Stages
{
    /// <summary>
    /// 스테이지의 정체성과 구성 정보. 맵 생성 방식은 GenerationProfile 에셋이 정하고,
    /// 생성 로직은 StageGenerator가 담당한다.
    /// </summary>
    [CreateAssetMenu(
        fileName = "StageDefinition",
        menuName = "Astrodiver/Stage/Stage Definition")]
    public sealed class StageDefinition : GameDefinition
    {
        [Header("Generation")]
        [SerializeField] private StageGenerationProfile _generationProfile;

        [Header("Presentation")]
        [SerializeField] private SpaceBackgroundProfile _spaceBackgroundProfile;

        [Header("Physics")]
        [SerializeField] private float _gravityScale = 1f;

        public string StageId => Id;
        public StageGenerationProfile GenerationProfile => _generationProfile;
        public SpaceBackgroundProfile SpaceBackgroundProfile => _spaceBackgroundProfile;
        public float GravityScale => _gravityScale;

        public bool TryValidate(out string error)
        {
            List<string> errors = new();
            if (string.IsNullOrWhiteSpace(Id))
            {
                errors.Add($"Stage definition '{name}' has an empty stage id.");
            }

            if (float.IsNaN(_gravityScale) ||
                float.IsInfinity(_gravityScale) ||
                _gravityScale <= 0f)
            {
                errors.Add("Gravity scale must be a finite value greater than zero.");
            }

            if (_generationProfile == null)
            {
                errors.Add("Generation profile is not assigned.");
            }
            else if (!_generationProfile.TryValidate(out string profileError))
            {
                errors.Add($"Generation profile '{_generationProfile.name}': {profileError}");
            }

            error = string.Join(Environment.NewLine, errors);
            return errors.Count == 0;
        }
    }
}
