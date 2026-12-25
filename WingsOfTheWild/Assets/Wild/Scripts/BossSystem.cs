using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace Wild
{
    public enum Reign { Roam, Stalk, Roar, Slam, Swipe, Volley, Recover, Stagger, Dying, Gone }
    /// Gravemaw, the Withering King. He roams the whole island from the first minute; his heart only opens once all five Blooms are awake.
    /// Slams shake dawn lights loose: carry three, then dash through the heart. Five hits end him.
    public class BossSystem : MonoBehaviour
    {
        public static BossSystem I { get; private set; }
        public const string Name = "Gravemaw, the Withering King"; public const int MaxHp = 5, LightsNeeded = 3; const int WaveSeg = 96; const float WaveTop = 5.2f;
        class Orb { public Transform t; public Vector3 v; public float life; }
        class Thorn { public Transform t; public float age, size; }
        class Fallen { public Quaternion up, down; public float k, rest; public Collider col; }
        class Wave { public Vector3 at; public float r; public GameObject go; public Mesh mesh; public MeshRenderer mr; public readonly Vector3[] v = new Vector3[WaveSeg*2+2]; }

        public Vector3 pos; public float heading; public Reign State { get; private set; } = Reign.Roam; public int Hp { get; private set; } = MaxHp; public int Lights { get; private set; }
        public float Dread { get; private set; } public bool paused;
        public readonly List<(Transform t, float born)> motes = new();
        readonly List<Orb> orbs = new(); readonly List<Thorn> thorns = new(); readonly List<Wave> waves = new(); readonly Dictionary<Transform, Fallen> fallen = new(); readonly List<Transform> held = new();
        static readonly Collider[] hits = new Collider[24]; static readonly List<Transform> gone = new();

        GameObject root; Transform hips, torso, head, jaw, heart, seal, cloakL, cloakR, cloakIL, cloakIR; readonly Transform[] arm = new Transform[2], fore = new Transform[2], thigh = new Transform[2], shin = new Transform[2];
        Renderer heartR; MaterialPropertyBlock mpb; ColorAdjustments grade; Vignette vignette; float baseSat, baseVig, clock, attackCd, restT, interest, bored, walk, speed, lean; int lastStep, shots; bool struck; Vector3 way;

        public bool Alive => !GameDirector.I.Save.boss; public bool Vulnerable => GameDirector.I.BossReady;
        public bool Engaged => Alive && State != Reign.Roam && State != Reign.Gone; public bool FinalFight => Vulnerable && Engaged;
        public Vector3 Heart => heart.position; public float Rage => 1+.12f*(MaxHp-Hp); Vector3 Fwd => new(Mathf.Sin(heading),0,Mathf.Cos(heading));
        static Color Blight => Palette.Hex("#35F7D2"); static Color Dawn => Palette.Hex("#FFE08A");

        void Awake() { I = this; mpb = new MaterialPropertyBlock(); }
        void Start()
        {
            root = Instantiate(WorldData.I.Prefab("Gravemaw"),transform); var map = new Dictionary<string, Transform>(); foreach (var t in root.GetComponentsInChildren<Transform>()) map[t.name] = t;
            hips = map["Hips"]; torso = map["Torso"]; head = map["Head"]; jaw = map["Jaw"]; heart = map["Heart"]; seal = map["Seal"]; cloakL = map["CloakOuterL"]; cloakR = map["CloakOuterR"]; cloakIL = map["CloakInnerL"]; cloakIR = map["CloakInnerR"];
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "L" : "R"; arm[i] = map["UpperArm"+s]; fore[i] = map["Forearm"+s]; thigh[i] = map["Thigh"+s]; shin[i] = map["Shin"+s]; } heartR = heart.GetComponent<Renderer>();
            var vol = FindAnyObjectByType<Volume>(); if (vol && vol.profile.TryGet(out grade)) baseSat = grade.saturation.value; if (vol && vol.profile.TryGet(out vignette)) baseVig = vignette.intensity.value; ResetAll();
        }

        // ---------- run lifecycle ----------
        public void ResetAll()
        {
            if (!root) return; Clear(); foreach (var f in fallen) { f.Key.rotation = f.Value.up; if (f.Value.col) f.Value.col.enabled = true; } fallen.Clear();
            Hp = MaxHp; attackCd = 2; bored = 12; root.SetActive(Alive); root.transform.localScale = Vector3.one; var p = ButterflyController.I.Pos;
            for (int i = 0; i < 60; i++) { float a = Random.value*6.283f, r = Random.Range(170f,260f); var q = new Vector3(p.x+Mathf.Cos(a)*r,0,p.z+Mathf.Sin(a)*r); if (Walkable(q)) { pos = q; break; } }
            pos.y = Foot(pos); heading = Random.value*6.28f; Way(); Go(Alive ? Reign.Roam : Reign.Gone);
        }
        void Clear()
        {
            foreach (var o in orbs) Destroy(o.t.gameObject); orbs.Clear(); foreach (var t in thorns) Destroy(t.t.gameObject); thorns.Clear(); foreach (var w in waves) EndWave(w); waves.Clear(); ClearLights();
        }
        void ClearLights() { foreach (var m in motes) Destroy(m.t.gameObject); motes.Clear(); foreach (var h in held) Destroy(h.gameObject); held.Clear(); Lights = 0; }
        public void Go(Reign s) { State = s; clock = 0; struck = false; shots = 0; }
        public void Place(Vector3 p, float h) { pos = p; pos.y = Foot(p); heading = h; }

        // ---------- roaming ----------
        static float Foot(Vector3 p) => Mathf.Max(WorldData.I.Ground(p.x,p.z),-3.2f);
        static bool Sanctuary(Vector3 p, float m) { for (int i = 0; i < 5; i++) { var c = WorldGen.BloomXZ((Biome)i); if (new Vector2(p.x-c.x,p.z-c.y).sqrMagnitude < m*m) return true; } return false; }
        static bool Walkable(Vector3 p) => new Vector2(p.x,p.z).magnitude is > 40 and < 430 && WorldData.I.Ground(p.x,p.z) > -3 && !Sanctuary(p,52);
        void Way()
        {
            // two journeys in five drift toward the player, so he keeps turning up
            for (int i = 0; i < 24; i++) { bool near = Random.value < .4f; var c = near ? ButterflyController.I.Pos : pos; float a = Random.value*6.283f, r = near ? Random.Range(45f,120f) : Random.Range(80f,220f); way = new Vector3(c.x+Mathf.Cos(a)*r,0,c.z+Mathf.Sin(a)*r); if (Walkable(way)) return; } way = new Vector3(0,0,60);
        }
        void Stride(float sp, float dt)
        {
            speed = sp; var n = pos+Fwd*sp*dt; void Avoid(Vector2 c, float r) { var d = new Vector2(n.x-c.x,n.z-c.y); if (d.sqrMagnitude < r*r) { d = d.normalized*r; var side = new Vector3(d.y,0,-d.x)/r; float turn = Vector3.Dot(side,Fwd) < 0 ? -1 : 1; n = new Vector3(c.x+d.x,0,c.y+d.y)+side*turn*sp*dt*.8f; } }
            Avoid(Vector2.zero,24); for (int i = 0; i < 5; i++) Avoid(WorldGen.BloomXZ((Biome)i),42); var o = new Vector2(n.x,n.z); if (o.magnitude > 470) { o = o.normalized*470; n.x = o.x; n.z = o.y; } n.y = Mathf.Lerp(pos.y,Foot(n),Mathf.Min(1,dt*3)); pos = n; Topple();
        }
        void Topple()
        {
            int c = Physics.OverlapSphereNonAlloc(pos+Vector3.up*3,3.8f,hits,WorldData.I.obstacles); for (int i = 0; i < c; i++)
            {
                var t = hits[i].transform; if (hits[i] is not CapsuleCollider || !t.parent || t.parent.name != "Trees" || fallen.ContainsKey(t)) continue; var away = t.position-pos; away.y = 0; away = (away.normalized+Fwd*.6f).normalized;
                fallen[t] = new Fallen{up=t.rotation,down=Quaternion.AngleAxis(82,Vector3.Cross(Vector3.up,away))*t.rotation,col=hits[i]}; hits[i].enabled = false; AudioSynth.I.Play("crack",.7f,Random.Range(.8f,1.2f),t.position,false,130); Fx.I.Burst(t.position+Vector3.up*2,Palette.Dust*new Color(1,1,1,.6f),10,5,.6f);
            }
        }
        void Regrow(float dt)
        {
            gone.Clear(); foreach (var kv in fallen) { var f = kv.Value; f.rest += dt; bool up = f.rest > 28 && (kv.Key.position-pos).sqrMagnitude > 3600; f.k = Mathf.MoveTowards(f.k,up ? 0 : 1,dt*(up ? .35f : 1.1f)); kv.Key.rotation = Quaternion.Slerp(f.up,f.down,f.k*f.k); if (up && f.k <= 0) { f.col.enabled = true; gone.Add(kv.Key); } } foreach (var g in gone) fallen.Remove(g);
        }
        void Turn(Vector3 to, float dt, float rate) { float w = Mathf.Atan2(to.x-pos.x,to.z-pos.z)*Mathf.Rad2Deg; heading = Mathf.MoveTowardsAngle(heading*Mathf.Rad2Deg,w,rate*dt)*Mathf.Deg2Rad; }

        // ---------- mind ----------
        void Update()
        {
            var g = GameDirector.I; var b = ButterflyController.I; float dt = Mathf.Min(Time.deltaTime,.05f); bool live = g.State == RunState.Playing && !paused; float d = new Vector2(b.Pos.x-pos.x,b.Pos.z-pos.z).magnitude;
            float want = Alive && g.State != RunState.Title ? Mathf.Clamp01((115-d)/75f) : 0; if (FinalFight) want = Mathf.Max(want,.85f); Dread = Mathf.MoveTowards(Dread,want,dt*.45f);
            if (grade) grade.saturation.value = Mathf.Lerp(baseSat,-34,Dread); if (vignette) vignette.intensity.value = Mathf.Lerp(baseVig,.36f,Dread); AudioSynth.I.boss = Alive && live ? (Engaged ? 1 : Dread*.45f) : 0;
            Regrow(dt); if (dt <= 0) return; if (State != Reign.Gone) { if (!paused) Think(b,g,d,dt,live); Pose(b,dt); } Hazards(b,g,dt,live); Dawnlight(b,g,dt,live);
        }
        void Think(ButterflyController b, GameDirector g, float d, float dt, bool live)
        {
            clock += dt; speed = 0; attackCd -= dt; bored -= dt; bool safe = !Vulnerable && Sanctuary(b.Pos,46); if (seal.gameObject.activeSelf == Vulnerable) { seal.gameObject.SetActive(!Vulnerable); if (Vulnerable && live) Fx.I.Burst(Heart,Blight,40,14,.6f); }
            switch (State)
            {
                case Reign.Roam: if (new Vector2(way.x-pos.x,way.z-pos.z).magnitude < 8) Way(); Turn(way,dt,34); Stride(5.4f,dt); if (live && !safe && (Vulnerable ? d < 65 : bored <= 0 && d < 55*b.Stealth) && b.Invulnerable <= 0) Challenge(); break;
                case Reign.Roar: Turn(b.Pos,dt,120); if (!struck && clock > .45f) { struck = true; AudioSynth.I.Play("roar",1,1,Heart,false,260); ChaseCamera.I.Kick(.8f*Close(d,90)); Fx.I.Ring(head.position,Blight,26,1.1f); Fx.I.Burst(head.position,Blight,26,15,.5f); } if (clock > 2.3f) { attackCd = .6f; Go(Reign.Stalk); } break;
                case Reign.Stalk:
                    interest -= dt; Turn(b.Pos,dt,70*Rage); if (d > 8) Stride((Vulnerable ? 7.4f : 6.6f)*Rage,dt); if (!live || safe || d > (Vulnerable ? 125 : 88) || (!Vulnerable && interest <= 0)) { Leave(); break; } if (attackCd <= 0) Attack(b,d); break;
                case Reign.Slam: Turn(b.Pos,dt,clock < .8f ? 60 : 0); if (!struck && clock > 1.2f/Rage+.12f) { struck = true; Impact(b,d); } if (clock > 1.2f/Rage+.55f) Rest(2.1f); break;
                case Reign.Swipe: if (clock < .75f) Turn(b.Pos,dt,95); if (clock > .75f && clock < 1.15f) { if (!struck) { struck = true; AudioSynth.I.Play("dash",1,.45f,Heart,false,130); } var to = b.Pos-pos; float ang = Vector3.Angle(Fwd,new Vector3(to.x,0,to.z)); if (live && d < 14 && ang < 80 && to.y > 1 && to.y < 16.5f) g.Hurt("Swept aside by Gravemaw"); Fx.I.Mote(fore[0].position+fore[0].up*-4,Random.insideUnitSphere*3,Blight,.6f,.6f); } if (clock > 1.4f) Rest(1.5f); break;
                case Reign.Volley: { Turn(b.Pos,dt,80); int n = 3+(MaxHp-Hp)/2; if (shots < n && clock > .7f+shots*.32f) { shots++; Spit(b); } if (clock > .7f+n*.32f+.5f) Rest(1.6f); break; }
                case Reign.Recover: if (clock > restT) { attackCd = Random.Range(.5f,1.2f)/Rage; Go(Reign.Stalk); } break;
                case Reign.Stagger: if (clock > 3.2f) { Go(Reign.Roar); clock = .1f; } break;
                case Reign.Dying: Fall(dt); break;
            }
        }
        static float Close(float d, float far) => Mathf.Clamp01(1-d/far);
        public void Challenge() { interest = 16; Go(Reign.Roar); if (Vulnerable) HudController.I.Banner("Gravemaw","The Withering King. Gather his stolen light and strike the heart.",Blight); else HudController.I.Toast("Gravemaw has seen you! His heart is sealed. Flee, or reach a Bloom.","bad"); }
        void Leave() { bored = 18; Way(); Go(Reign.Roam); }
        void Rest(float t) { Go(Reign.Recover); restT = t/Rage; }
        void Attack(ButterflyController b, float d)
        {
            float up = b.Pos.y-pos.y; bool needLight = Vulnerable && motes.Count == 0 && Lights < LightsNeeded; if (d < 13 && up < 16.5f && Random.value < .5f) Go(Reign.Swipe); else if (d < 34 && (needLight || Random.value < .55f)) Go(Reign.Slam); else if (d < 72) Go(Reign.Volley); else return;
            AudioSynth.I.Play("growl",1,.45f,Heart,false,150);
        }

        // ---------- attacks ----------
        void Impact(ButterflyController b, float d)
        {
            var at = pos+Fwd*6; at.y = WorldData.I.Floor(at.x,at.z); AudioSynth.I.Play("quake",1,1,at,false,220); ChaseCamera.I.Kick(1.2f*Close(d,80)); Fx.I.Burst(at+Vector3.up,Palette.Dust,46,17,1.1f); Fx.I.Burst(at+Vector3.up,Blight,30,14,.6f);
            waves.Add(NewWave(at)); int n = 6+2*(MaxHp-Hp); for (int i = 0; i < n; i++) { float a = i*6.283f/n+Random.value*.7f, r = Random.Range(8f,27f); Grow(new Vector3(at.x+Mathf.Cos(a)*r,0,at.z+Mathf.Sin(a)*r)); }
            if (Vulnerable) for (int i = 0; i < 3 && motes.Count < 6; i++) { float a = Random.value*6.283f, r = Random.Range(11f,24f); var p = new Vector3(at.x+Mathf.Cos(a)*r,0,at.z+Mathf.Sin(a)*r); p.y = WorldData.I.Floor(p.x,p.z)+Random.Range(6.5f,11f); motes.Add((Mote(p,1.5f),Time.time)); Fx.I.Burst(p,Dawn,14,5,.35f); }
        }
        /// A glowing wall that hugs the terrain. Its height is exactly what a flyer has to clear.
        Wave NewWave(Vector3 at)
        {
            var o = new GameObject("Shockwave",typeof(MeshFilter),typeof(MeshRenderer)); o.transform.SetParent(transform); var w = new Wave{at=at,r=3,go=o,mesh=new Mesh{name="Shockwave"},mr=o.GetComponent<MeshRenderer>()}; w.mesh.MarkDynamic(); o.GetComponent<MeshFilter>().sharedMesh = w.mesh; w.mr.sharedMaterial = WorldData.I.beamMat; w.mr.shadowCastingMode = ShadowCastingMode.Off;
            var uv = new Vector2[WaveSeg*2+2]; var col = new Color[uv.Length]; var ix = new int[WaveSeg*6]; for (int k = 0; k <= WaveSeg; k++) { uv[k*2] = new Vector2(k*4f/WaveSeg,.1f); uv[k*2+1] = new Vector2(k*4f/WaveSeg,.8f); col[k*2] = col[k*2+1] = Color.white; if (k < WaveSeg) { int q = k*2, z = k*6; ix[z] = q; ix[z+1] = q+1; ix[z+2] = q+2; ix[z+3] = q+2; ix[z+4] = q+1; ix[z+5] = q+3; } }
            w.mesh.vertices = w.v; w.mesh.uv = uv; w.mesh.colors = col; w.mesh.triangles = ix; return w;
        }
        static void EndWave(Wave w) { Destroy(w.mesh); Destroy(w.go); }
        void Grow(Vector3 p) { p.y = WorldData.I.Ground(p.x,p.z); if (p.y < -1.5f || Sanctuary(p,24) || new Vector2(p.x,p.z).magnitude < 20) return; var t = Instantiate(WorldData.I.Prefab("BlightThorn"),p+Vector3.down*6,Quaternion.Euler(0,Random.value*360,0),transform).transform; float s = Random.Range(1f,1.7f); t.localScale = Vector3.one*s; thorns.Add(new Thorn{t=t,size=s}); }
        void Spit(ButterflyController b)
        {
            var from = head.position+head.forward*3.2f; var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(q.GetComponent<Collider>()); q.name = "Blight"; q.transform.SetParent(transform); q.transform.position = from; q.transform.localScale = Vector3.one*1.5f; var r = q.GetComponent<Renderer>(); r.sharedMaterial = WorldData.I.glowMat; r.shadowCastingMode = ShadowCastingMode.Off; Paint(r,Blight,1.4f);
            var aim = b.Pos+b.Velocity*.35f-from; orbs.Add(new Orb{t=q.transform,v=(aim.normalized+Random.insideUnitSphere*.12f).normalized*(17.5f+Rage*2),life=4.6f}); AudioSynth.I.Play("blight",.9f,Random.Range(.85f,1.1f),from,false,140);
        }
        void Paint(Renderer r, Color c, float e) { mpb.Clear(); mpb.SetColor("_BaseColor",c); mpb.SetColor("_Emission",c.linear*e); r.SetPropertyBlock(mpb); }
        void Hazards(ButterflyController b, GameDirector g, float dt, bool live)
        {
            for (int i = orbs.Count-1; i >= 0; i--)
            {
                var o = orbs[i]; o.life -= dt; var to = b.Pos-o.t.position; if (o.life > 2.6f) o.v = Vector3.RotateTowards(o.v,to.normalized*o.v.magnitude,.75f*dt,0); o.t.position += o.v*dt; Fx.I.Trail(o.t.position,Blight,true); bool hit = live && to.magnitude < 1.7f; if (hit) g.Hurt("Withered by Gravemaw's blight");
                if (hit || o.life <= 0 || o.t.position.y < WorldData.I.Floor(o.t.position.x,o.t.position.z)+.4f) { Fx.I.Burst(o.t.position,Blight,14,6,.35f); Destroy(o.t.gameObject); orbs.RemoveAt(i); }
            }
            for (int i = waves.Count-1; i >= 0; i--)
            {
                var w = waves[i]; w.r += 23*dt; float fade = Mathf.Clamp01((36-w.r)/12f); mpb.Clear(); mpb.SetColor("_Tint",Blight*new Color(1.8f,1.8f,1.8f,fade)); w.mr.SetPropertyBlock(mpb);
                for (int k = 0; k <= WaveSeg; k++) { float a = k/(float)WaveSeg*6.2832f; var p = new Vector3(w.at.x+Mathf.Cos(a)*w.r,0,w.at.z+Mathf.Sin(a)*w.r); p.y = WorldData.I.Floor(p.x,p.z); w.v[k*2] = p-Vector3.up*.6f; w.v[k*2+1] = p+Vector3.up*(WaveTop+.6f); if (k%8 == Time.frameCount%8 && fade > .3f) Fx.I.Mote(p,Vector3.up*7,Palette.Dust*new Color(1,1,1,.55f),.7f,.5f); }
                w.mesh.vertices = w.v; w.mesh.RecalculateBounds();
                float r = new Vector2(b.Pos.x-w.at.x,b.Pos.z-w.at.z).magnitude; if (live && fade > .15f && Mathf.Abs(r-w.r) < 1.6f && b.Altitude < WaveTop) g.Hurt("Shattered by Gravemaw's shockwave"); if (w.r > 36) { EndWave(w); waves.RemoveAt(i); }
            }
            for (int i = thorns.Count-1; i >= 0; i--)
            {
                var t = thorns[i]; t.age += dt; float k = t.age < .5f ? Mathf.SmoothStep(0,1,t.age/.5f) : Mathf.Clamp01((15-t.age)/2); var p = t.t.position; float y = WorldData.I.Ground(p.x,p.z); t.t.position = new Vector3(p.x,y-(1-k)*4.4f*t.size,p.z);
                if (live && k > .8f && new Vector2(b.Pos.x-p.x,b.Pos.z-p.z).magnitude < 1.35f*t.size && b.Pos.y < y+3.3f*t.size) g.Hurt("Torn by blight thorns"); if (t.age > 15) { Destroy(t.t.gameObject); thorns.RemoveAt(i); }
            }
        }

        // ---------- dawn lights and the heart ----------
        Transform Mote(Vector3 p, float s) { var t = Instantiate(WorldData.I.Prefab("Spark"),p,Quaternion.identity,transform).transform; t.localScale = Vector3.one*s; foreach (var r in t.GetComponentsInChildren<Renderer>()) Paint(r,Dawn,2.6f); return t; }
        void Dawnlight(ButterflyController b, GameDirector g, float dt, bool live)
        {
            for (int i = motes.Count-1; i >= 0; i--)
            {
                var (t,born) = motes[i]; t.Rotate(0,dt*110,0); float left = 20-(Time.time-born); t.localScale = Vector3.one*1.5f*Mathf.Clamp01(left/2); if (Random.value < dt*6) Fx.I.Mote(t.position,Vector3.up,Dawn,.3f,1.2f); bool take = live && Lights < LightsNeeded && (t.position-b.Pos).magnitude < 3.2f;
                if (take) { Lights++; held.Add(Mote(t.position,.5f)); AudioSynth.I.Play("wisp",.9f,1+.15f*Lights); Fx.I.Ring(t.position,Dawn,7,.6f); g.AddScore(150,t.position,"+150",Dawn); HudController.I.Toast(Lights < LightsNeeded ? $"Dawn light {Lights}/{LightsNeeded}" : "The dawn is with you! DASH through Gravemaw's heart!","gold"); }
                if (take || left <= 0) { Destroy(t.gameObject); motes.RemoveAt(i); }
            }
            for (int i = 0; i < held.Count; i++) { float a = Time.time*3+i*2.094f; held[i].position = Vector3.Lerp(held[i].position,b.Pos+new Vector3(Mathf.Cos(a)*1.5f,.5f,Mathf.Sin(a)*1.5f),Mathf.Min(1,dt*9)); }
            if (State is Reign.Dying or Reign.Gone) return; bool ready = Lights >= LightsNeeded; Paint(heartR,ready ? Dawn : Blight,(Vulnerable ? 1.7f : .5f)+(ready ? 1.6f : .5f)*Mathf.Sin(Time.time*(ready ? 9 : 3.2f))); heart.localScale = Vector3.one*(1+.08f*Mathf.Sin(Time.time*(ready ? 9 : 3.2f)));
            if (live && ready && Vulnerable && b.DashT > 0 && (Heart-b.Pos).magnitude < 4.6f) Strike(b,g);
        }
        public void Strike(ButterflyController b, GameDirector g)
        {
            var c = Palette.Biome((Biome)(MaxHp-Hp)); Hp--; ClearLights(); orbs.ForEach(o => o.life = 0); b.Invulnerable = Mathf.Max(b.Invulnerable,2.6f); b.Refill(45); AudioSynth.I.Play("awaken",.8f,1.2f); AudioSynth.I.Play("quake",.8f,1.5f); HudController.I.Flash(c,.55f); ChaseCamera.I.Kick(1); Fx.I.Ring(Heart,c,30,1.1f); Fx.I.Burst(Heart,c,60,19,.6f); Fx.I.Burst(Heart,c,40,12,.6f,true); g.AddScore(800,Heart,"+800",c);
            if (Hp <= 0) { Clear(); Go(Reign.Dying); return; } Go(Reign.Stagger); if (Hp == 2) { b.Lives = 2; HudController.I.Toast("His grip is failing! The dawn restores your lives.","good"); } else HudController.I.Toast($"The heart cracks! {Hp} to go. He is angrier now.","gold");
        }
        void Fall(float dt)
        {
            if (Random.value < dt*26) Fx.I.Burst(torso.position+Random.insideUnitSphere*5,Palette.Biome((Biome)Random.Range(0,5)),7,9,.5f,Random.value < .6f); if (clock > 3.6f) root.transform.localScale = Vector3.one*Mathf.Clamp01(1-(clock-3.6f)/2.2f); if (clock < 5.8f) return;
            root.SetActive(false); Fx.I.Ring(pos+Vector3.up*6,Palette.Gold,60,2); Go(Reign.Gone); GameDirector.I.BossFelled();
        }

        // ---------- body ----------
        static void Rot(Transform t, float x, float y, float z, float k) => t.localRotation = Quaternion.Slerp(t.localRotation,Quaternion.Euler(x,y,z),k);
        void Pose(ButterflyController b, float dt)
        {
            float t = Time.time, k = Mathf.Min(1,dt*7), mv = Mathf.Clamp01(speed/5); walk += speed*dt*6.2832f/11.5f; float s = Mathf.Sin(walk), breathe = Mathf.Sin(t*1.5f);
            int step = Mathf.FloorToInt(walk/Mathf.PI); if (step != lastStep) { lastStep = step; if (speed > 1) Step(b,step%2 == 0 ? 0 : 1); }
            float tx = 9+breathe*1.5f, ty = s*6*mv, tz = 0, hx = -4, jx = 3+breathe*2, drop = 0, thighBend = 0; Vector3 aL = new(-6-s*24*mv,0,-7), aR = new(-6+s*24*mv,0,7); float fL = -22, fR = -18, fast = k;
            switch (State)
            {
                case Reign.Roar: tx = -14; hx = -20; jx = 34+Mathf.Sin(t*40)*3; aL = new(-35,0,-62); aR = new(-35,0,62); fL = fR = -48; break;
                case Reign.Slam: { bool up = clock < 1.2f/Rage; if (up) { tx = -17; hx = -8; aL = new(-165,0,-14); aR = new(-165,0,14); fL = fR = -28; jx = 18; } else { tx = 50; hx = -30; aL = new(-62,0,-6); aR = new(-62,0,6); fL = fR = -4; drop = 1.5f; thighBend = 26; fast = Mathf.Min(1,dt*17); jx = 30; } break; }
                case Reign.Swipe: if (clock < .75f) { ty = -38; tx = 12; aL = new(-55,0,-95); fL = -30; } else { ty = 52; tx = 26; aL = new(-82,55,-10); fL = -10; fast = Mathf.Min(1,dt*15); } jx = 20; break;
                case Reign.Volley: tx = clock < .7f ? -10 : 16; hx = -6; jx = clock < .7f ? 10 : 36; aL = new(18,0,-38); aR = new(18,0,38); break;
                case Reign.Recover: tx = 24+breathe*4; hx = -6; jx = 14; aL = new(-30,0,-6); aR = new(-30,0,6); drop = .4f; thighBend = 8; break;
                case Reign.Stagger: tx = 32+Mathf.Sin(t*17)*3; ty = Mathf.Sin(t*5)*9; hx = 18; jx = 28; aL = new(-48,30,-4); aR = new(-48,-30,4); fL = fR = -70; drop = 2.2f; thighBend = 42; break;
                case Reign.Dying: tx = 46; hx = 26; jx = 32; aL = new(-25,0,-16); aR = new(-25,0,16); drop = 3.3f; thighBend = 62; fast = Mathf.Min(1,dt*2.4f); break;
            }
            hips.localPosition = Vector3.Lerp(hips.localPosition,new Vector3(0,7.3f-drop+Mathf.Abs(s)*.28f*mv-.14f*mv,0),fast); Rot(hips,0,s*5*mv,s*2.5f*mv,fast); Rot(torso,tx,ty,tz-s*3*mv,fast); Rot(arm[0],aL.x,aL.y,aL.z,fast); Rot(arm[1],aR.x,aR.y,aR.z,fast); Rot(fore[0],fL,0,0,fast); Rot(fore[1],fR,0,0,fast); Rot(jaw,jx,0,0,Mathf.Min(1,dt*14));
            for (int i = 0; i < 2; i++) { float q = i == 0 ? s : -s, lift = Mathf.Max(0,Mathf.Cos(walk+(i == 0 ? 0 : Mathf.PI))); Rot(thigh[i],-q*25*mv-lift*16*mv-thighBend,0,0,fast); Rot(shin[i],lift*40*mv+thighBend*1.75f,0,0,fast); }
            bool watch = Engaged && State != Reign.Dying && State != Reign.Stagger; float yaw = 0, pit = hx; if (watch) { var to = Quaternion.Inverse(root.transform.rotation)*(b.Pos-head.position); yaw = Mathf.Clamp(Mathf.Atan2(to.x,Mathf.Max(.1f,to.z))*Mathf.Rad2Deg,-48,48); pit = Mathf.Clamp(-Mathf.Atan2(to.y,new Vector2(to.x,to.z).magnitude)*Mathf.Rad2Deg,-38,30)-tx*.6f; } else if (State == Reign.Roam) yaw = Mathf.Sin(t*.45f)*24; Rot(head,pit,yaw,0,Mathf.Min(1,dt*4));
            lean = Mathf.Lerp(lean,Mathf.Clamp(speed*1.8f+(State == Reign.Slam && struck ? -14 : 0),-20,20),dt*3); float fl = Mathf.Sin(t*1.7f)*2.4f; Rot(cloakL,lean+fl-tx*.35f,-3,-3+fl*.5f,k); Rot(cloakR,lean-fl-tx*.35f,3,3+fl*.5f,k); Rot(cloakIL,lean*.8f-fl*.6f-tx*.35f,0,0,k); Rot(cloakIR,lean*.8f+fl*.6f-tx*.35f,0,0,k);
            root.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,heading*Mathf.Rad2Deg,0));
        }
        void Step(ButterflyController b, int side)
        {
            float d = Vector3.Distance(pos,b.Pos); var at = shin[side].position; at.y = WorldData.I.Floor(at.x,at.z)+.4f; AudioSynth.I.Play("stomp",1,Random.Range(.9f,1.08f),at,false,170); if (d > 150) return; ChaseCamera.I.Kick(.34f*Close(d,70)); bool wet = WorldData.I.Ground(at.x,at.z) < 0; Fx.I.Burst(at,wet ? Palette.Aqua*new Color(1,1,1,.7f) : Palette.Dust*new Color(1,1,1,.7f),12,6,.8f); if (wet) Fx.I.Ring(at,Palette.Aqua,9,.8f);
        }
    }
}
