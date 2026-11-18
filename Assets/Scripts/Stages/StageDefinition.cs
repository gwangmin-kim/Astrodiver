using Astrodiver.Definitions;
using Astrodiver.Rendering;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astrodiver.Stages
{
    [CreateAssetMenu(
        fileName = "StageDefinition",
        menuName = "Astrodiver/Stage/Stage Definition")]
    public sealed class StageDefinition : GameDefinition
    {
        [Header("Presentation")]
        [SerializeField] private SpaceBackgroundProfile _spaceBackgroundProfile;

        [Header("Physics")]
        [SerializeField] private float _gravityScale = 1f;

        public string StageId => Id;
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

            error = string.Join(Environment.NewLine, errors);
            return errors.Count == 0;
        }
    }
}
