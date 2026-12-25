using UnityEngine;
namespace Wild
{
    /// Flight model and nectar metabolism, tuned from the web original (13.5 m/s cruise, 0.34 s dash, 2 lives).
    [RequireComponent(typeof(CharacterController))]
    public class ButterflyController : MonoBehaviour
    {
        public static ButterflyController I { get; private set; }
        public float cruise = 13.5f, climb = 7.8f, dive = 8.5f; public Transform shieldFx;
        public Vector3 Velocity; public float Heading; public float Fuel = 100, Starve; public int Lives = 2;
        public float Invulnerable, Rush, DashT, DashCd, Boost, Thermal; public bool AuroraReady; float auroraCd;
        public float MaxFuel => 100+(Has(Biome.Meadow) ? 30 : 0); public float Altitude { get; private set; } public Biome Biome { get; private set; }
        public float Magnet => (Rush > 0 ? 6.5f : 3.1f)*(Has(Biome.Marsh) ? 1.8f : 1); public float Stealth => Has(Biome.Marsh) ? .75f : 1; public float AuroraCd => auroraCd;
        public ButterflyVisual Visual { get; private set; } CharacterController cc; float pitch, roll, phase, pop; Renderer[] shield; MaterialPropertyBlock mpb;
        static bool Has(Biome b) => GameDirector.I.HasBloom(b);
        public Vector3 Pos => transform.position;
        void Awake() { I = this; cc = GetComponent<CharacterController>(); Visual = GetComponentInChildren<ButterflyVisual>(); shield = shieldFx.GetComponentsInChildren<Renderer>(); mpb = new MaterialPropertyBlock(); }
        void Start() => InputHub.I.Dash += OnDash;
        void OnDash() { if (GameDirector.I.State == RunState.Playing) TryDash(); }
        public void Respawn(Vector3 p, float heading) { Warp(p); Heading = heading; Velocity = Vector3.zero; Fuel = MaxFuel; Lives = 2; Invulnerable = 2.5f; Rush = DashT = DashCd = Starve = Boost = 0; AuroraReady = Has(Biome.Frost); auroraCd = 0; pitch = roll = 0; }
        public void Warp(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; }
        public bool TryDash()
        {
            if (DashCd > 0 || DashT > 0) return false; float cost = Rush > 0 ? 0 : Has(Biome.Blossom) ? 4.25f : 8.5f; if (Fuel < cost+2) return false;
            Fuel -= cost; DashT = .34f; DashCd = Has(Biome.Blossom) ? .55f : .9f; AudioSynth.I.Play("dash",.7f,Random.Range(.94f,1.08f)); Fx.I.Burst(Pos,Visual.Theme.trail,14,7.5f,.3f); Fx.I.Ring(Pos,Visual.Theme.trail,4,.35f); ChaseCamera.I.Kick(.12f); return true;
        }
        public void Eat(float fuel, bool golden) { Fuel = Mathf.Min(MaxFuel,Fuel+fuel); Starve = 0; pop = 1; if (golden) Rush = 5.5f; }
        public void Refill(float a) { Fuel = Mathf.Min(MaxFuel,Fuel+a); Starve = 0; }
        /// Returns true when a life was lost.
        public bool TakeHit(bool starving = false)
        {
            if (Invulnerable > 0) return false;
            if (!starving && AuroraReady) { AuroraReady = false; auroraCd = 45; Invulnerable = 1.6f; Fx.I.Ring(Pos,Palette.Aqua,9,.7f); Fx.I.Burst(Pos,Palette.Aqua,30,9,.35f); AudioSynth.I.Play("ring",.8f,.7f); HudController.I.Toast("Aurora Veil absorbed the hit!","good"); return false; }
            Lives = Mathf.Max(0,Lives-1); AudioSynth.I.Play("hit",.8f); Fx.I.Burst(Pos,Visual.Theme.trail,34,11,.4f); Fx.I.Burst(Pos,Visual.Theme.trail,14,5,.3f,true);
            if (Lives > 0) { Invulnerable = 3.5f; Fuel = Mathf.Max(Fuel,75); Starve = 0; Velocity = new Vector3(0,9,0); }
            return true;
        }
        void Update()
        {
            var g = GameDirector.I; float dt = Mathf.Min(.05f,Time.deltaTime); if (dt <= 0) return;
            Shader.SetGlobalVector("_WildPlayer",Pos); pop = Mathf.MoveTowards(pop,0,dt*5); Visual.transform.localScale = Vector3.one*(.8f*(1+.25f*Mathf.Sin(pop*Mathf.PI)));
            if (g.State != RunState.Playing) { phase += dt*(g.State == RunState.Title ? 10 : 6); Visual.Flap(phase,.9f); if (g.State == RunState.Title) Visual.transform.localPosition = Vector3.up*Mathf.Sin(Time.time*2.2f)*.3f; ShieldFx(); return; }
            Visual.transform.localPosition = Vector3.zero; Fly(dt);
        }
        void Fly(float dt)
        {
            var inp = InputHub.I; float T(float v) => Mathf.Max(0,v-dt); Invulnerable = T(Invulnerable); Rush = T(Rush); DashT = T(DashT); DashCd = T(DashCd); Boost = T(Boost); Thermal = T(Thermal);
            if (Has(Biome.Frost) && !AuroraReady) { auroraCd -= dt; if (auroraCd <= 0) { AuroraReady = true; Fx.I.Ring(Pos,Palette.Aqua,5,.5f); } }
            Biome = WorldGen.At(Pos.x,Pos.z); float floor = WorldData.I.Floor(Pos.x,Pos.z); Altitude = Pos.y-floor;
            float yaw = ChaseCamera.I.Yaw*Mathf.Deg2Rad; var mv = Vector2.ClampMagnitude(inp.move,1); bool hz = mv.sqrMagnitude > .02f;
            var fwd = new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw)); var right = new Vector3(fwd.z,0,-fwd.x); var want = fwd*mv.y+right*mv.x; bool fuelled = Fuel > .2f;
            float sp = fuelled ? cruise : 5.5f; if (Has(Biome.Ember)) sp *= 1.15f; if (Rush > 0) sp *= 1.32f; if (Boost > 0) sp *= 1.75f; if (DashT > 0) sp *= 2.15f; sp *= 1-.08f*DayNight.I.Wet; float L(float k) => Mathf.Min(1,dt*k);
            if (hz)
            {
                float d = Mathf.DeltaAngle(Heading*Mathf.Rad2Deg,Mathf.Atan2(want.x,want.z)*Mathf.Rad2Deg)*Mathf.Deg2Rad; Heading += d*L(9.5f); roll = Mathf.Lerp(roll,-d*.6f,L(8));
                Velocity.x = Mathf.Lerp(Velocity.x,want.x*sp,L(6.5f)); Velocity.z = Mathf.Lerp(Velocity.z,want.z*sp,L(6.5f));
            }
            else if (DashT > 0) { Velocity.x = Mathf.Sin(Heading)*sp; Velocity.z = Mathf.Cos(Heading)*sp; roll = Mathf.Lerp(roll,0,L(8)); }
            else { Velocity.x = Mathf.Lerp(Velocity.x,0,L(4.5f)); Velocity.z = Mathf.Lerp(Velocity.z,0,L(4.5f)); roll = Mathf.Lerp(roll,0,L(7)); }
            float vy = Mathf.Sin(Time.time*2.8f)*.55f; if (!fuelled) vy = -3.8f; else if (inp.up) vy = climb; else if (inp.down) vy = -dive; if (Thermal > 0 && !inp.down) vy = Mathf.Max(vy,0)+11;
            Velocity.y = Mathf.Lerp(Velocity.y,vy,L(6.5f));
            // steady altitude over rising ground: ease up slopes instead of ploughing into them
            var ahead = Pos+new Vector3(Velocity.x,0,Velocity.z)*.45f; float need = WorldData.I.Floor(ahead.x,ahead.z)+.9f-Pos.y; if (need > 0) Velocity.y = Mathf.Max(Velocity.y,Mathf.Min(need*3.2f,sp));
            cc.Move(Velocity*dt); var p = transform.position; float lo = WorldData.I.Floor(p.x,p.z)+.65f, hi = lo+(Thermal > 0 ? 80 : 52);
            float r = new Vector2(p.x,p.z).magnitude; bool fix = false; if (r > 560) { var o = new Vector3(p.x,0,p.z).normalized; p -= o*(r-560)*Mathf.Min(1,dt*4); Velocity -= o*Mathf.Max(0,Vector3.Dot(Velocity,o)); fix = true; }
            if (p.y < lo) { p.y = lo; Velocity.y = Mathf.Max(0,Velocity.y); fix = true; } else if (p.y > hi) { p.y = Mathf.Lerp(p.y,hi,L(4)); Velocity.y = Mathf.Min(0,Velocity.y); fix = true; } if (fix) Warp(p);
            if (Rush <= 0 && Boost <= 0) { float burn = 2.15f+(hz ? .95f : 0)+(inp.up && Thermal <= 0 ? 1.65f : 0); if (inp.down && !hz) burn *= .6f; Fuel = Mathf.Max(0,Fuel-burn*dt); }
            Starve = Fuel <= .01f ? Starve+dt : Mathf.Max(0,Starve-dt*2);
            float hs = new Vector2(Velocity.x,Velocity.z).magnitude; pitch = Mathf.Lerp(pitch,hs*.021f-Mathf.Clamp(Velocity.y*.04f,-.4f,.4f),L(8));
            float fs = !fuelled ? 5 : DashT > 0 ? 28 : inp.up ? 22 : inp.down && !hz ? 6 : 13.5f; phase += fs*dt; if (Mathf.Sin(phase) > .85f && fuelled) AudioSynth.I.Flap(fs/18);
            Visual.Flap(phase,inp.down && !inp.up ? .55f : 1); Visual.transform.localRotation = Quaternion.Euler(pitch*Mathf.Rad2Deg,Heading*Mathf.Rad2Deg,roll*Mathf.Rad2Deg);
            bool strong = DashT > 0 || Rush > 0 || Boost > 0; Fx.I.Trail(Pos,Rush > 0 ? Palette.Gold : Visual.Theme.trail,strong); AudioSynth.I.speed01 = Mathf.Clamp01(Velocity.magnitude/30); ShieldFx();
        }
        void ShieldFx()
        {
            Color c = GameDirector.I.State == RunState.Title ? Color.clear : Invulnerable > 0 ? Palette.Aqua*new Color(1,1,1,.32f+.14f*Mathf.Sin(Time.time*14)) : Rush > 0 ? Palette.Gold*new Color(1,1,1,.34f+.12f*Mathf.Sin(Time.time*12)) : AuroraReady ? Palette.Aqua*new Color(1,1,1,.12f) : Color.clear;
            shieldFx.gameObject.SetActive(c.a > .01f); if (c.a <= .01f) return; mpb.SetColor("_Tint",c); foreach (var r in shield) r.SetPropertyBlock(mpb); var cam = Camera.main; if (cam) shieldFx.rotation = cam.transform.rotation;
        }
    }
}
