using UnityEngine;

namespace BorderCollieRanch
{
    [CreateAssetMenu(menuName = "边牧牧场/试玩配置")]
    public sealed class RanchConfig : ScriptableObject
    {
        [Min(0.5f)] public float grazingSeconds = 5f;
        [Min(3)] public int woolDays = 3;
        [Min(1)] public int lambDays = 2;
        [Min(2)] public int cropDays = 2;
        [Min(1)] public int woolPrice = 6;
        [Min(1)] public int cropPrice = 8;
        [Min(1)] public int seedPrice = 3;
        [Min(1)] public int cornPrice = 12;
        [Min(1)] public int cornSeedPrice = 4;
        [Min(1)] public int lambPrice = 12;
        [Min(1)] public int adultPrice = 24;
        [Min(1)] public int expansionPrice = 30;
        [Min(6)] public int startingCapacity = 8;
        [Min(1)] public int expansionSlots = 2;
    }
}
