using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    /// Things to find and ride: thermals, wind-ring courses, nectar blossoms and hidden wisps.
    public class WorldToys : MonoBehaviour
    {
        public static WorldToys I { get; private set; } public class Ring { public Transform t; public int course; public float cd; } public class Nectar { public Transform t; public float store = 60; }
        public readonly List<Ring> rings = new(); public readonly List<Nectar> nectar = new(); public readonly Dictionary<int, Transform> wisps = new(); MaterialPropertyBlock mpb; int chain; float chainT, moteT; Vector3 last; public int WispTotal => WorldData.I.wisps.Count;
        void Awake() { I = this; mpb = new MaterialPropertyBlock(); }
        void Tint(Transform t, Color c, float e) { mpb.Clear(); mpb.SetColor("_BaseColor",c); mpb.SetColor("_Emission",c.linear*e); foreach (var r in t.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(mpb); }
        void Start()
        {
            var w = WorldData.I;
            for (int c = 0; c < 5; c++)
            {
                Vector2 a = c == 0 ? new(-20,-52) : WorldGen.BloomXZ((Biome)c)*.24f, b = WorldGen.BloomXZ((Biome)c)*(c == 0 ? .84f : .82f); int n = c == 0 ? 6 : 9; Vector3? prev = null; var pts = new List<Vector3>();
                for (int i = 0; i < n; i++) { float u = i/(n-1f); var p = Vector2.Lerp(a,b,u); var side = new Vector2(-(b-a).y,(b-a).x).normalized; p += side*Mathf.Sin(u*6.283f)*22; float h = 0; for (int k = -2; k <= 2; k++) { var q = p+(b-a).normalized*k*7; h = Mathf.Max(h,w.Floor(q.x,q.y)); } pts.Add(new Vector3(p.x,h+7.5f+Mathf.Sin(u*9)*2.5f,p.y)); }
                for (int i = 0; i < n; i++) { var d = (pts[Mathf.Min(n-1,i+1)]-pts[Mathf.Max(0,i-1)]).normalized; var t = Instantiate(w.Prefab("WindRing"),pts[i],Quaternion.LookRotation(d),transform).transform; Tint(t,Palette.Biome((Biome)c),1.3f); rings.Add(new Ring{t=t,course=c}); prev = pts[i]; }
            }
            foreach (var p in w.nectar) nectar.Add(new Nectar{t=Instantiate(w.Prefab("NectarBlossom"),p,Quaternion.Euler(0,Random.value*360,0),transform).transform});
            foreach (var p in w.thermals) { var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(b.GetComponent<Collider>()); b.name = "Thermal"; b.transform.SetParent(transform,false); b.transform.position = p+Vector3.up*30; b.transform.localScale = new Vector3(11,30,11); var r = b.GetComponent<Renderer>(); r.sharedMaterial = w.beamMat; r.shadowCastingMode = 0; mpb.Clear(); mpb.SetColor("_Tint",Palette.Cream*new Color(1,1,1,.13f)); r.SetPropertyBlock(mpb); }
            ResetAll();
        }
        public void ResetAll() { foreach (var k in wisps.Values) if (k) Destroy(k.gameObject); wisps.Clear(); for (int i = 0; i < WorldData.I.wisps.Count; i++) if (!GameDirector.I.Save.wisps.Contains(i)) { var t = Instantiate(WorldData.I.Prefab("Spark"),WorldData.I.wisps[i],Quaternion.identity,transform).transform; t.localScale = Vector3.one*.62f; Tint(t,Palette.Hex("#C9FFE9"),2.4f); wisps[i] = t; } foreach (var n in nectar) n.store = 60; }
        public void TakeWisp(int i)
        {
            if (!wisps.TryGetValue(i,out var t)) return; var g = GameDirector.I; var at = t.position; int before = g.Save.wisps.Count; Destroy(t.gameObject); wisps.Remove(i); g.Save.wisps.Add(i); AudioSynth.I.Play("wisp",.9f); Fx.I.Burst(at,Palette.Hex("#C9FFE9"),26,6,.3f); g.AddScore(400,at,"+400",Palette.Hex("#C9FFE9")); ButterflyController.I.Refill(15); string m = $"Lost wisp {before+1}/{WispTotal}"; foreach (var th in g.Themes) if (th.wisps > before && th.wisps <= before+1) m = $"New wings unlocked: {th.name}!"; HudController.I.Toast(m,"gold"); g.Store();
        }
        void Update()
        {
            var g = GameDirector.I; var b = ButterflyController.I; float dt = Time.deltaTime, t = Time.time; bool play = g.State == RunState.Playing; chainT -= dt; if (chainT < 0) chain = 0;
            int found = -1; foreach (var k in wisps) { var q = k.Value; float d = (q.position-b.Pos).sqrMagnitude; if (d > 14400) continue; q.position = WorldData.I.wisps[k.Key]+Vector3.up*Mathf.Sin(t*2+k.Key)*.3f; q.Rotate(0,dt*100,0,Space.World); if (play && d < 5) found = k.Key; } if (found >= 0) TakeWisp(found);
            foreach (var r in rings)
            {
                r.cd -= dt; r.t.Rotate(0,0,dt*26,Space.Self); if (!play) continue; var a = r.t.InverseTransformPoint(last); var c = r.t.InverseTransformPoint(b.Pos); if (r.cd > 0 || a.z*c.z > 0 || c.x*c.x+c.y*c.y > 14.5f || Mathf.Abs(c.z) > 3) continue;
                r.cd = 8; chain++; chainT = 6; b.Boost = 1.5f; b.Refill(5); var col = Palette.Biome((Biome)r.course); AudioSynth.I.Play("ring",.7f,.85f+.09f*Mathf.Min(chain,9)); Fx.I.Ring(r.t.position,col,11,.5f); Fx.I.Burst(b.Pos,col,16,8,.3f); g.AddScore(50*chain,r.t.position,$"Wind +{50*chain}",col);
            }
            foreach (var n in nectar) { n.store = Mathf.Min(60,n.store+dt*1.2f); if (!play) continue; var h = n.t.position+Vector3.up*2.2f; float d = Vector3.Distance(h,b.Pos); float s = .55f+.45f*n.store/60; n.t.localScale = Vector3.Lerp(n.t.localScale,Vector3.one*s*1.25f,dt*3); if (d < 2.6f && n.store > 1 && b.Fuel < b.MaxFuel) { float k = Mathf.Min(n.store,24*dt); n.store -= k; b.Refill(k); if (Random.value < dt*18) { Fx.I.Mote(h+Random.insideUnitSphere*.5f,(b.Pos-h)*1.5f,Palette.Gold,.25f,.6f); } if (Random.value < dt*5) AudioSynth.I.Play("click",.25f,1.6f); } }
            if (play) foreach (var p in WorldData.I.thermals) { var d = b.Pos-p; if (new Vector2(d.x,d.z).sqrMagnitude < 32 && d.y < 60) { if (b.Thermal <= 0) AudioSynth.I.Play("ring",.5f,.6f); b.Thermal = .25f; } if (d.sqrMagnitude < 14400 && Random.value < dt*12) { float a = Random.value*6.28f; Fx.I.Mote(p+new Vector3(Mathf.Cos(a)*4.5f,Random.Range(0,20f),Mathf.Sin(a)*4.5f),Vector3.up*12,Palette.Cream*new Color(1,1,1,.6f),.28f,2.4f); } }
            last = b.Pos;
        }
    }
}
