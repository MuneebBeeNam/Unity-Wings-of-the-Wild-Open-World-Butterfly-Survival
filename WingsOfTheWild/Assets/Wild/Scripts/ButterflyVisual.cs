using UnityEngine;
namespace Wild
{
    /// Flaps the Blender butterfly: fore wings lead, hind wings follow a beat later.
    public class ButterflyVisual : MonoBehaviour
    {
        Transform fl, fr, hl, hr, tl, tr, body; MaterialPropertyBlock mpb; public WingTheme Theme { get; private set; }
        void Bind() { if (fl) return; Transform F(string n) => transform.Find(n); fl = F("ForeL"); fr = F("ForeR"); hl = F("HindL"); hr = F("HindR"); tl = F("TailL"); tr = F("TailR"); body = F("Body"); }
        public void SetTheme(WingTheme t)
        {
            Bind(); Theme = t; mpb ??= new MaterialPropertyBlock(); var tex = WorldData.I.wings.Find(x => x && x.name == "Wing_"+t.id); mpb.SetTexture("_BaseMap",tex);
            foreach (var w in new[]{fl,fr,hl,hr,tl,tr}) w.GetComponent<Renderer>().SetPropertyBlock(mpb);
            hl.gameObject.SetActive(!t.tails); hr.gameObject.SetActive(!t.tails); tl.gameObject.SetActive(t.tails); tr.gameObject.SetActive(t.tails);
        }
        public void Flap(float phase, float amp = 1)
        {
            Bind(); float a = (Mathf.Sin(phase)*52+12)*amp, b = (Mathf.Sin(phase-.55f)*44+8)*amp, sweep = Mathf.Cos(phase)*7*amp;
            fl.localRotation = Quaternion.Euler(0,sweep,-a); fr.localRotation = Quaternion.Euler(0,-sweep,a); hl.localRotation = tl.localRotation = Quaternion.Euler(0,0,-b); hr.localRotation = tr.localRotation = Quaternion.Euler(0,0,b);
            body.localPosition = new Vector3(0,-Mathf.Sin(phase)*.07f*amp,0);
        }
    }
}
