using UnityEngine;

namespace CoinKnight
{
    public enum GS { Menu, LevelSelect, Playing, Paused, LevelDone, Shop, GameOver, Victory, Settings, Confirm }

    /// <summary>Điều khiển toàn bộ luồng game: menu, chọn màn, chơi, cửa hàng, thắng/thua. Tự khởi động khi bấm Play.</summary>
    public partial class Game : MonoBehaviour
    {
        public static Game I;
        public GS state = GS.Menu;
        GS settingsReturn = GS.Menu;
        Camera cam;
        World world;
        GameObject menuBackdrop;
        int menuIndex;

        // thống kê khi qua màn
        int doneCoins, doneTotal, doneKills, doneStars, doneTimeBonus, doneCoinBonus, doneLevelScore, doneTime;
        string banner = "", bannerTip = ""; float bannerT;
        string shopMsg = ""; float shopMsgT;

        public static readonly int[] ShopPrice = { 150, 200, 250, 300 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            GameObject g = new GameObject("CoinKnightGame");
            g.AddComponent<Game>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 1;
            Gfx.Init();
            SetupCamera();
            Sfx.Init(gameObject);
            GoMenu();
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(40f, 8f, -10f);
            cam.transform.rotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ Chuyển trạng thái
        void ClearWorld()
        {
            if (world != null) { world.Dispose(); world = null; }
            if (menuBackdrop != null) { Destroy(menuBackdrop); menuBackdrop = null; }
        }

        public void GoMenu()
        {
            ClearWorld();
            state = GS.Menu; menuIndex = 0;
            menuBackdrop = new GameObject("MenuBackdrop");
            menuBackdrop.AddComponent<Backdrop>().Setup(Themes.All[0], cam);
            Sfx.PlayMusic(0);
        }

        public void StartLevel(int idx, bool freshRun)
        {
            ClearWorld();
            idx = Mathf.Clamp(idx, 0, Cfg.LevelCount - 1);
            Session.currentLevel = idx;
            if (freshRun) { Session.lives = 3; Session.runScore = 0; Session.lifeCoins = 0; }
            LevelDef def = LevelLoader.Load(idx);
            GameObject go = new GameObject("World");
            world = go.AddComponent<World>();
            world.Build(def, cam);
            state = GS.Playing; menuIndex = 0;
            banner = (def.boss ? "MÀN BOSS" : "MÀN " + (idx + 1)) + " - " + def.name;
            bannerTip = def.tip;
            bannerT = 5f;
            Sfx.PlayMusic(def.theme);
        }

        void FinishLevel()
        {
            int idx = Session.currentLevel;
            LevelDef lv = world.lv;
            doneCoins = world.coinsGot; doneTotal = world.coinsTotal; doneKills = world.killCount;
            doneTime = (int)world.elapsed;
            doneTimeBonus = lv.time > 0 ? Mathf.FloorToInt(world.timeLeft) * 10 : 0;
            bool all = doneTotal > 0 && doneCoins >= doneTotal;
            doneCoinBonus = all ? 500 : 0;
            doneLevelScore = world.score + doneTimeBonus + doneCoinBonus;
            Session.runScore += doneLevelScore;
            doneStars = 1;
            if (doneTotal == 0 || doneCoins >= Mathf.CeilToInt(doneTotal * 0.7f)) doneStars = 2;
            if (doneTotal == 0 || all) doneStars = 3;
            SaveData s = Session.save;
            s.stars[idx] = Mathf.Max(s.stars[idx], doneStars);
            s.unlocked = Mathf.Clamp(Mathf.Max(s.unlocked, idx + 2), 1, Cfg.LevelCount);
            if (Session.runScore > s.highScore) s.highScore = Session.runScore;
            s.hasProgress = true;
            Session.Save();
            state = idx >= Cfg.LevelCount - 1 ? GS.Victory : GS.LevelDone;
            menuIndex = 0;
            Sfx.StopMusic();
        }

        // ------------------------------------------------------------------ Cập nhật
        void Update()
        {
            GameInput.Poll();
            if (bannerT > 0f) bannerT -= Time.deltaTime;
            if (shopMsgT > 0f) shopMsgT -= Time.deltaTime;
            if (state == GS.Playing) UpdatePlaying();
            else UpdateMenus();
        }

        void UpdatePlaying()
        {
            if (GameInput.PauseDown)
            {
                state = GS.Paused; menuIndex = 0;
                Sfx.PauseMusic(true);
                return;
            }
            float rem = Mathf.Min(Time.deltaTime, 0.05f);
            bool first = true;
            while (rem > 1e-5f)
            {
                float s = Mathf.Min(rem, 1f / 120f);
                world.Step(s);
                rem -= s;
                if (first) { GameInput.ConsumeEdges(); first = false; }
            }
            world.UpdateCamera(Time.deltaTime);
            if (world.result == 1) FinishLevel();
            else if (world.result == 2) { state = GS.GameOver; menuIndex = 0; Sfx.StopMusic(); }
        }

        int MenuCount()
        {
            switch (state)
            {
                case GS.Menu: return 4;
                case GS.LevelSelect: return Cfg.LevelCount + 1;
                case GS.Paused: return 4;
                case GS.LevelDone: return 3;
                case GS.Shop: return 6;
                case GS.GameOver: return 2;
                case GS.Victory: return 1;
                case GS.Settings: return 3;
                case GS.Confirm: return 2;
            }
            return 1;
        }

        bool ItemEnabled(int i)
        {
            if (state == GS.Menu && i == 1) return Session.save.hasProgress;
            if (state == GS.LevelSelect && i < Cfg.LevelCount) return i < Session.save.unlocked;
            return true;
        }

        void UpdateMenus()
        {
            if (menuBackdrop != null && cam != null)
                cam.transform.position += new Vector3(1.4f * Time.deltaTime, 0f, 0f);

            int n = MenuCount();
            int step = 0;
            bool grid = state == GS.LevelSelect;
            if (GameInput.DownDown) step = grid ? 3 : 1;
            if (GameInput.UpDown) step = grid ? -3 : -1;
            if (state != GS.Settings)
            {
                if (GameInput.RightDown) step = 1;
                if (GameInput.LeftDown) step = -1;
            }
            if (step != 0 && n > 1)
            {
                int ni = menuIndex;
                for (int k = 0; k < n; k++)
                {
                    ni += step;
                    if (grid && (ni < 0 || ni >= n)) { ni = menuIndex; break; }
                    ni = (ni % n + n) % n;
                    if (ItemEnabled(ni)) break;
                }
                if (ni != menuIndex) { menuIndex = ni; Sfx.Play("click", 0.5f); }
            }
            if (state == GS.Settings && (GameInput.LeftDown || GameInput.RightDown) && menuIndex < 2)
            {
                float d = GameInput.RightDown ? 0.1f : -0.1f;
                if (menuIndex == 0) Session.save.musicVol = Mathf.Clamp01(Session.save.musicVol + d);
                else Session.save.sfxVol = Mathf.Clamp01(Session.save.sfxVol + d);
                Sfx.ApplyVolumes(); Sfx.Play("click");
            }
            if (GameInput.ConfirmDown) Activate(menuIndex);
            if (GameInput.BackDown) Back();
        }

        void Back()
        {
            switch (state)
            {
                case GS.LevelSelect: case GS.Confirm: GoMenu(); break;
                case GS.Settings: Activate(2); break;
                case GS.Paused: Resume(); break;
            }
        }

        void Resume()
        {
            state = GS.Playing; Sfx.PauseMusic(false);
        }

        public void Activate(int i)
        {
            if (!ItemEnabled(i)) { Sfx.Play("deny", 0.5f); return; }
            Sfx.Play("click", 0.6f);
            switch (state)
            {
                case GS.Menu:
                    if (i == 0)
                    {
                        if (Session.save.hasProgress) { state = GS.Confirm; menuIndex = 1; }
                        else { Session.NewGame(); StartLevel(0, true); }
                    }
                    else if (i == 1) { state = GS.LevelSelect; menuIndex = Mathf.Clamp(Session.save.unlocked - 1, 0, Cfg.LevelCount - 1); }
                    else if (i == 2) { settingsReturn = GS.Menu; state = GS.Settings; menuIndex = 0; }
                    else Quit();
                    break;
                case GS.Confirm:
                    if (i == 0) { Session.NewGame(); StartLevel(0, true); }
                    else GoMenu();
                    break;
                case GS.LevelSelect:
                    if (i >= Cfg.LevelCount) GoMenu(); else StartLevel(i, true);
                    break;
                case GS.Paused:
                    if (i == 0) Resume();
                    else if (i == 1) { Sfx.PauseMusic(false); StartLevel(Session.currentLevel, false); }
                    else if (i == 2) { settingsReturn = GS.Paused; state = GS.Settings; menuIndex = 0; }
                    else GoMenu();
                    break;
                case GS.Settings:
                    if (i == 2) { Session.Save(); state = settingsReturn; menuIndex = 0; }
                    break;
                case GS.LevelDone:
                    if (i == 0) { state = GS.Shop; menuIndex = 4; shopMsg = ""; Sfx.PlayMusic(0); }
                    else if (i == 1) StartLevel(Session.currentLevel, true);
                    else GoMenu();
                    break;
                case GS.Shop:
                    if (i <= 3) Buy(i);
                    else if (i == 4) StartLevel(Session.currentLevel + 1, false);
                    else GoMenu();
                    break;
                case GS.GameOver:
                    if (i == 0) StartLevel(Session.currentLevel, true); else GoMenu();
                    break;
                case GS.Victory:
                    GoMenu();
                    break;
            }
        }

        void Buy(int i)
        {
            SaveData s = Session.save;
            bool owned = (i == 0 && s.extraHearts >= 3) || (i == 1 && s.sword >= 1) || (i == 2 && s.doubleJump) || (i == 3 && s.magnet);
            if (owned) { shopMsg = "Bạn đã sở hữu tối đa nâng cấp này."; shopMsgT = 2.5f; Sfx.Play("deny"); return; }
            if (s.wallet < ShopPrice[i]) { shopMsg = "Không đủ xu!"; shopMsgT = 2.5f; Sfx.Play("deny"); return; }
            s.wallet -= ShopPrice[i];
            if (i == 0) s.extraHearts++;
            else if (i == 1) s.sword++;
            else if (i == 2) s.doubleJump = true;
            else s.magnet = true;
            Session.Save();
            Sfx.Play("buy");
            shopMsg = "Đã mua thành công!"; shopMsgT = 2.5f;
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
