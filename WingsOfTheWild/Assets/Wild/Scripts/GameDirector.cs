using System; using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    public enum RunState { Title, Playing, Paused, Map, Ended }
    [Serializable] public class SaveData { public List<int> blooms = new(), wisps = new(); public bool elder, boss, slain; public int best, lastBloom = -1; public float bestTime, music = .7f, sfx = .8f, sens = 1; public string wing = "Monarch"; }
    /// Single owner of run state, score and the save file.
    public class GameDirector : MonoBehaviour
    {
        public static GameDirector I { get; private set; } const string Key = "wild.save.v1";
        public RunState State { get; private set; } = RunState.Title; public event Action<RunState> StateChanged; public SaveData Save { get; private set; }
        public float Score, RunTime; public int Fruits, Combo; float comboT, lowT; public WingTheme[] Themes { get; private set; } public string Cause { get; private set; } = "";
        public float Difficulty => 1+Mathf.Min(.55f,RunTime/900f+Save.blooms.Count*.06f); public bool HasBloom(Biome b) => Save.blooms.Contains((int)b); public bool Unlocked(WingTheme t) => t.boss ? Save.slain : Save.wisps.Count >= t.wisps; public bool BossReady => Save.blooms.Count >= 5 && !Save.boss; public bool ElderReady => Save.blooms.Count >= 5 && Save.boss && !Save.elder;
        void Awake() { I = this; Themes = WingThemes.Create(); Save = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key,"{}")) ?? new SaveData(); Time.timeScale = 1; }
        void Start()
        {
            InputHub.I.Pause += TogglePause; InputHub.I.Map += ToggleMap; ApplySettings(); ButterflyController.I.Visual.SetTheme(Theme(Save.wing)); Place(); Set(RunState.Title);
        }
        public WingTheme Theme(string id) => Array.Find(Themes,t => t.id == id) ?? Themes[0];
        public void Store() { PlayerPrefs.SetString(Key,JsonUtility.ToJson(Save)); PlayerPrefs.Save(); }
        public void ApplySettings() { AudioSynth.I.music = Save.music; AudioSynth.I.sfx = Save.sfx; ChaseCamera.I.sensitivity = Save.sens; }
        public void ChooseWing(string id) { var t = Theme(id); if (!Unlocked(t)) return; Save.wing = t.id; ButterflyController.I.Visual.SetTheme(t); Fx.I.Burst(ButterflyController.I.Pos,t.trail,20,4); Store(); }
        void Place()
        {
            Vector2 at = new(-34,-40); if (Save.lastBloom >= 0) at = WorldGen.BloomXZ((Biome)Save.lastBloom)+new Vector2(12,-12); float y = WorldData.I.Floor(at.x,at.y)+7.5f; float h = Mathf.Atan2(-at.x,-at.y); ButterflyController.I.Respawn(new Vector3(at.x,y,at.y),h); ChaseCamera.I.Face(h*Mathf.Rad2Deg);
        }
        public void NewJourney() { Save.blooms.Clear(); Save.wisps.Clear(); Save.elder = Save.boss = false; Save.lastBloom = -1; if (!Unlocked(Theme(Save.wing))) { Save.wing = "Monarch"; ButterflyController.I.Visual.SetTheme(Theme("Monarch")); } Store(); BloomSystem.I.ResetAll(); WorldToys.I.ResetAll(); StartRun(); }
        public void StartRun()
        {
            Score = RunTime = 0; Fruits = Combo = 0; Place(); FruitSystem.I.ResetAll(); PredatorSystem.I.ResetAll(); BossSystem.I.ResetAll(); Set(RunState.Playing);
            HudController.I.Toast(Save.blooms.Count == 0 ? "Follow the golden light. Wake the Ancient Blooms!" : "The island remembers you. Fly on!","info");
        }
        void Set(RunState s) { State = s; Time.timeScale = s is RunState.Paused or RunState.Map ? 0 : 1; bool play = s == RunState.Playing; Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !play; StateChanged?.Invoke(s); }
        public void TogglePause() { if (State == RunState.Playing) Set(RunState.Paused); else if (State is RunState.Paused or RunState.Map) Set(RunState.Playing); }
        public void ToggleMap() { if (State == RunState.Playing) Set(RunState.Map); else if (State == RunState.Map) Set(RunState.Playing); }
        public void ToTitle() { Bank(); Place(); PredatorSystem.I.ResetAll(); BossSystem.I.ResetAll(); Set(RunState.Title); }
        void Bank() { Save.best = Mathf.Max(Save.best,(int)Score); Save.bestTime = Mathf.Max(Save.bestTime,RunTime); Store(); }
        void OnApplicationFocus(bool f) { if (!f && !Application.isEditor && State == RunState.Playing) TogglePause(); }
        public void AddScore(float s, Vector3 at, string label, Color c) { Score += s; HudController.I.Popup(at,label,c); }
        public void Ate(string name, float fuel, int score, bool golden, Vector3 at)
        {
            Fruits++; Combo = comboT > 0 ? Mathf.Min(Combo+1,8) : 1; comboT = 6; int pts = (int)(score*(1+.25f*(Combo-1))); AddScore(pts,at,$"+{pts}"+(Combo > 1 ? $"  x{Combo}" : ""),golden ? Palette.Gold : Palette.Cream);
            AudioSynth.I.Play(golden ? "gold" : "eat",.75f,1+.05f*(Combo-1)); if (golden) HudController.I.Toast($"{name}! Golden Nectar Rush!","gold");
        }
        public void Hurt(string cause, bool starve = false)
        {
            var b = ButterflyController.I; if (State != RunState.Playing || !b.TakeHit(starve)) return; Combo = 0; ChaseCamera.I.Kick(.9f); HudController.I.Flash(Palette.Danger,.55f);
            if (b.Lives > 0) HudController.I.Toast(cause+"! Only 1 life left. Climb and refuel!","bad"); else { Cause = cause; Bank(); Set(RunState.Ended); }
        }
        public void Awakened(Biome b)
        {
            if (!HasBloom(b)) Save.blooms.Add((int)b); Save.lastBloom = (int)b; ButterflyController.I.Lives = 2; ButterflyController.I.Refill(200); Score += 1500; Bank();
            HudController.I.Banner(WorldGen.Name(b)+" awakens",Gift(b),Palette.Biome(b)); if (BossReady) HudController.I.Toast("All five bloom! Gravemaw's heart is unsealed. End the Withering.","gold"); else if (ElderReady) HudController.I.Toast("Fly into the crown of the Elder Tree.","gold");
        }
        public static string Gift(Biome b) => b switch { Biome.Meadow => "Verdant Heart: +30 maximum nectar", Biome.Blossom => "Petal Dance: dashes cost half and recharge faster", Biome.Frost => "Aurora Veil: a shield that absorbs one hit", Biome.Ember => "Ember Wings: fly 15% faster", _ => "Moonlit Sense: wider fruit magnet, stealthier flight" };
        public void BossFelled() { Save.boss = Save.slain = true; Score += 4000; Bank(); BloomSystem.I.ShowElder(); ButterflyController.I.Lives = 2; ButterflyController.I.Refill(200); AudioSynth.I.Play("awaken",1); HudController.I.Flash(Palette.Gold,.7f); HudController.I.Banner("Gravemaw has fallen","The Withering lifts. Dawnbreaker wings unlocked!",Palette.Gold); HudController.I.Toast("Fly into the crown of the Elder Tree.","gold"); }
        public void ElderAwakened() { Save.elder = true; Score += 5000; Bank(); HudController.I.Banner("The Elder Tree blooms again","The island is healed. Every sky is yours to explore.",Palette.Gold); }
        void Update()
        {
            if (State != RunState.Playing) return; float dt = Time.deltaTime; RunTime += dt; Score += dt*5; comboT -= dt; if (comboT <= 0) Combo = 0; var b = ButterflyController.I;
            if (b.Fuel < 22) { lowT -= dt; if (lowT <= 0) { AudioSynth.I.Play("low",.6f); lowT = b.Fuel <= .1f ? .55f : 1.3f; } }
            if (b.Starve >= 4.5f) { b.Starve = 0; b.Invulnerable = 0; Hurt("Starved of nectar",true); }
        }
    }
}
