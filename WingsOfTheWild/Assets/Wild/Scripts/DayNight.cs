using UnityEngine;
namespace Wild
{
    /// Nine-minute day, biome-tinted haze and passing showers. Drives the sun, ambient, fog and sky shader.
    public class DayNight : MonoBehaviour
    {
        public static DayNight I { get; private set; } public Light sun; public float dayLength = 540, time01 = .36f; public bool freeze; public float Night { get; private set; } public float Wet { get; private set; } public float wetTarget, wetTimer = 150;
        Color tint = Color.white; float dens = .0032f; Gradient top, hor, key, cloud;
        static Gradient G(params (float t, string c)[] k) { var g = new Gradient(); var c = new GradientColorKey[k.Length]; for (int i = 0; i < k.Length; i++) c[i] = new GradientColorKey(Palette.Hex(k[i].c),k[i].t); g.SetKeys(c,new[]{new GradientAlphaKey(1,0)}); return g; }
        void Awake()
        {
            I = this; top = G((0,"#0B1640"),(.20f,"#1C2A66"),(.27f,"#5B7FC4"),(.40f,"#3E93DE"),(.62f,"#3E8FD8"),(.74f,"#5B62B8"),(.81f,"#25265E"),(1,"#0B1640")); hor = G((0,"#1E3468"),(.20f,"#54508F"),(.255f,"#FFAE7A"),(.36f,"#CBE9F2"),(.62f,"#D2EAF0"),(.735f,"#FF9E66"),(.81f,"#5A4580"),(1,"#1E3468"));
            key = G((0,"#8FB2FF"),(.21f,"#8FB2FF"),(.26f,"#FFA260"),(.36f,"#FFEFD2"),(.62f,"#FFEFD2"),(.735f,"#FFB07A"),(.79f,"#8FB2FF"),(1,"#8FB2FF")); cloud = G((0,"#2B3A66"),(.21f,"#5C5C94"),(.26f,"#FFC7A8"),(.38f,"#FFFFFF"),(.62f,"#FFFFFF"),(.735f,"#FFBE9A"),(.81f,"#5A4F86"),(1,"#2B3A66")); Apply(0);
        }
        public string Clock { get { int m = (int)(time01*1440); return $"{m/60:00}:{m%60/10*10:00}"; } }
        void Update()
        {
            float dt = Time.deltaTime; if (!freeze && GameDirector.I.State == RunState.Playing) { time01 = Mathf.Repeat(time01+dt/dayLength,1); wetTimer -= dt; if (wetTimer <= 0) { bool rain = wetTarget < .1f && Random.value < .6f; wetTarget = rain ? Random.Range(.6f,1f) : 0; wetTimer = rain ? Random.Range(40f,75f) : Random.Range(110f,200f); } } Wet = Mathf.MoveTowards(Wet,wetTarget,dt*.09f); Apply(dt);
        }
        public void Snap() { Wet = wetTarget; Apply(100); }
        void Apply(float dt)
        {
            float a = (time01-.25f)*360; var sd = Quaternion.Euler(0,-38,0)*new Vector3(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad),.42f).normalized; var md = Quaternion.Euler(0,30,0)*new Vector3(-Mathf.Cos(a*Mathf.Deg2Rad),-Mathf.Sin(a*Mathf.Deg2Rad),-.5f).normalized; bool day = sd.y > -.04f; Night = Mathf.Clamp01((.08f-sd.y)*4);
            float str = day ? Mathf.Clamp01((sd.y+.04f)*5)*1.35f : Mathf.Clamp01((-sd.y-.04f)*5)*.75f; sun.transform.rotation = Quaternion.LookRotation(-(day ? Low(sd) : Low(md))); sun.color = key.Evaluate(time01); sun.intensity = str*(1-.55f*Wet);
            var p = ButterflyController.I ? ButterflyController.I.Pos : Vector3.zero; var o = WorldGen.Outer(p.x,p.z); Color ht = Palette.Hex("#FFFFFF")*WorldGen.Weight(o,Biome.Meadow)+Palette.Hex("#FFE3F0")*o.x+Palette.Hex("#EAF6FF")*o.y+Palette.Hex("#FFE2C2")*o.z+Palette.Hex("#C4E2D0")*o.w; float dd = .0026f+.0008f*o.x+.0024f*o.y+.0016f*o.z+.0062f*o.w; float k = dt > 50 ? 1 : Mathf.Min(1,dt*.8f+(dt == 0 ? 1 : 0)); tint = Color.Lerp(tint,ht,k); dens = Mathf.Lerp(dens,dd,k);
            Color grey = Palette.Hex("#8FA3AE")*(1-.7f*Night); Color h = Color.Lerp(hor.Evaluate(time01)*tint,grey,Wet*.6f), t = Color.Lerp(top.Evaluate(time01),grey*.8f,Wet*.6f), c = Color.Lerp(cloud.Evaluate(time01),grey,Wet*.5f);
            // the Withering: colour and light drain away near Gravemaw
            float D = BossSystem.I ? BossSystem.I.Dread : 0, lum = 1-.62f*Night; h = Color.Lerp(h,Palette.Hex("#6B7F73")*lum,D*.82f); t = Color.Lerp(t,Palette.Hex("#1F2E30")*lum,D*.88f); c = Color.Lerp(c,Palette.Hex("#3E4A47")*lum,D*.85f); sun.intensity *= 1-.34f*D; sun.color = Color.Lerp(sun.color,Palette.Hex("#BFE8D8"),D*.55f);
            RenderSettings.fogColor = h; RenderSettings.fogDensity = dens*(1+1.3f*Wet+.25f*Night+.9f*D); RenderSettings.ambientSkyColor = Color.Lerp(t,h,.45f)*.92f; RenderSettings.ambientEquatorColor = h*(.62f+.35f*Night); RenderSettings.ambientGroundColor = Color.Lerp(Palette.Hex("#6B6A3A"),Palette.Hex("#2A3560"),Night)*.62f;
            bool aur = GameDirector.I && (GameDirector.I.HasBloom(Biome.Frost) || GameDirector.I.Save.elder); Shader.SetGlobalVector("_SkyTop",t.linear); Shader.SetGlobalVector("_SkyHorizon",h.linear); var sc = key.Evaluate(time01).linear; Shader.SetGlobalVector("_SkySunCol",new Vector4(sc.r,sc.g,sc.b,1-Wet)*(1-.8f*Night)*(1-.8f*D)); Shader.SetGlobalVector("_SkySunDir",sd); Shader.SetGlobalVector("_SkyMoonDir",md); Shader.SetGlobalVector("_SkyCloudCol",c.linear); Shader.SetGlobalVector("_SkyParams",new Vector4(Night*(1-Wet),.35f+.65f*Mathf.Max(Wet,D),Night*(1-Wet)*(aur ? 1 : .15f+o.y*.7f),0));
            Shader.SetGlobalVector("_WildWind",new Vector4(.9f,0,.42f,.45f+.8f*Wet+.2f*o.y)); if (AudioSynth.I) { AudioSynth.I.nightAmt = Night*(1-Wet)*(1-o.y); AudioSynth.I.rainAmt = Wet*(1-o.y); AudioSynth.I.biome = WorldGen.At(p.x,p.z); if (WorldData.I) AudioSynth.I.waterAmt = Mathf.Clamp01(1-(p.y-0)/14)*(WorldData.I.Ground(p.x,p.z) < 2.2f ? 1 : 0); }
        }
        static Vector3 Low(Vector3 d) { d.y = Mathf.Max(d.y,.16f); return d.normalized; }
    }
}
