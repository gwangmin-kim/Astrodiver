namespace Astrodiver.Unlocks
{
    /// <summary>
    /// 업그레이드 등으로 해금되는 기능의 식별자.
    /// 값은 에셋과 세이브에 정수로 직렬화되므로, 한 번 정한 값은 바꾸거나 재사용하지 않는다.
    /// </summary>
    public enum UnlockId
    {
        None = 0,

        // Mining mode: 1000-1099
        MiningLaser = 1000,
    }
}
