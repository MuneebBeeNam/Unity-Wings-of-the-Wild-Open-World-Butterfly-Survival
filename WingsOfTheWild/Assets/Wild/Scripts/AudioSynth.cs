using System; using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    /// All sound is synthesised at start-up, continuing the web game's procedural audio. Two gain layers: Music and Sfx.
    public class AudioSynth : MonoBehaviour
    {
        public static AudioSynth I { get; private set; }
        public float music = .7f, sfx = .8f; const int SR = 32000;
        readonly Dictionary<string, AudioClip> clips = new(); readonly List<AudioSource> pool = new(); AudioSource wind, night, rain, water, dirge; int next; float flapT, chirpT = 2, noteT = 1; int step; System.Random rng = new(7);
        public float nightAmt, rainAmt, waterAmt, speed01, boss; public Biome biome; public bool danger;
        AudioClip Make(string n, float len, Func<float, float> f, bool loop = false)
        {
            int c = (int)(len*SR); var d = new float[c]; for (int i = 0; i < c; i++) d[i] = Mathf.Clamp(f(i/(float)SR),-1,1);
            if (loop) { int x = SR/2; for (int i = 0; i < x; i++) { float k = i/(float)x; d[i] = d[i]*k+d[c-x+i]*(1-k); } Array.Resize(ref d, c-x); }
            else { int x = SR/200; for (int i = 0; i < x && i < c; i++) { d[i] *= i/(float)x; d[c-1-i] *= i/(float)x; } }
            var a = AudioClip.Create(n, d.Length, 1, SR, false); a.SetData(d,0); clips[n] = a; return a;
        }
        static float Sweep(float t, params float[] k) { float ph = 0, pt = k[0], pf = k[1]; for (int i = 2; i < k.Length; i += 2) { float dt = Mathf.Min(t,k[i])-pt; if (dt <= 0) break; float sl = (k[i+1]-pf)/(k[i]-pt); ph += pf*dt+.5f*sl*dt*dt; pt = k[i]; pf = k[i+1]; } if (t > pt) ph += pf*(t-pt); return ph*2*Mathf.PI; }
        static float Env(float t, float a, float d) => t < a ? t/a : Mathf.Exp(-(t-a)/d); static float Saw(float p) { p /= 2*Mathf.PI; return 2*(p-Mathf.Floor(p+.5f)); }
        float R() => (float)rng.NextDouble()*2-1;
        void Awake()
        {
            I = this; float s = 0, s2 = 0;
            Make("chirp",.28f,t => Mathf.Sin(Sweep(t,0,2100,.07f,2690,.14f,1940,.22f,2840))*Env(t,.04f,.08f)*.35f); Make("chirp2",.5f,t => Mathf.Sin(Sweep(t,0,3100,.1f,2500,.2f,3300,.3f,2600,.4f,3400))*Env(t%.1f,.01f,.05f)*.28f);
            Make("flap",.07f,t => { s += (R()-s)*.12f; return s*Mathf.Sin(t/.07f*Mathf.PI)*.9f; });
            float Arp(float t, float gap, float d, params float[] f) { float o = 0; for (int i = 0; i < f.Length; i++) { float q = t-i*gap; if (q > 0) o += (Mathf.Sin(q*f[i]*6.2832f)+.3f*Mathf.Sin(q*f[i]*12.566f))*Env(q,.012f,d); } return o; }
            Make("eat",.55f,t => Arp(t,.055f,.09f,587.33f,783.99f,1046.5f)*.3f); Make("gold",.9f,t => Arp(t,.06f,.16f,523.25f,659.25f,783.99f,1046.5f,1318.5f)*.26f); Make("wisp",1.1f,t => Arp(t,.09f,.28f,880,1174.7f,1760)*.22f);
            Make("awaken",4.2f,t => (Arp(t,.17f,1.1f,261.6f,329.6f,392,523.25f,659.25f,783.99f,1046.5f)+.5f*Arp(t,0,1.6f,130.8f,196))*.17f);
            Make("dash",.34f,t => (Mathf.Sin(Sweep(t,0,280,.16f,820,.28f,420))*.5f+(s2 += (R()-s2)*.3f)*.9f)*Mathf.Sin(Mathf.Min(1,t/.33f)*Mathf.PI)*.4f); Make("ring",.5f,t => (Mathf.Sin(Sweep(t,0,500,.4f,1500))*.4f+Mathf.Sin(Sweep(t,0,750,.4f,2250))*.25f)*Env(t,.03f,.18f)*.5f);
            Make("hawk",.75f,t => (Saw(Sweep(t,0,1500,.08f,2450,.65f,1250))*.4f+R()*.10f)*Env(t,.03f,.3f)*(.8f+.2f*Mathf.Sin(t*190))*.45f); Make("owl",1.3f,t => { float q = t < .35f ? t : t < .55f ? -1 : t-.55f; return q < 0 ? 0 : (Mathf.Sin(q*2*Mathf.PI*370)+.25f*Mathf.Sin(q*2*Mathf.PI*740))*Env(q,.07f,.2f)*.42f; });
            Make("frog",.42f,t => Saw(Sweep(t,0,120,.12f,190,.35f,105))*Env(t,.03f,.18f)*(.5f+.5f*Mathf.Sin(t*230))*.6f); Make("growl",.5f,t => (Saw(Sweep(t,0,190,.12f,240,.45f,95))*.6f+R()*.18f)*(.6f+.4f*Mathf.Sin(t*260))*Env(t,.03f,.2f)*.55f); Make("bark",.24f,t => (Saw(Sweep(t,0,520,.05f,760,.2f,280))*.6f+R()*.2f)*Env(t,.01f,.07f)*.6f);
            Make("hit",.8f,t => { float o = 0; float[] f = {392,349.2f,293.7f,220}; for (int i = 0; i < 4; i++) { float q = t-i*.09f; if (q > 0) o += Saw(q*f[i]*(1-q*.2f)*6.2832f)*Env(q,.02f,.09f); } return o*.24f+R()*.3f*Env(t,.002f,.05f); }); Make("low",.24f,t => Mathf.Sin(t*2*Mathf.PI*(t < .08f ? 880 : 660))*Env(t,.005f,.09f)*.4f);
            Make("click",.05f,t => Mathf.Sin(t*2*Mathf.PI*1250)*Env(t,.002f,.011f)*.5f); Make("pluck",2.6f,t => (Mathf.Sin(t*2*Mathf.PI*261.63f)+.42f*Mathf.Sin(t*2*Mathf.PI*523.6f)*Mathf.Exp(-t*2)+.16f*Mathf.Sin(t*2*Mathf.PI*1047.9f)*Mathf.Exp(-t*5))*Env(t,.008f,.75f)*.36f);
            Make("pad",5.5f,t => (Mathf.Sin(t*2*Mathf.PI*130.4f)+Mathf.Sin(t*2*Mathf.PI*131.3f)+.4f*Mathf.Sin(t*2*Mathf.PI*261.2f))*Mathf.Pow(Mathf.Sin(t/5.5f*Mathf.PI),1.3f)*.2f); Make("drum",.5f,t => Mathf.Sin(Sweep(t,0,110,.08f,58,.5f,45))*Env(t,.004f,.13f)*.8f);
            float q1 = 0, q2 = 0, q3 = 0;
            Make("stomp",.9f,t => { q1 += (R()-q1)*.08f; return (Mathf.Sin(Sweep(t,0,78,.12f,41,.9f,28))*.85f+q1*1.3f*Mathf.Exp(-t*9))*Env(t,.006f,.24f); }); Make("quake",2f,t => { q2 += (R()-q2)*.06f; return (Mathf.Sin(Sweep(t,0,92,.2f,38,2f,24))*.8f+q2*2.2f)*Env(t,.004f,.5f); });
            Make("roar",2.3f,t => { q3 += (R()-q3)*.22f; float f = Sweep(t,0,62,.35f,108,1.2f,88,2.3f,44); return (Saw(f)*.45f+Saw(f*1.012f+.4f)*.35f+Mathf.Sin(f*.5f)*.5f+q3*.8f)*(.72f+.28f*Mathf.Sin(t*2*Mathf.PI*23))*Mathf.Min(1,t/.16f)*Mathf.Exp(-Mathf.Max(0,t-1.1f)*2.6f)*.62f; });
            Make("blight",.6f,t => (Mathf.Sin(Sweep(t,0,340,.12f,150,.6f,70))+.4f*Saw(Sweep(t,0,170,.6f,50)))*Env(t,.01f,.17f)*.5f); Make("crack",.5f,t => R()*(Env(t,.002f,.03f)+(t > .12f ? Env(t-.12f,.002f,.05f)*.7f : 0)+(t > .22f ? Env(t-.22f,.004f,.09f)*.5f : 0))*.55f);
            Make("horn",1.7f,t => { float f = t*2*Mathf.PI*65.4f; return (Saw(f)*.3f+Saw(f*1.006f)*.3f+Mathf.Sin(f)*.45f)*Mathf.Min(1,t/.09f)*Mathf.Exp(-Mathf.Max(0,t-.5f)*2.4f)*.5f; });
            dirge = Loop(Make("dirgeL",6,t => (Mathf.Sin(t*2*Mathf.PI*49)+.7f*Mathf.Sin(t*2*Mathf.PI*49.5f)+.5f*Mathf.Sin(t*2*Mathf.PI*58)+.3f*Saw(t*2*Mathf.PI*24.5f))*(.75f+.25f*Mathf.Sin(t*2*Mathf.PI/3))*.24f,true));
            float b = 0, b2 = 0, r1 = 0;
            wind = Loop(Make("windL",7,t => { b = (b+R()*.05f)*.985f; b2 += (b-b2)*.25f; return b2*1.6f*(.7f+.3f*Mathf.Sin(t*.9f)); },true)); rain = Loop(Make("rainL",4,t => { r1 += (R()-r1)*.55f; return r1*.32f+(rng.NextDouble() < .002 ? R()*.4f : 0); },true));
            night = Loop(Make("nightL",4,t => (Mathf.Sin(t*2*Mathf.PI*4300)*Mathf.Max(0,Mathf.Sin(t*2*Mathf.PI*17))*(Mathf.Repeat(t,1f) < .45f ? 1 : 0)+Mathf.Sin(t*2*Mathf.PI*3700)*Mathf.Max(0,Mathf.Sin(t*2*Mathf.PI*23))*(Mathf.Repeat(t+.4f,1.3f) < .5f ? .7f : 0))*.12f,true)); float w1 = 0;
            water = Loop(Make("waterL",5,t => { w1 += (R()-w1)*(.12f+.05f*Mathf.Sin(t*5)); return w1*.5f*(.75f+.25f*Mathf.Sin(t*2.5f)); },true));
            for (int i = 0; i < 20; i++) pool.Add(Src());
        }
        AudioSource Src() { var g = new GameObject("voice"); g.transform.SetParent(transform,false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.dopplerLevel = 0; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 6; a.maxDistance = 75; return a; }
        AudioSource Loop(AudioClip c) { var a = Src(); a.clip = c; a.loop = true; a.volume = 0; a.Play(); return a; }
        public void Play(string n, float vol = 1, float pitch = 1, Vector3? at = null, bool mus = false, float far = 75)
        {
            var a = pool[next++%pool.Count]; a.Stop(); a.clip = clips[n]; a.pitch = pitch; a.volume = vol*(mus ? music : sfx); a.maxDistance = far; a.spatialBlend = at.HasValue ? 1 : 0; if (at.HasValue) a.transform.position = at.Value; a.Play();
        }
        public void Flap(float k) { if (Time.time-flapT < .09f) return; flapT = Time.time; Play("flap",.16f*Mathf.Min(1.3f,k),.85f+k*.3f); }
        void Update()
        {
            float d = Time.unscaledDeltaTime, duck = Time.timeScale < .01f ? .4f : 1; wind.volume = Mathf.Lerp(wind.volume,(.14f+.4f*speed01)*sfx*duck,d*3); wind.pitch = .8f+.5f*speed01;
            night.volume = nightAmt*.5f*sfx*duck; rain.volume = rainAmt*.7f*sfx*duck; water.volume = Mathf.Lerp(water.volume,waterAmt*.6f*sfx*duck,d*2);
            dirge.volume = Mathf.Lerp(dirge.volume,boss*.75f*music*duck,d*1.5f);
            chirpT -= d; if (chirpT < 0) { chirpT = UnityEngine.Random.Range(1.4f,5f); if (nightAmt < .4f && rainAmt < .5f && boss < .1f && biome != Biome.Marsh) { var c = Camera.main; if (c) Play(UnityEngine.Random.value < .6f ? "chirp" : "chirp2",.5f,UnityEngine.Random.Range(.8f,1.25f),c.transform.position+UnityEngine.Random.onUnitSphere*22); } }
            noteT -= d; if (noteT > 0) return; int root = biome switch { Biome.Meadow => 0, Biome.Blossom => 5, Biome.Frost => -3, Biome.Ember => 2, _ => -5 }; int[] maj = {0,2,4,7,9}, min = {0,3,5,7,10}; var sc = biome is Biome.Frost or Biome.Marsh || nightAmt > .6f ? min : maj;
            float P(int deg) => Mathf.Pow(2,(root+sc[((deg%5)+5)%5]+12*Mathf.FloorToInt(deg/5f))/12f); int bar = step%16;
            if (bar == 0) { int ch = (step/16)%4; int[] pr = {0,3,1,2}; Play("pad",.55f,P(pr[ch]),null,true); Play("pad",.4f,P(pr[ch]+2),null,true); }
            if (boss > .9f)
            {
                // Gravemaw's march: heavy drums under a falling horn line in a minor mode
                if (bar is 0 or 3 or 6 or 8 or 11 or 14) Play("drum",bar%8 == 0 ? 1 : .7f,bar%8 == 0 ? .72f : .95f,null,true); if (bar%4 == 2) Play("drum",.35f,2.1f,null,true); int[] line = {0,3,1,-2}; int ph = (step/16)%4; if (bar == 0) Play("horn",.8f,Mathf.Pow(2,line[ph]/12f),null,true); if (bar == 6) Play("horn",.6f,Mathf.Pow(2,(line[ph]+7)/12f),null,true); if (bar == 12) Play("horn",.55f,Mathf.Pow(2,(line[ph]+6)/12f),null,true);
                if (bar%2 == 1 && UnityEngine.Random.value < .5f) Play("pluck",.35f,Mathf.Pow(2,(new[]{0,1,3,6,7}[UnityEngine.Random.Range(0,5)]-12)/12f),null,true); noteT = .19f;
            }
            else if (danger) { if (bar%4 == 0) Play("drum",.75f,1,null,true); if (bar%4 == 3) Play("drum",.4f,1.25f,null,true); noteT = .26f; }
            else { if (UnityEngine.Random.value < (bar%4 == 0 ? .75f : .33f)) Play("pluck",UnityEngine.Random.Range(.25f,.5f),P(UnityEngine.Random.Range(0,10)),null,true); noteT = .36f; }
            step++;
        }
    }
}
