using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    public enum Hunt { Patrol, Chase, Windup, Strike, Cooldown, Hop }
    /// Keeps a small, biome-appropriate cast of hunters around the player and runs their state machines.
    public class PredatorSystem : MonoBehaviour
    {
        public static PredatorSystem I { get; private set; } public readonly List<Predator> live = new(); float timer; public bool paused;
        public Predator Threat { get; private set; } public float ThreatDist { get; private set; }
        void Awake() => I = this;
        public void ResetAll() { foreach (var p in live) Destroy(p.root.gameObject); live.Clear(); Threat = null; timer = 3.5f; }
        int Count(System.Type t) { int n = 0; foreach (var p in live) if (p.GetType() == t) n++; return n; }
        void Update()
        {
            var g = GameDirector.I; var b = ButterflyController.I; float dt = Time.deltaTime; Threat = null; ThreatDist = 1e9f;
            for (int i = live.Count-1; i >= 0; i--)
            {
                var p = live[i]; if (!paused) p.Tick(Mathf.Min(dt,.05f),b,g.Difficulty,g.State == RunState.Playing && !BossSystem.I.FinalFight); float d = Vector3.Distance(p.pos,b.Pos);
                if (d > 165) { Destroy(p.root.gameObject); live.RemoveAt(i); continue; } if (p.Hunting && d < ThreatDist) { ThreatDist = d; Threat = p; }
            }
            AudioSynth.I.danger = Threat != null && ThreatDist < 40; if (g.State != RunState.Playing || paused || BossSystem.I.FinalFight) return; timer -= dt; if (timer > 0) return; timer = 1.1f; Spawn(b,g);
        }
        void Spawn(ButterflyController b, GameDirector g)
        {
            int extra = g.Save.blooms.Count/2; if (Count(typeof(GroundHunter)) < 3+extra) { for (int t = 0; t < 6; t++) { var p = Around(b.Pos,55,100); float h = WorldData.I.Ground(p.x,p.z); if (h < .8f || h-b.Pos.y > 45) continue; p.y = h; var bi = WorldGen.At(p.x,p.z); string n = bi == Biome.Frost ? "SnowLynx" : bi == Biome.Marsh || Random.value < .42f ? "Lynx" : "Fox"; live.Add(new GroundHunter(n,p)); return; } }
            if (Count(typeof(Frog)) < 2) { var pads = WorldData.I.pads; for (int t = 0; t < 14 && pads.Count > 0; t++) { int k = Random.Range(0,pads.Count); float d = Vector3.Distance(pads[k],b.Pos); if (d > 26 && d < 110 && !live.Exists(q => q is Frog f && f.pad == k)) { live.Add(new Frog(k)); return; } } }
            bool night = DayNight.I.Night > .5f; if (DayNight.I.Wet < .7f && Count(typeof(Raptor)) < (night ? 1 : 1+(extra > 0 ? 1 : 0))) { var p = Around(b.Pos,60,90); p.y = WorldData.I.Floor(p.x,p.z)+26; live.Add(new Raptor(night ? "Owl" : "Hawk",p)); }
        }
        static Vector3 Around(Vector3 c, float a, float b) { float t = Random.value*6.283f, r = Random.Range(a,b); return new Vector3(c.x+Mathf.Cos(t)*r,0,c.z+Mathf.Sin(t)*r); }
        public T Force<T>(string n, Vector3 at) where T : Predator { Predator p = typeof(T) == typeof(Frog) ? new Frog(Nearest(at)) : typeof(T) == typeof(Raptor) ? new Raptor(n,at) : new GroundHunter(n,at); live.Add(p); return (T)p; }
        public static int Nearest(Vector3 at) { int k = 0; float m = 1e9f; var p = WorldData.I.pads; for (int i = 0; i < p.Count; i++) { float d = (p[i]-at).sqrMagnitude; if (d < m) { m = d; k = i; } } return k; }
    }
    public abstract class Predator
    {
        public string name; public Transform root; public Vector3 pos, vel; public float heading, timer, radius = 1.75f; public Hunt state; protected Transform alert; protected float anim = Random.value*9;
        public bool Hunting => state is Hunt.Chase or Hunt.Windup or Hunt.Strike;
        protected Predator(string prefab, string label, Vector3 p, float alertY)
        {
            name = label; pos = p; root = Object.Instantiate(WorldData.I.Prefab(prefab),p,Quaternion.identity,PredatorSystem.I.transform).transform; heading = Random.value*6.28f; timer = 2;
            alert = new GameObject("Alert").transform; alert.SetParent(root,false); alert.localPosition = Vector3.up*alertY; var m = new MaterialPropertyBlock(); m.SetColor("_Emission",Palette.Hex("#FF2A1E")*.9f); m.SetColor("_BaseColor",Palette.Hex("#E01B12"));
            foreach (var (y,s) in new[]{(.55f,new Vector3(.26f,.42f,.26f)),(-.12f,Vector3.one*.27f)}) { var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(q.GetComponent<Collider>()); q.transform.SetParent(alert,false); q.transform.localPosition = Vector3.up*y; q.transform.localScale = s*(y > 0 ? new Vector3(1,2,1).y*.9f : 1); if (y > 0) q.transform.localScale = new Vector3(.27f,.85f,.27f); var r = q.GetComponent<Renderer>(); r.sharedMaterial = WorldData.I.glowMat; r.SetPropertyBlock(m); r.shadowCastingMode = 0; }
            alert.gameObject.SetActive(false);
        }
        public abstract void Tick(float dt, ButterflyController b, float k, bool live);
        protected void Face(Vector3 t, float dt, float sp) { float w = Mathf.Atan2(t.x-pos.x,t.z-pos.z); heading += Mathf.DeltaAngle(heading*Mathf.Rad2Deg,w*Mathf.Rad2Deg)*Mathf.Deg2Rad*Mathf.Min(1,dt*sp); }
        protected Vector3 Fwd => new(Mathf.Sin(heading),0,Mathf.Cos(heading)); protected static float XZ(Vector3 a, Vector3 b) => new Vector2(a.x-b.x,a.z-b.z).magnitude;
        protected void Go(Hunt s, float t) { state = s; timer = t; if (s == Hunt.Windup || s == Hunt.Chase) alert.gameObject.SetActive(true); if (!Hunting) alert.gameObject.SetActive(false); }
        protected void Alert(float dt) { if (alert.gameObject.activeSelf) { float s = 1+.18f*Mathf.Sin(Time.time*14); alert.localScale = new Vector3(s,s,s); } }
        protected bool Catch(ButterflyController b, Vector3 at, float r) { if (Vector3.Distance(at,b.Pos) > r || b.Invulnerable > 0) return false; GameDirector.I.Hurt("Caught by a "+name); return true; }
    }
    public class GroundHunter : Predator
    {
        readonly bool lynx; Vector3 way; readonly Transform[] leg = new Transform[4]; readonly Transform tail, head, body; float speed; static readonly Collider[] hits = new Collider[6];
        public GroundHunter(string n, Vector3 p) : base(n,n == "Fox" ? "Red Fox" : n == "Lynx" ? "Wild Lynx" : "Snow Lynx",p,2.7f) { lynx = n != "Fox"; string[] l = {"LegFL","LegFR","LegBL","LegBR"}; for (int i = 0; i < 4; i++) leg[i] = root.Find(l[i]); tail = root.Find("Tail"); head = root.Find("Head"); body = root.Find("Body"); Way(); }
        void Way() { for (int i = 0; i < 8; i++) { float a = Random.value*6.283f, r = Random.Range(12f,38f); way = pos+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r); if (WorldData.I.Ground(way.x,way.z) > .7f) break; } }
        void Walk(float sp, float dt) { speed = sp; var n = pos+Fwd*sp*dt; float h = WorldData.I.Ground(n.x,n.z); if (h > .25f && h-pos.y < sp*dt*2.4f+.05f) pos = n; else if (state == Hunt.Patrol) Way(); int c = Physics.OverlapSphereNonAlloc(pos+Vector3.up*.9f,.85f,hits,WorldData.I.obstacles); for (int i = 0; i < c; i++) { if (hits[i] is MeshCollider mc && !mc.convex) continue; var q = hits[i].ClosestPoint(pos+Vector3.up*.9f); var d = pos-q; d.y = 0; if (d.sqrMagnitude < 1e-4f) d = Vector3.Cross(Fwd,Vector3.up)*.1f; pos += d.normalized*Mathf.Max(0,.9f-d.magnitude); } }
        public override void Tick(float dt, ButterflyController b, float k, bool live)
        {
            float d = XZ(pos,b.Pos), g = WorldData.I.Ground(pos.x,pos.z), high = b.Pos.y-g; timer -= dt; speed = 0; float tilt = 0, squash = 1;
            switch (state)
            {
                case Hunt.Patrol: if (XZ(pos,way) < 2.5f) Way(); Face(way,dt,4.5f); Walk((lynx ? 6.5f : 5.8f)*Mathf.Min(k,1.2f)*.8f,dt); pos.y = g;
                    if (live && timer <= 0 && d < (lynx ? 25 : 23)*b.Stealth && high < 13.5f && b.Invulnerable <= 0) { Go(Hunt.Chase,4.5f); AudioSynth.I.Play(lynx ? "growl" : "bark",.9f,Random.Range(.9f,1.1f),pos); } break;
                case Hunt.Chase: Face(b.Pos,dt,9); Walk((lynx ? 12.2f : 11.4f)*k,dt); pos.y = g; if (d < (lynx ? 8.8f : 7.2f) && high < 10.5f) Go(Hunt.Windup,.42f); else if (timer <= 0 || d > 32 || high > 16 || !live) { Go(Hunt.Patrol,1.2f); Way(); } break;
                case Hunt.Windup: Face(b.Pos,dt,12); pos.y = g; squash = .74f+Mathf.Sin(Time.time*35)*.04f;
                    if (timer <= 0) { Go(Hunt.Strike,1.4f); var t = b.Pos-pos; var h = new Vector3(t.x,0,t.z).normalized*Mathf.Min((lynx ? 19.5f : 17.5f)*k,Mathf.Max(9,XZ(pos,b.Pos)*2.6f)); vel = h+Vector3.up*Mathf.Clamp(t.y*1.65f+5.5f,8.5f,14.5f); Fx.I.Burst(pos,Palette.Dust*new Color(1,1,1,.5f),8,3.5f,.5f); AudioSynth.I.Play("growl",.6f,1.3f,pos); } break;
                case Hunt.Strike: vel.y -= 18.5f*dt; pos += vel*dt; tilt = Mathf.Clamp(-vel.y*2.6f,-32,34); squash = 1.06f; if (live && Catch(b,pos+Vector3.up*.9f+Fwd*.7f,radius)) Go(Hunt.Cooldown,1.8f); else if (pos.y <= g && vel.y < 0) { pos.y = g; Go(Hunt.Cooldown,1.1f); Fx.I.Burst(pos,Palette.Dust*new Color(1,1,1,.4f),6,2.5f,.4f); } break;
                case Hunt.Cooldown: if (pos.y > g) { vel.y -= 18.5f*dt; pos += vel*dt; } pos.y = Mathf.Max(pos.y,g); if (pos.y <= g+.05f) pos.y = g; squash = .95f; if (timer <= 0) { Go(Hunt.Patrol,1); Way(); } break;
            }
            anim += dt*(speed > 8 ? 17 : 9.5f); bool air = state == Hunt.Strike; float amp = air ? 0 : Mathf.Clamp01(speed/5)*(speed > 8 ? 46 : 30); bool run = speed > 8;
            for (int i = 0; i < 4; i++) { float ph = run ? (i < 2 ? 0 : 2.4f)+(i%2)*.5f : (i is 0 or 3 ? 0 : Mathf.PI); leg[i].localRotation = Quaternion.Euler(air ? (i < 2 ? -62 : 55) : Mathf.Sin(anim+ph)*amp,0,0); }
            float bob = Mathf.Abs(Mathf.Sin(anim))*.09f*Mathf.Clamp01(speed/6)+Mathf.Sin(Time.time*2.1f+anim*.01f)*.015f; body.localPosition = head.localPosition.y > 9 ? Vector3.zero : new Vector3(0,bob,0); tail.localRotation = Quaternion.Euler(run || air ? 12 : -8+Mathf.Sin(Time.time*2)*5,Mathf.Sin(Time.time*(run ? 9 : 3.5f))*17,0);
            float look = Hunting ? Mathf.Clamp(Mathf.Atan2(high-1.4f,Mathf.Max(d,.5f))*Mathf.Rad2Deg,-15,48) : Mathf.Sin(Time.time*.9f+heading)*6; head.localRotation = Quaternion.Slerp(head.localRotation,Quaternion.Euler(-look,Hunting ? 0 : Mathf.Sin(Time.time*.6f)*24,0),dt*7);
            var up = Vector3.up; if (!air) up = WorldData.I.terrain.terrainData.GetInterpolatedNormal((pos.x+WorldGen.Size/2)/WorldGen.Size,(pos.z+WorldGen.Size/2)/WorldGen.Size); var fw = Vector3.ProjectOnPlane(Fwd,up); root.SetPositionAndRotation(pos,Quaternion.Slerp(root.rotation,Quaternion.LookRotation(fw,up)*Quaternion.Euler(tilt,0,0),Mathf.Min(1,dt*14))); root.localScale = new Vector3(1,squash,1); Alert(dt);
        }
    }
    public class Frog : Predator
    {
        public int pad; Vector3 from, target; readonly Transform tongue, throat; readonly LineRenderer aim;
        public Frog(int k) : base("Frog","Giant Bullfrog",WorldData.I.pads[k],2.4f)
        {
            pad = k; tongue = root.Find("Tongue"); throat = root.Find("Throat"); tongue.gameObject.SetActive(false); aim = root.gameObject.AddComponent<LineRenderer>(); aim.sharedMaterial = WorldData.I.streakMat; aim.widthMultiplier = .16f; aim.positionCount = 2; aim.startColor = aim.endColor = Palette.Danger; aim.enabled = false; aim.shadowCastingMode = 0;
        }
        Vector3 Mouth => pos+Vector3.up*.74f+Fwd*.95f;
        public override void Tick(float dt, ButterflyController b, float k, bool live)
        {
            timer -= dt; float d = Vector3.Distance(pos,b.Pos); float sac = 1+Mathf.Sin(Time.time*(state == Hunt.Windup ? 22 : 5))*.2f; throat.localScale = Vector3.one*sac; float sq = 1+Mathf.Sin(Time.time*2.4f+pad)*.02f;
            switch (state)
            {
                case Hunt.Patrol:
                    if (live && d < 17.5f*b.Stealth && b.Pos.y-pos.y < 10.5f && b.Invulnerable <= 0) { Go(Hunt.Windup,.68f); AudioSynth.I.Play("frog",1,Random.Range(.9f,1.1f),pos); break; }
                    if (timer <= 0) { var ps = WorldData.I.pads; int best = -1; for (int i = 0; i < 24; i++) { int q = Random.Range(0,ps.Count); float s = Vector3.Distance(ps[q],pos); if (q != pad && s > 2 && s < 13) { best = q; break; } } if (best < 0) { timer = 2; break; } from = pos; pad = best; target = ps[best]; Go(Hunt.Hop,.65f); } break;
                case Hunt.Hop: { float p = 1-Mathf.Max(0,timer/.65f); Face(target,dt,10); pos = Vector3.Lerp(from,target,p)+Vector3.up*Mathf.Sin(p*Mathf.PI)*2.6f; sq = 1+.2f*Mathf.Sin(p*Mathf.PI); if (timer <= 0) { pos = target; Fx.I.Ring(pos+Vector3.up*.1f,Palette.Aqua,3,.5f); Go(Hunt.Patrol,Random.Range(2.4f,5f)); } break; }
                case Hunt.Windup: Face(b.Pos,dt,10); target = b.Pos; aim.enabled = true; aim.SetPosition(0,Mouth); aim.SetPosition(1,target); sq = .86f; if (timer <= 0) { aim.enabled = false; Go(Hunt.Strike,.28f); tongue.gameObject.SetActive(true); AudioSynth.I.Play("dash",.5f,1.7f,pos); } break;
                case Hunt.Strike: { float p = Mathf.Sin((1-Mathf.Max(0,timer)/.28f)*Mathf.PI); var m = Mouth; float len = Mathf.Min(24,Vector3.Distance(m,target)); var dir = (target-m).normalized; tongue.SetPositionAndRotation(m,Quaternion.LookRotation(dir)); tongue.localScale = new Vector3(1,1,Mathf.Max(.1f,len*p)); if (live && Catch(b,m+dir*len*p,1.85f)) { tongue.gameObject.SetActive(false); Go(Hunt.Cooldown,1.8f); } else if (timer <= 0) { tongue.gameObject.SetActive(false); Go(Hunt.Cooldown,1.4f); } break; }
                default: if (timer <= 0) Go(Hunt.Patrol,2); break;
            }
            root.SetPositionAndRotation(pos,Quaternion.Euler(0,heading*Mathf.Rad2Deg,0)); root.localScale = new Vector3(2-sq,sq,2-sq); Alert(dt);
        }
    }
    public class Raptor : Predator
    {
        readonly bool owl; float orbit; Vector3 centre; readonly Transform wl, wr, tl, tr; float pitch, bank;
        public Raptor(string n, Vector3 p) : base(n,n == "Owl" ? "Night Owl" : "Peregrine Hawk",p,1.7f) { owl = n == "Owl"; radius = 1.85f; wl = root.Find("WingL"); wr = root.Find("WingR"); tl = wl.Find("TipL"); tr = wr.Find("TipR"); orbit = Random.value*6.28f; centre = p; timer = 3; }
        public override void Tick(float dt, ButterflyController b, float k, bool live)
        {
            timer -= dt; float d = Vector3.Distance(pos,b.Pos), wantPitch = 0, h0 = heading, sp = owl ? 21 : 24.5f; float ground = WorldData.I.Floor(pos.x,pos.z)+1.4f;
            switch (state)
            {
                case Hunt.Patrol: case Hunt.Cooldown: {
                    orbit += dt*(owl ? .3f : .42f); centre = Vector3.Lerp(centre,b.Pos,dt*.25f); float r = owl ? 20 : 28; var t = centre+new Vector3(Mathf.Cos(orbit)*r,0,Mathf.Sin(orbit)*r); t.y = Mathf.Max(WorldData.I.Floor(t.x,t.z)+(owl ? 11 : 17),centre.y+(owl ? 5 : 8))+Mathf.Sin(Time.time*1.5f)*2;
                    var to = t-pos; float cap = state == Hunt.Cooldown ? 13 : 17; vel = Vector3.Lerp(vel,Vector3.ClampMagnitude(to*1.2f,cap),Mathf.Min(1,dt*2.2f)); pos += vel*dt; if (vel.sqrMagnitude > .5f) Face(pos+vel,dt,4); wantPitch = -vel.y*2;
                    if (state == Hunt.Cooldown) { if (timer <= 0) Go(Hunt.Patrol,3.2f); break; }
                    bool see = (b.Altitude > 10.5f && d < 38*b.Stealth) || d < (owl ? 26 : 21)*b.Stealth; if (DayNight.I.Wet > .75f && !owl) see = false; if (live && timer <= 0 && see && b.Invulnerable <= 0) { Go(Hunt.Windup,owl ? .8f : .62f); AudioSynth.I.Play(owl ? "owl" : "hawk",1,Random.Range(.93f,1.06f),pos); } break; }
                case Hunt.Windup: Face(b.Pos,dt,10); pos.y += 2.5f*dt; wantPitch = -18; if (timer <= 0) { Go(Hunt.Strike,1.25f); vel = (b.Pos-pos).normalized*sp*k; } break;
                case Hunt.Strike: if (timer > .65f) vel = Vector3.Lerp(vel,(b.Pos-pos).normalized*sp*k,Mathf.Min(1,dt*3)); pos += vel*dt; Face(pos+vel,dt,12); wantPitch = Mathf.Atan2(-vel.y,new Vector2(vel.x,vel.z).magnitude)*Mathf.Rad2Deg; Fx.I.Trail(pos,Palette.Cream*new Color(1,1,1,.4f),false); if (live && Catch(b,pos,radius)) Go(Hunt.Cooldown,2.4f); else if (pos.y <= ground || timer <= 0) { vel = new Vector3(vel.x*.5f,9,vel.z*.5f); Go(Hunt.Cooldown,2.2f); } break;
            }
            pos.y = Mathf.Max(pos.y,ground); bool dive = state == Hunt.Strike; anim += dt*(dive ? 3 : owl ? 6 : state == Hunt.Windup ? 15 : 8); float glide = !dive && state == Hunt.Patrol && Mathf.Sin(Time.time*.6f+orbit) > .1f ? .2f : 1; float a = dive ? 8 : Mathf.Sin(anim)*32*glide+6, t2 = dive ? -14 : Mathf.Sin(anim-.9f)*28*glide; float fold = dive ? 48 : 0;
            wl.localRotation = Quaternion.Slerp(wl.localRotation,Quaternion.Euler(0,-fold,-a),dt*16); wr.localRotation = Quaternion.Slerp(wr.localRotation,Quaternion.Euler(0,fold,a),dt*16); tl.localRotation = Quaternion.Euler(0,-fold*.6f,-t2); tr.localRotation = Quaternion.Euler(0,fold*.6f,t2);
            float turn = Mathf.DeltaAngle(h0*Mathf.Rad2Deg,heading*Mathf.Rad2Deg)/Mathf.Max(dt,.001f); bank = Mathf.Lerp(bank,Mathf.Clamp(-turn*.35f,-42,42),dt*4); pitch = Mathf.Lerp(pitch,Mathf.Clamp(wantPitch,-30,75),dt*7); root.SetPositionAndRotation(pos,Quaternion.Euler(pitch,heading*Mathf.Rad2Deg,bank)); Alert(dt); alert.rotation = Quaternion.identity;
        }
    }
}
