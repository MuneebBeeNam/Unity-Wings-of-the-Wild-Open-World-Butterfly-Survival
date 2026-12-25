using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    /// Streams fruit onto bushes, branches, rocks and lily pads around the player.
    public class FruitSystem : MonoBehaviour
    {
        public static FruitSystem I { get; private set; } public const float Near = 115; const int Max = 30;
        public class Fruit { public string kind, name; public float fuel, phase; public int score, spot; public bool golden; public Transform t; public Vector3 home; public Color color; }
        public readonly List<Fruit> live = new(); readonly HashSet<int> used = new(); readonly Dictionary<int, float> eaten = new(); readonly Dictionary<string, Stack<Transform>> pool = new(); float timer; readonly List<int> cand = new();
        void Awake() => I = this;
        public void ResetAll() { foreach (var f in live) Free(f); live.Clear(); used.Clear(); eaten.Clear(); for (int i = 0; i < Max; i++) Spawn(); }
        void Free(Fruit f) { f.t.gameObject.SetActive(false); if (!pool.TryGetValue(f.kind,out var s)) pool[f.kind] = s = new(); s.Push(f.t); }
        void Spawn()
        {
            var spots = WorldData.I.fruit; var p = ButterflyController.I.Pos; cand.Clear();
            for (int i = 0; i < spots.Count; i++) if (!used.Contains(i) && (spots[i].pos-p).sqrMagnitude < Near*Near && !(eaten.TryGetValue(i,out var t) && Time.time < t)) cand.Add(i); if (cand.Count == 0) return;
            int k = cand[Random.Range(0,cand.Count)]; var sp = spots[k]; float r = Random.value; bool night = DayNight.I.Night > .5f; string kind = r < .11f ? "SunBerry" : night && r < .4f ? "MoonBerry" : r < .48f || sp.zone == 3 ? "Dewberry" : "WildBerry";
            var f = new Fruit{kind=kind,spot=k,home=sp.pos,phase=Random.value*6.28f}; (f.name,f.fuel,f.score,f.golden,f.color) = kind switch { "SunBerry" => ("Golden Sun-Berry",55f,300,true,Palette.Gold), "MoonBerry" => ("Moonberry",45f,220,false,Palette.Aqua), "Dewberry" => ("Dewberry",32f,150,false,Palette.Hex("#7FA8FF")), _ => ("Wild Berry",25f,100,false,Palette.Hex("#FF4D6D")) };
            if (pool.TryGetValue(kind,out var st) && st.Count > 0) { f.t = st.Pop(); f.t.gameObject.SetActive(true); } else { f.t = Instantiate(WorldData.I.Prefab(kind),transform).transform; var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(b.GetComponent<Collider>()); b.name = "Beam"; b.transform.SetParent(f.t,false); b.transform.localScale = new Vector3(.32f,1.9f,.32f); b.transform.localPosition = Vector3.up*2.1f; var br = b.GetComponent<Renderer>(); br.sharedMaterial = WorldData.I.beamMat; br.shadowCastingMode = 0; var m = new MaterialPropertyBlock(); m.SetColor("_Tint",f.color*new Color(1,1,1,f.golden ? .55f : .3f)); br.SetPropertyBlock(m); }
            f.t.position = f.home; f.t.localScale = Vector3.one*.95f; used.Add(k); live.Add(f);
        }
        void Update()
        {
            var g = GameDirector.I; float dt = Time.deltaTime; var b = ButterflyController.I; timer += dt; if (timer > .35f && live.Count < Max) { timer = 0; Spawn(); }
            for (int i = live.Count-1; i >= 0; i--)
            {
                var f = live[i]; f.t.Rotate(0,dt*(f.golden ? 150 : 86),0,Space.World); float d = Vector3.Distance(f.t.position,b.Pos);
                if (g.State == RunState.Playing && d < b.Magnet) f.t.position = Vector3.Lerp(f.t.position,b.Pos,Mathf.Min(1,(1-d/b.Magnet)*14*dt+dt)); else f.t.position = Vector3.Lerp(f.t.position,f.home+Vector3.up*Mathf.Sin(Time.time*3+f.phase)*.22f,Mathf.Min(1,dt*4));
                if (g.State == RunState.Playing && d < 1.55f) { b.Eat(f.fuel,f.golden); Fx.I.Burst(f.t.position,f.color,f.golden ? 28 : 14,6,.3f); Fx.I.Ring(f.t.position,f.color,f.golden ? 6 : 3,.4f); g.Ate(f.name,f.fuel,f.score,f.golden,f.t.position); eaten[f.spot] = Time.time+45; used.Remove(f.spot); Free(f); live.RemoveAt(i); }
                else if (d > Near*1.35f) { used.Remove(f.spot); Free(f); live.RemoveAt(i); }
            }
        }
    }
}
