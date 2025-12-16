using System.Runtime.Serialization;

namespace DriveAheadBossRush.Persistence
{
    [DataContract]
    public sealed class SaveData
    {
        [DataMember] public int Money;
        [DataMember] public int WheelsLevel;
        [DataMember] public int BumperLevel;
        [DataMember] public int NitroLevel;
        [DataMember] public int ArmorLevel;
        [DataMember] public int BossClears;

        public static SaveData Default()
        {
            return new SaveData
            {
                Money = 0,
                WheelsLevel = 0,
                BumperLevel = 0,
                NitroLevel = 0,
                ArmorLevel = 0,
                BossClears = 0
            };
        }
    }
}
