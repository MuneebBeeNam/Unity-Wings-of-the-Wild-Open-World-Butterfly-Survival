using UnityEngine; using UnityEngine.InputSystem;
namespace Wild
{
    /// Every device goes through actions. Gameplay reads the public values, which checks can also set directly.
    public class InputHub : MonoBehaviour
    {
        public static InputHub I { get; private set; }
        public Vector2 move, look; public float turn, zoom; public bool up, down;
        public event System.Action Dash, Pause, Map;
        InputActionMap m; InputAction mv, lk, stick, tn, zm, u, d;
        void Awake()
        {
            I = this; m = new InputActionMap("Flight");
            mv = m.AddAction("Move", InputActionType.Value); mv.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            mv.AddCompositeBinding("2DVector").With("Up","<Keyboard>/upArrow").With("Down","<Keyboard>/downArrow"); mv.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone");
            lk = m.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta"); stick = m.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", processors: "stickDeadzone");
            tn = m.AddAction("Turn", InputActionType.Value); tn.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/q").With("Positive","<Keyboard>/e"); tn.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/leftArrow").With("Positive","<Keyboard>/rightArrow");
            zm = m.AddAction("Zoom", InputActionType.PassThrough, "<Mouse>/scroll/y");
            u = Btn("Up","<Keyboard>/space","<Gamepad>/rightTrigger"); d = Btn("Down","<Keyboard>/leftShift","<Keyboard>/rightShift","<Keyboard>/c","<Gamepad>/leftTrigger");
            mv.performed += c => move = c.ReadValue<Vector2>(); mv.canceled += _ => move = Vector2.zero; tn.performed += c => turn = c.ReadValue<float>(); tn.canceled += _ => turn = 0;
            u.performed += _ => up = true; u.canceled += _ => up = false; d.performed += _ => down = true; d.canceled += _ => down = false;
            Btn("Dash","<Keyboard>/f","<Mouse>/rightButton","<Gamepad>/buttonWest","<Gamepad>/buttonSouth").performed += _ => Dash?.Invoke();
            Btn("Pause","<Keyboard>/p","<Keyboard>/escape","<Gamepad>/start").performed += _ => Pause?.Invoke(); Btn("Map","<Keyboard>/m","<Keyboard>/tab","<Gamepad>/select").performed += _ => Map?.Invoke();
        }
        InputAction Btn(string n, params string[] b) { var a = m.AddAction(n, InputActionType.Button); foreach (var x in b) a.AddBinding(x); return a; }
        void OnEnable() => m.Enable();
        void OnDisable() { m.Disable(); move = Vector2.zero; up = down = false; turn = 0; }
        void OnDestroy() => m.Dispose();
        void Update() { look = lk.ReadValue<Vector2>()*.12f+stick.ReadValue<Vector2>()*(150*Time.unscaledDeltaTime); zoom = zm.ReadValue<float>(); }
    }
}
