using UnityEngine;
namespace Wild
{
    public enum Biome { Meadow, Blossom, Frost, Ember, Marsh }
    /// Deterministic island shape. The editor builder bakes it into a Terrain; the game reads biome weights from it.
    public static class WorldGen
    {
        public const float Size = 1200f, BaseY = -20f, HeightRange = 190f, Shore = 520f;
        public static string Name(Biome b) => b switch { Biome.Meadow => "Crystal Meadow", Biome.Blossom => "Blossom Vale", Biome.Frost => "Frostpeak", Biome.Ember => "Ember Woods", _ => "Mistmarsh" };
        public static Vector2 Lake => new(88, -62);
        public static Vector2 BloomXZ(Biome b) => b switch { Biome.Meadow => new(-104, 88), Biome.Blossom => new(338, 48), Biome.Frost => new(24, 345), Biome.Ember => new(-345, -14), _ => new(-52, -330) };
        static float N(float x, float z, float f, float s) => Mathf.PerlinNoise((x+4000)*f+s, (z+4000)*f+s*1.7f)*2-1;
        static float Fbm(float x, float z, float f, float s) => N(x,z,f,s)*.57f+N(x,z,f*2.1f,s+9)*.28f+N(x,z,f*4.3f,s+21)*.15f;
        static float Ridge(float x, float z, float f, float s) { float qx = x+Fbm(x,z,.011f,s+60)*46, qz = z+Fbm(x,z,.011f,s+80)*46; x = qx*.83f-qz*.56f; z = qx*.56f+qz*.83f; float a = 1-Mathf.Abs(N(x,z,f,s)), b = 1-Mathf.Abs(N(x,z,f*2.2f,s+5)); return a*a*.7f+b*b*.3f; }
        static float SS(float a, float b, float x) { x = Mathf.Clamp01((x-a)/(b-a)); return x*x*(3-2*x); }
        /// xyzw = Blossom(E), Frost(N), Ember(W), Marsh(S); meadow is the remainder.
        public static Vector4 Outer(float x, float z)
        {
            float wx = x+Fbm(x,z,.006f,3)*70, wz = z+Fbm(x,z,.006f,31)*70, r = Mathf.Sqrt(wx*wx+wz*wz)+.01f; float ux = wx/r, uz = wz/r;
            var e = new Vector4(Mathf.Exp(ux*9), Mathf.Exp(uz*9), Mathf.Exp(-ux*9), Mathf.Exp(-uz*9)); return e/(e.x+e.y+e.z+e.w)*SS(145,215,r);
        }
        public static float Weight(Vector4 o, Biome b) => b switch { Biome.Meadow => Mathf.Clamp01(1-o.x-o.y-o.z-o.w), Biome.Blossom => o.x, Biome.Frost => o.y, Biome.Ember => o.z, _ => o.w };
        public static Biome At(float x, float z) { var o = Outer(x,z); var best = Biome.Meadow; float m = Weight(o,best); for (int i = 1; i < 5; i++) { float w = Weight(o,(Biome)i); if (w > m) { m = w; best = (Biome)i; } } return best; }
        static readonly Vector2[] River = { new(108,205), new(66,120), new(88,-62), new(38,-170), new(8,-262), new(28,-380), new(6,-560) };
        public static float RiverDist(float x, float z)
        {
            var p = new Vector2(x+N(x,z,.012f,77)*14, z+N(x,z,.012f,55)*14); float d = 1e9f;
            for (int i = 0; i < River.Length-1; i++) { var a = River[i]; var ab = River[i+1]-a; float t = Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude); d = Mathf.Min(d,(p-a-ab*t).magnitude); }
            return d;
        }
        static float Raw(float x, float z)
        {
            var o = Outer(x,z); float r = Mathf.Sqrt(x*x+z*z);
            float meadow = 9+Fbm(x,z,.009f,1)*7+N(x,z,.035f,4)*.9f;
            float blossom = 15+Fbm(x,z,.007f,12)*15+N(x,z,.03f,14)*1.6f;
            float peaks = Mathf.Pow(Ridge(x,z,.0052f,40),2.1f); float frost = 20+SS(170,360,r)*22+peaks*74*SS(190,350,r)+Fbm(x,z,.022f,8)*7;
            float ember = 15+Ridge(x,z,.0075f,60)*24+Fbm(x,z,.015f,61)*6;
            float marsh = 1.0f+Fbm(x,z,.021f,71)*4.2f;
            float h = meadow*Weight(o,Biome.Meadow)+blossom*o.x+frost*o.y+ember*o.z+marsh*o.w;
            float ang = Mathf.Atan2(z,x); float shore = Shore+Fbm(Mathf.Cos(ang)*300,Mathf.Sin(ang)*300,.008f,90)*62;
            h = Mathf.Lerp(-15, h, SS(shore, shore-105, r));
            return h;
        }
        static float Flat(float h, float x, float z, Vector2 c, float t, float r0, float r1) { float d = Vector2.Distance(new(x,z),c); return Mathf.Lerp(t,h,SS(r0,r1,d)); }
        public static float Height(float x, float z)
        {
            float h = Raw(x,z);
            float rd = RiverDist(x,z); h = Mathf.Lerp(Mathf.Min(h,-2.1f), h, SS(5,34,rd));
            float ld = Vector2.Distance(new(x,z),Lake)+N(x,z,.03f,88)*9; h = Mathf.Lerp(-4.2f, h, SS(26,74,ld));
            for (int i = 0; i < 5; i++) { var c = BloomXZ((Biome)i); h = Flat(h,x,z,c,Mathf.Clamp(Raw(c.x,c.y),2.2f,48f),i == 2 ? 24 : 13,i == 2 ? 105 : 46); }
            return Flat(h,x,z,Vector2.zero,12.5f,20,62);
        }
    }
}
