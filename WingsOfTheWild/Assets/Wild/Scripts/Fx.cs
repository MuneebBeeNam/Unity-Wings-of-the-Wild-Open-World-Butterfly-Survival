using UnityEngine;
namespace Wild
{
    /// One pooled system per look; events call Emit, nothing is instantiated.
    public class Fx : MonoBehaviour
    {
        public static Fx I { get; private set; }
        ParticleSystem dots, petals, rings, ambientDots, ambientPetals, rainFx; float ambT;
        void Awake() => I = this;
        void Start()
        {
            var w = WorldData.I; dots = Make("Dots",w.dotAdd,1500,.5f); petals = Make("Petals",w.petalMat,900,.35f); rings = Make("Rings",w.ringMat,24,0,true);
            ambientDots = Make("AmbientDots",w.dotAdd,700,0); ambientPetals = Make("AmbientPetals",w.petalMat,900,.04f); rainFx = Make("Rain",w.streakMat,2200,0);
            var r = rainFx.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1;
            foreach (var p in new[]{ambientDots,ambientPetals}) { var n = p.noise; n.enabled = true; n.strength = .7f; n.frequency = .25f; n.scrollSpeed = .2f; }
        }
        ParticleSystem Make(string n, Material m, int max, float grav, bool grow = false)
        {
            var g = new GameObject(n); g.transform.SetParent(transform,false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var a = p.main; a.simulationSpace = ParticleSystemSimulationSpace.World; a.maxParticles = max; a.gravityModifier = grav; a.playOnAwake = false; a.startSpeed = 0; a.loop = true; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1,grow ? AnimationCurve.EaseInOut(0,.1f,1,1) : new AnimationCurve(new Keyframe(0,.3f),new Keyframe(.15f,1),new Keyframe(.65f,.9f),new Keyframe(1,0)));
            var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[]{new GradientColorKey(Color.white,0)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.8f,.6f),new GradientAlphaKey(0,1)}); c.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 3; p.Play(); return p;
        }
        static void E(ParticleSystem p, Vector3 at, Vector3 v, Color c, float size, float life, float rot = 0) => p.Emit(new ParticleSystem.EmitParams{position=at,velocity=v,startColor=c,startSize=size,startLifetime=life,rotation=rot,angularVelocity=rot == 0 ? 0 : rot*.8f},1);
        public void Burst(Vector3 at, Color c, int n = 16, float speed = 6, float size = .32f, bool asPetals = false) { for (int i = 0; i < n; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); E(asPetals ? petals : dots,at,d*speed*Random.Range(.35f,1.1f)+Vector3.up,c,size*Random.Range(.6f,1.5f),Random.Range(.5f,1f)*(asPetals ? 1.8f : 1),asPetals ? Random.Range(-180f,180f) : 0); } }
        public void Trail(Vector3 at, Color c, bool strong) { if (!strong && Random.value > Time.deltaTime*26) return; E(dots,at+Random.insideUnitSphere*.55f,Random.insideUnitSphere*.5f+Vector3.down*.4f,c,strong ? .34f : .2f,strong ? .8f : .6f); }
        public void Ring(Vector3 at, Color c, float size = 5, float life = .6f) => E(rings,at,Vector3.zero,c,size,life);
        public void Mote(Vector3 at, Vector3 v, Color c, float size, float life) => E(dots,at,v,c,size,life);
        void Update()
        {
            var cam = Camera.main; if (!cam || !DayNight.I) return; ambT += Time.deltaTime; var dn = DayNight.I; float night = dn.Night, wet = dn.Wet; var c = cam.transform.position+cam.transform.forward*14; var b = WorldGen.At(c.x,c.z); int k = 0;
            while (ambT > .02f && k++ < 6)
            {
                ambT -= .02f; var at = c+new Vector3(Random.Range(-26f,26f),Random.Range(-6f,14f),Random.Range(-26f,26f)); float g = WorldData.I.Floor(at.x,at.z); if (at.y < g) at.y = g+Random.Range(.3f,4f); float r = Random.Range(-180f,180f);
                if (b == Biome.Frost) E(ambientPetals,at+Vector3.up*6,new Vector3(1.2f,-1.6f-wet*2,.5f),Palette.Hex("#F4FBFF"),Random.Range(.05f,.14f),6,r);
                else if (b == Biome.Blossom && Random.value < .55f) E(ambientPetals,at+Vector3.up*4,new Vector3(1.6f,-.7f,.4f),Color.Lerp(Palette.Hex("#FFB7DA"),Palette.Hex("#FFE6F2"),Random.value),Random.Range(.12f,.24f),7,r);
                else if (b == Biome.Ember && Random.value < .5f) E(ambientPetals,at+Vector3.up*4,new Vector3(1.1f,-1f,.5f),Color.Lerp(Palette.Hex("#E2541B"),Palette.Hex("#FFC04A"),Random.value),Random.Range(.16f,.3f),7,r);
                float dread = BossSystem.I ? BossSystem.I.Dread : 0; if (dread > .1f) { if (Random.value < dread*1.3f) E(ambientPetals,at+Vector3.up*5,new Vector3(1.4f,-1.1f,.6f),Color.Lerp(Palette.Hex("#22262A"),Palette.Hex("#7C8582"),Random.value),Random.Range(.09f,.24f),6,r); if (Random.value < dread*.35f) E(ambientDots,at,new Vector3(.8f,.9f,.3f),Palette.Hex("#35F7D2"),Random.Range(.1f,.22f),3.5f); }
                if (night > .35f && b != Biome.Frost && Random.value < .5f) E(ambientDots,new Vector3(at.x,g+Random.Range(.5f,4f),at.z),Random.insideUnitSphere*.5f,b == Biome.Marsh ? Palette.Hex("#8DFFE0") : Palette.Hex("#E9FF8A"),Random.Range(.16f,.34f),4.5f);
                else if (night < .5f && wet < .4f && Random.value < .3f) E(ambientDots,at,Vector3.up*.15f,Palette.Hex("#FFF1B0")*new Color(1,1,1,.5f),Random.Range(.06f,.13f),5);
                if (wet > .25f && b != Biome.Frost) for (int i = 0; i < (int)(wet*9); i++) E(rainFx,c+new Vector3(Random.Range(-22f,22f),16,Random.Range(-22f,22f)),new Vector3(3,-30,1),Palette.Hex("#BCDDF0")*new Color(1,1,1,.38f),.045f,.95f);
            }
        }
    }
}
