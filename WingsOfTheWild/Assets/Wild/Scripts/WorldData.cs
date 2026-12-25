using System; using System.Collections.Generic; using UnityEngine;
namespace Wild
{
    [Serializable] public struct FruitSpot { public Vector3 pos; public Biome biome; public int zone; } // zone 0 bush, 1 canopy, 2 rock, 3 water
    /// Baked by the editor builder: every place the runtime systems need to know about, plus asset references.
    public class WorldData : MonoBehaviour
    {
        public static WorldData I { get; private set; }
        public Terrain terrain; public Texture2D map; public Material vertexMat, foliageMat, glowMat, wingMat, dotAdd, petalMat, streakMat, beamMat, ringMat;
        public List<GameObject> prefabs = new(); public List<Texture2D> wings = new();
        public List<Mesh> grass = new(); public List<Mesh> flowers = new(); public Material grassMat;
        public List<FruitSpot> fruit = new(); public List<Vector3> pads = new(), wisps = new(), thermals = new(), nectar = new();
        public LayerMask obstacles;
        readonly Dictionary<string, GameObject> map_ = new();
        void Awake() { I = this; foreach (var p in prefabs) if (p) map_[p.name] = p; }
        public GameObject Prefab(string n) => map_.TryGetValue(n, out var p) ? p : throw new KeyNotFoundException("Prefab " + n);
        public float Ground(float x, float z) => terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
        public float Floor(float x, float z) => Mathf.Max(0f, Ground(x,z)); // ground or water surface
    }
}
