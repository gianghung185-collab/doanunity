using System;
using UnityEngine;

namespace CoinKnight
{
    [Serializable]
    public class SaveData
    {
        public int unlocked = 1;              // số màn đã mở khóa (1..6)
        public int[] stars = new int[Cfg.LevelCount];
        public int wallet;                    // xu dùng mua đồ
        public int extraHearts;               // 0..3
        public int sword;                     // 0..1
        public bool doubleJump;
        public bool magnet;
        public int highScore;
        public float musicVol = 0.5f;
        public float sfxVol = 0.8f;
        public bool hasProgress;
    }

    /// <summary>Trạng thái dùng chung giữa các màn trong một lượt chơi + lưu/đọc PlayerPrefs.</summary>
    public static class Session
    {
        const string Key = "CoinKnight.Save.v1";
        public static SaveData save = Load();
        public static int lives = 3;
        public static int runScore;
        public static int lifeCoins;          // bộ đếm để thưởng mạng mỗi 100 xu
        public static int currentLevel;

        public static SaveData Load()
        {
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    SaveData d = JsonUtility.FromJson<SaveData>(json);
                    if (d != null)
                    {
                        if (d.stars == null || d.stars.Length != Cfg.LevelCount) d.stars = new int[Cfg.LevelCount];
                        d.unlocked = Mathf.Clamp(d.unlocked, 1, Cfg.LevelCount);
                        return d;
                    }
                }
            }
            catch (Exception) { }
            return new SaveData();
        }

        public static void Save()
        {
            try
            {
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(save));
                PlayerPrefs.Save();
            }
            catch (Exception) { }
        }

        public static void NewGame()
        {
            float m = save.musicVol, s = save.sfxVol, hs = save.highScore;
            save = new SaveData();
            save.musicVol = m; save.sfxVol = s; save.highScore = (int)hs;
            lives = 3; runScore = 0; lifeCoins = 0;
            Save();
        }
    }
}
