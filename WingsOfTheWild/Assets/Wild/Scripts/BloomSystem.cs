using System.Collections; using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    /// The journey: gather three sparks around each dormant Ancient Bloom, carry them to its heart, then wake the Elder Tree.
    public class BloomSystem : MonoBehaviour
    {
        public static BloomSystem I { get; private set; }
        public class Bloom { public Biome biome; public Transform root; public Transform[] petals; public Quaternion[] closed, open; public Renderer heart; public List<Renderer> tint = new(); public Transform beam; public float open01; public bool awake; public int got; public readonly List<Transform> sparks = new(); public readonly List<bool> taken = new(); public Vector3 Heart => root.position+Vector3.up*6.4f; }
        public readonly List<Bloom> blooms = new(); public Transform elder; public readonly List<ButterflyVisual> friends = new(); readonly List<Vector3> trail = new(); float elderT; Transform elderBeam; MaterialPropertyBlock mpb;
        public Vector3 ElderHeart => elder.position+Vector3.up*24; public Bloom Target { get; private set; }
        void Awake() { I = this; mpb = new MaterialPropertyBlock(); }
        void Start()
        {
            for (int i = 0; i < 5; i++)
            {
                var b = new Bloom{biome=(Biome)i}; var c = WorldGen.BloomXZ(b.biome); b.root = Instantiate(WorldData.I.Prefab("AncientBloom"),new Vector3(c.x,WorldData.I.Ground(c.x,c.y),c.y),Quaternion.Euler(0,i*40,0),transform).transform;
                b.petals = new Transform[12]; b.closed = new Quaternion[12]; b.open = new Quaternion[12];
                for (int k = 0; k < 12; k++) { var p = b.petals[k] = b.root.Find("Petal"+k); bool inner = k >= 7; float a = (inner ? (k-7+.5f)/5f : k/7f)*Mathf.PI*2; var ax = new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a)); b.closed[k] = Quaternion.AngleAxis(inner ? 10 : 8,ax); b.open[k] = Quaternion.AngleAxis(inner ? -38 : -72,ax); b.tint.Add(p.GetComponentInChildren<Renderer>()); }
                b.heart = b.root.Find("Heart").GetComponent<Renderer>(); b.beam = Beam(b.root,Palette.Biome(b.biome),5,130); 
                for (int s = 0; s < 3; s++) { var g = Instantiate(WorldData.I.Prefab("Spark"),transform).transform; g.localScale = Vector3.one*1.25f; Tint(g.GetComponentsInChildren<Renderer>(),Palette.Biome(b.biome),2.2f); var bm = Beam(g,Palette.Biome(b.biome),.5f,9); bm.localPosition = Vector3.up*7; b.sparks.Add(g); b.taken.Add(false); }
                blooms.Add(b);
            }
            elderBeam = Beam(elder,Palette.Gold,9,170); ResetAll();
        }
        Transform Beam(Transform parent, Color c, float r, float h) { var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(b.GetComponent<Collider>()); b.name = "Beam"; var t = b.transform; t.SetParent(parent,false); t.localScale = new Vector3(r,h/2,r); t.localPosition = Vector3.up*(h/2+5); var q = b.GetComponent<Renderer>(); q.sharedMaterial = WorldData.I.beamMat; q.shadowCastingMode = 0; mpb.Clear(); mpb.SetColor("_Tint",c*new Color(1,1,1,.32f)); q.SetPropertyBlock(mpb); return t; }
        void Tint(IEnumerable<Renderer> rs, Color c, float e) { mpb.Clear(); mpb.SetColor("_BaseColor",c); mpb.SetColor("_Emission",c.linear*e); foreach (var r in rs) r.SetPropertyBlock(mpb); }
        void Look(Bloom b) { var c = Palette.Biome(b.biome); var grey = Color.Lerp(c,Palette.Hex("#8C8794"),.62f*(1-b.open01)); Tint(b.tint,grey,.12f*b.open01); Tint(new[]{b.heart},c,Mathf.Lerp(.12f,2.6f,b.open01)); b.beam.gameObject.SetActive(!b.awake); for (int k = 0; k < 12; k++) { float o = Mathf.Clamp01(b.open01*1.5f-(k%7)*.07f); o = o*o*(3-2*o); b.petals[k].localRotation = Quaternion.SlerpUnclamped(b.closed[k],b.open[k],o); } }
        public void ResetAll()
        {
            foreach (var f in friends) if (f) Destroy(f.gameObject); friends.Clear(); elderT = 0; elderBeam.gameObject.SetActive(GameDirector.I.ElderReady);
            foreach (var b in blooms) { b.awake = GameDirector.I.HasBloom(b.biome); b.open01 = b.awake ? 1 : 0; b.got = 0; for (int s = 0; s < 3; s++) { b.taken[s] = false; b.sparks[s].gameObject.SetActive(!b.awake); b.sparks[s].position = SparkHome(b,s); } Look(b); if (b.awake) Friend(b.biome); }
        }
        public void ShowElder() => elderBeam.gameObject.SetActive(GameDirector.I.ElderReady);
        public Vector3 SparkHome(Bloom b, int s) { float a = s*2.094f+(int)b.biome*.8f+.5f, r = 34+s*13; var p = b.root.position+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r); p.y = WorldData.I.Floor(p.x,p.z)+(s == 0 ? 2.4f : s == 1 ? 6.5f : 13f); return p; }
        void Friend(Biome b) { var g = Instantiate(WorldData.I.Prefab("Butterfly"),ButterflyController.I.Pos,Quaternion.identity,transform); g.transform.localScale = Vector3.one*.36f; var v = g.AddComponent<ButterflyVisual>(); v.SetTheme(GameDirector.I.Theme(b switch { Biome.Meadow => "Monarch", Biome.Blossom => "Empress", Biome.Frost => "Frostwing", Biome.Ember => "Emberwing", _ => "Lunar" })); friends.Add(v); }
        public void Collect(Bloom b, int s) { if (b.awake || b.taken[s]) return; b.taken[s] = true; b.got++; var c = Palette.Biome(b.biome); AudioSynth.I.Play("wisp",.9f,1+.12f*b.got); Fx.I.Burst(b.sparks[s].position,c,24,7,.34f); Fx.I.Ring(b.sparks[s].position,c,7,.6f); GameDirector.I.AddScore(250,b.sparks[s].position,"+250",c); HudController.I.Toast(b.got < 3 ? $"Petal spark {b.got}/3" : "All sparks gathered! Return to the Bloom's heart.","gold"); }
        public void Awaken(Bloom b) { if (b.awake) return; b.awake = true; foreach (var s in b.sparks) s.gameObject.SetActive(false); StartCoroutine(Ceremony(b)); }
        IEnumerator Ceremony(Bloom b)
        {
            var c = Palette.Biome(b.biome); GameDirector.I.Awakened(b.biome); ButterflyController.I.Invulnerable = 7; AudioSynth.I.Play("awaken",1); HudController.I.Flash(c,.6f); ChaseCamera.I.Kick(.35f); Friend(b.biome); elderBeam.gameObject.SetActive(GameDirector.I.ElderReady);
            for (float t = 0; t < 3.2f; t += Time.deltaTime) { b.open01 = Mathf.Clamp01(t/2.4f); Look(b); if (Random.value < Time.deltaTime*22) Fx.I.Burst(b.Heart,c,6,11,.45f,Random.value < .5f); if (Random.value < Time.deltaTime*3) Fx.I.Ring(b.Heart,c,22,1.3f); yield return null; } b.open01 = 1; Look(b);
        }
        void Update()
        {
            var g = GameDirector.I; var pl = ButterflyController.I; float t = Time.time, dt = Time.deltaTime; Target = null; float best = 1e9f;
            foreach (var b in blooms)
            {
                if (b.awake) { if ((b.Heart-pl.Pos).sqrMagnitude < 8100 && Random.value < dt*7) Fx.I.Mote(b.Heart+Random.insideUnitSphere*2.5f,Vector3.up*Random.Range(.6f,1.8f)+Random.insideUnitSphere*.6f,Palette.Biome(b.biome),.35f,3); continue; }
                float d = Vector3.Distance(b.root.position,pl.Pos); if (d < best) { best = d; Target = b; } b.beam.gameObject.SetActive(d > 24);
                for (int s = 0; s < 3; s++)
                {
                    var q = b.sparks[s]; if (b.taken[s]) { float a = t*2.2f+s*2.094f; q.position = Vector3.Lerp(q.position,pl.Pos+new Vector3(Mathf.Cos(a)*1.7f,.5f+Mathf.Sin(t*3+s)*.3f,Mathf.Sin(a)*1.7f),Mathf.Min(1,dt*7)); q.localScale = Vector3.one*.42f; } else { q.position = SparkHome(b,s)+Vector3.up*Mathf.Sin(t*1.6f+s)*.5f; q.localScale = Vector3.one*1.25f; if (g.State == RunState.Playing && Vector3.Distance(q.position,pl.Pos) < 2.6f) Collect(b,s); }
                    q.Rotate(0,dt*80,0,Space.World);
                }
                if (b.got >= 3 && g.State == RunState.Playing && Vector3.Distance(b.Heart,pl.Pos) < 5) Awaken(b);
            }
            if (g.ElderReady && g.State == RunState.Playing) { var e = pl.Pos-elder.position; if (new Vector2(e.x,e.z).magnitude < 19 && e.y > 17 && e.y < 52) { elderT += dt; if (Random.value < dt*20) Fx.I.Burst(pl.Pos,Palette.Gold,4,5); if (elderT > 2) StartCoroutine(ElderCeremony()); } }
            Friends(pl,t,dt);
        }
        IEnumerator ElderCeremony()
        {
            GameDirector.I.ElderAwakened(); elderBeam.gameObject.SetActive(false); ButterflyController.I.Invulnerable = 12; ButterflyController.I.Rush = 12; AudioSynth.I.Play("awaken",1); HudController.I.Flash(Palette.Gold,.8f);
            for (float t = 0; t < 9; t += Time.deltaTime) { if (Random.value < Time.deltaTime*16) Fx.I.Burst(elder.position+Vector3.up*34+Vector3.Scale(Random.insideUnitSphere,new Vector3(18,9,18)),Palette.Biome((Biome)Random.Range(0,5)),14,9,.7f,Random.value < .5f); if (Random.value < Time.deltaTime) { Fx.I.Ring(elder.position+Vector3.up*30,Palette.Gold,55,2); AudioSynth.I.Play("gold",.5f,Random.Range(.7f,1.2f)); } yield return null; }
        }
        void Friends(ButterflyController pl, float t, float dt)
        {
            if (trail.Count == 0 || (trail[0]-pl.Pos).sqrMagnitude > .5f) { trail.Insert(0,pl.Pos); if (trail.Count > 50) trail.RemoveAt(50); }
            for (int i = 0; i < friends.Count; i++) { var f = friends[i].transform; var a = trail[Mathf.Min(trail.Count-1,4+i*3)]+new Vector3(Mathf.Sin(t*1.7f+i*2),.8f+Mathf.Sin(t*2.6f+i)*.5f,Mathf.Cos(t*1.4f+i*2))*1.3f; var v = a-f.position; if (v.sqrMagnitude > 3600) f.position = a; f.position += v*Mathf.Min(1,dt*3); if (v.sqrMagnitude > .05f) f.rotation = Quaternion.Slerp(f.rotation,Quaternion.LookRotation(new Vector3(v.x,v.y*.3f,v.z)+pl.Velocity*.1f+f.forward*.05f),dt*5); friends[i].Flap(t*17+i*2); }
        }
    }
}
