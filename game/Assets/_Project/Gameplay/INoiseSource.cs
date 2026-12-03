namespace DeepBelow.Gameplay
{
    /// <summary>Источник шума для Слухача. Слышимость — NoiseLevel × 10 м (TECH §5).</summary>
    public interface INoiseSource
    {
        float NoiseLevel { get; }   // 0..3
    }
}
