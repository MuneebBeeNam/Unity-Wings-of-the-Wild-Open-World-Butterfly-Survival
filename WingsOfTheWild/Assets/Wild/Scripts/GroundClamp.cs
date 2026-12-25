using Unity.Cinemachine; using UnityEngine;
namespace Wild
{
    /// Keeps the lens above terrain and water.
    public class GroundClamp : CinemachineExtension
    {
        public float clearance = .9f;
        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase v, CinemachineCore.Stage stage, ref CameraState s, float dt)
        {
            if (stage != CinemachineCore.Stage.Body || !WorldData.I) return; var p = s.GetCorrectedPosition(); float f = WorldData.I.Floor(p.x,p.z)+clearance; if (p.y < f) s.PositionCorrection += Vector3.up*(f-p.y);
        }
    }
}
