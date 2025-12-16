using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace DriveAheadBossRush.Persistence
{
    public static class SaveSystem
    {
        private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriveAheadBossRush");
        private static readonly string PathFile = System.IO.Path.Combine(Dir, "save.json");

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(PathFile)) return SaveData.Default();
                using (var fs = File.OpenRead(PathFile))
                {
                    var ser = new DataContractJsonSerializer(typeof(SaveData));
                    return (SaveData)ser.ReadObject(fs);
                }
            }
            catch
            {
                return SaveData.Default();
            }
        }

        public static void Save(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                using (var fs = File.Create(PathFile))
                {
                    var ser = new DataContractJsonSerializer(typeof(SaveData));
                    ser.WriteObject(fs, data);
                }
            }
            catch { }
        }

        public static void Reset()
        {
            try
            {
                if (File.Exists(PathFile)) File.Delete(PathFile);
            }
            catch { }
        }
    }
}
