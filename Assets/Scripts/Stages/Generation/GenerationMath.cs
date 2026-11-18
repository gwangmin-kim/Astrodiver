namespace Astrodiver.Stages.Generation
{
    internal static class GenerationMath
    {
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static bool IsFinitePositive(float value) => IsFinite(value) && value > 0f;
    }
}
