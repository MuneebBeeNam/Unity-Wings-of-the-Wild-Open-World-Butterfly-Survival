using Unity.Cinemachine; using UnityEngine;
namespace Wild
{
    /// Orbit rig on Cinemachine; look input drives the axes so the web game's camera-relative flight carries over.
    public class ChaseCamera : MonoBehaviour
    {
        public static ChaseCamera I { get; private set; }
        public CinemachineCamera cam; public CinemachineOrbitalFollow orbit; public CinemachineImpulseSource impulse; public CinemachineRotationComposer composer; public float Yaw, Pitch = 16, Distance = 8.2f, sensitivity = 1; float titleYaw = 200;
        void Awake() { I = this; if (Shader.GetGlobalVector("_WildWind") == Vector4.zero) Shader.SetGlobalVector("_WildWind",new Vector4(.9f,0,.4f,.5f)); }
        public void Kick(float f) => impulse.GenerateImpulseWithForce(f);
        public void Face(float yawDeg) { Yaw = yawDeg; Pitch = 16; Apply(); cam.PreviousStateIsValid = false; }
        void Update()
        {
            var g = GameDirector.I; var inp = InputHub.I; float dt = Time.unscaledDeltaTime;
            if (g.State == RunState.Title) { titleYaw += dt*5; Yaw = titleYaw; Pitch = 9; Distance = 6.4f; }
            else if (g.State == RunState.Playing)
            {
                if (Distance < 6.5f) Distance = 8.2f; Yaw += inp.look.x*sensitivity+inp.turn*109*dt; Pitch = Mathf.Clamp(Pitch-inp.look.y*sensitivity*.8f,-22,68); if (Mathf.Abs(inp.zoom) > .01f) Distance = Mathf.Clamp(Distance-Mathf.Sign(inp.zoom)*.7f,6.5f,15);
            }
            else if (g.State == RunState.Ended) Yaw += dt*8;
            composer.Composition.ScreenPosition.x = Mathf.Lerp(composer.Composition.ScreenPosition.x,g.State == RunState.Title ? .2f : 0,Mathf.Min(1,dt*4)); Apply(); var b = ButterflyController.I; float fov = 58+(b.DashT > 0 ? 9 : 0)+(b.Boost > 0 ? 12 : 0)+(b.Rush > 0 ? 4 : 0); cam.Lens.FieldOfView = Mathf.Lerp(cam.Lens.FieldOfView,fov,Mathf.Min(1,dt*5));
        }
        void Apply() { orbit.HorizontalAxis.Value = Mathf.Repeat(Yaw+180,360)-180; orbit.VerticalAxis.Value = Pitch; orbit.Radius = Distance; }
    }
}
