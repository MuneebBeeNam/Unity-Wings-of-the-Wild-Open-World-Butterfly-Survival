using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace Wild
{
    /// GPU-instanced meadow that follows the camera; tufts and flowers are deterministic per cell.
    public class GrassField : MonoBehaviour
    {
        public float radius = 78, cell = 9; public int perCell = 62; readonly Dictionary<Vector2Int, List<(int m, Matrix4x4 x)>> cells = new(); readonly List<Matrix4x4>[] lists = new List<Matrix4x4>[16]; Vector2Int at = new(9999,9999); readonly Queue<Vector2Int> todo = new(); readonly HashSet<Vector2Int> queued = new(); bool dirty;
        static readonly int[][] Fl = { new[]{0,3,4}, new[]{1,2,0}, new[]{7,7,4}, new[]{6,3,6}, new[]{5,5,2} };
        void Awake() { for (int i = 0; i < 16; i++) lists[i] = new(); }
        List<(int, Matrix4x4)> Fill(Vector2Int c)
        {
            var l = new List<(int, Matrix4x4)>(); var r = new System.Random(c.x*73856093^c.y*19349663); float F() => (float)r.NextDouble(); var td = WorldData.I.terrain.terrainData; var mid = new Vector2((c.x+.5f)*cell,(c.y+.5f)*cell); float patch = Mathf.PerlinNoise(mid.x*.021f+500,mid.y*.021f+500);
            for (int i = 0; i < perCell; i++)
            {
                float x = (c.x+F())*cell, z = (c.y+F())*cell, k = F(), rot = F()*360, s = .8f+F()*.75f, kind = F(); float h = WorldData.I.Ground(x,z); if (h < .45f || h > 62+k*18) continue; var n = td.GetInterpolatedNormal((x+WorldGen.Size/2)/WorldGen.Size,(z+WorldGen.Size/2)/WorldGen.Size); if (n.y < .80f) continue;
                var b = WorldGen.At(x,z); if (b == Biome.Frost && k > .34f || b == Biome.Ember && k > .72f) continue; int m = (int)b; if (kind < .045f+.22f*Mathf.Clamp01((patch-.52f)*5)) { m = 5+Fl[(int)b][Mathf.Min(2,(int)(Mathf.PerlinNoise(x*.05f+90,z*.05f+90)*3.2f))]; s *= 1.15f; }
                l.Add((m,Matrix4x4.TRS(new Vector3(x,h-.03f,z),Quaternion.FromToRotation(Vector3.up,Vector3.Lerp(Vector3.up,n,.7f))*Quaternion.Euler(0,rot,0),new Vector3(s,s*(.85f+k*.4f),s))));
            }
            return l;
        }
        void Update()
        {
            var cam = Camera.main; if (!cam || !WorldData.I) return; var p = cam.transform.position+cam.transform.forward*22; var c = new Vector2Int(Mathf.FloorToInt(p.x/cell),Mathf.FloorToInt(p.z/cell)); int R = Mathf.CeilToInt(radius/cell);
            if (c != at)
            {
                at = c; dirty = true; var drop = new List<Vector2Int>(); foreach (var k in cells.Keys) if ((k-c).sqrMagnitude > (R+2)*(R+2)) drop.Add(k); foreach (var k in drop) cells.Remove(k); var want = new List<Vector2Int>(); for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) { var q = c+new Vector2Int(x,y); if (x*x+y*y <= R*R && !cells.ContainsKey(q) && queued.Add(q)) want.Add(q); } want.Sort((u,v) => (u-c).sqrMagnitude.CompareTo((v-c).sqrMagnitude)); foreach (var q in want) todo.Enqueue(q);
            }
            int budget = cells.Count < 40 ? 400 : 7; while (budget-- > 0 && todo.Count > 0) { var q = todo.Dequeue(); queued.Remove(q); if ((q-c).sqrMagnitude <= (R+2)*(R+2)) { cells[q] = Fill(q); dirty = true; } }
            if (dirty) { dirty = false; foreach (var l in lists) l.Clear(); foreach (var kv in cells) { float d = (kv.Key-at).magnitude/R; int n = kv.Value.Count; int keep = d < .45f ? n : Mathf.CeilToInt(n*Mathf.Lerp(1,.35f,(d-.45f)/.55f)); for (int i = 0; i < keep; i++) lists[kv.Value[i].m].Add(kv.Value[i].x); } }
            var w = WorldData.I; var rp = new RenderParams(w.grassMat){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,worldBounds=new Bounds(p,Vector3.one*radius*3)};
            for (int i = 0; i < 5+w.flowers.Count; i++) { var mesh = i < 5 ? w.grass[i] : w.flowers[i-5]; var l = lists[i]; for (int s = 0; s < l.Count; s += 1000) for (int sub = 0; sub < mesh.subMeshCount; sub++) Graphics.RenderMeshInstanced(rp,mesh,sub,l,Mathf.Min(1000,l.Count-s),s); }
        }
    }
}
