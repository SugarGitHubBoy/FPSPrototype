using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace Prototype.FPS
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        public CinemachineCamera eye;
        public float bankStrength=1, fieldStrength=1, impactStrength=1;
        public float Yaw => yaw;
        public bool Low => low;
        public float Speed => planar.magnitude;
        public float sensitivity = .105f;
        [Range(0, 1)] public float inertia = 1;
        public Vector3 Velocity => planar + Vector3.up * vy;
        public bool RunningWall => wallTime > 0;
        public bool Sliding => slide > 0;
        public bool OnGround => body.isGrounded;
        public bool Melee { get; private set; }
        public bool Dodging => dash > 0;
        public bool JustDodged => dodgeWindow > 0;
        float dodgeWindow, exitCarry, jolt, slideBuffer;
        float turnTime, turnSide, steering;
        public bool SmokePress { get; private set; }
        public bool SmokeHeld { get; private set; }
        public bool SmokeRelease { get; private set; }
        public bool DodgePressed { get; private set; }
        public bool GripToggle { get; set; }
        public void ClearToggle() { if (GripToggle) { toggleOn = false; Grip = false; } }
        bool toggleOn;
        float kick, twist, widening, gait, bob;
        public void Kick(float pitchForce,float rollForce,float up,float zoom){
            kick=Mathf.Clamp(kick+pitchForce*impactStrength,-6,6);
            twist=Mathf.Clamp(twist+rollForce*impactStrength,-6,6);
            widening=Mathf.Clamp(widening+zoom*impactStrength,-5,5);
            Impact(up);
        }
        public void Impact(float amount) { jolt = Mathf.Clamp(jolt + amount*impactStrength, -.05f, .05f); }
        // A committed counter crosses the line of the missed swing. The
        // normal acceleration and collision rules take over immediately.
        public void CounterStep(Vector3 origin)
        {
            var back=Vector3.ProjectOnPlane(origin-transform.position,Up);
            if (RunningWall || back.sqrMagnitude < .04f || Vector3.Dot(planar,back) >= 0) return;
            dash=exitCarry=0;
            planar=back.normalized*Mathf.Clamp(back.magnitude/.176f+3.6f,6,13);
        }
        public void DropFromGrip()
        {
            if (!OnGround && !RunningWall) vy = Mathf.Min(vy, -4.25f);
        }
        public void Carry(bool reclaim = false)
        {
            turnTime = 0;
            if (RunningWall) return;
            dash = 0;
            if (planar.magnitude >= 3) {
                if (reclaim && Mathf.Abs(steering) > .25f) {
                    turnTime = .18f;
                    turnSide = Mathf.Sign(steering);
                }
                planar = planar.normalized * Mathf.Max(10.5f,planar.magnitude);
                exitCarry = .19f;
            }
        }
        public bool Paused { get; private set; }
        public bool Fire { get; private set; }
        public bool Touch { get; private set; }
        public bool Finish { get; private set; }
        public bool Grip { get; private set; }
        public bool Snap { get; private set; }
        public bool Retry { get; private set; }
        public Ray Sight => new Ray(eye.transform.position, eye.transform.forward);

        CharacterController body;
        Vector3 planar, tangent, normal, dashDir;
        float vy, yaw, pitch, roll, height, behind, lean, jumpBuffer, grace;
        float slide, dash, cool, wallTime, wallLock;
        bool low, wallSpent, airDash;
        const int World = 1 << 0;
        const QueryTriggerInteraction IgnoreTriggers = QueryTriggerInteraction.Ignore;
        static readonly Vector3 Up = Vector3.up;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            body.radius = .31f;
            body.skinWidth = .028f;
            body.stepOffset = .18f;
            body.minMoveDistance = 0;
            Respawn(transform.position);
            Pause(false);
        }

        public void Respawn(Vector3 point)
        {
            body.enabled = false;
            transform.position = point;
            body.height = 1.82f;
            body.center = Up * .91f;
            body.enabled = true;
            height = 1.61f;
            planar = tangent = normal = dashDir = Vector3.zero;
            vy = yaw = pitch = roll = behind = lean = jumpBuffer = grace = 0;
            slideBuffer = dodgeWindow = exitCarry = jolt = slide = dash = cool = wallTime = wallLock = 0;
            low = airDash = wallSpent = toggleOn = false;
            steering = turnTime = turnSide = kick = twist = widening = gait = bob = 0;
            eye.transform.SetPositionAndRotation(point + Up * height, Quaternion.identity);
        }

        public void Pause(bool pause)
        {
            Paused = pause;
            Cursor.lockState = pause ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = pause;
        }
        void OnApplicationFocus(bool focused) { if (!focused) Pause(true); }
        void OnDisable() { Pause(true); }

        void Posture(bool crouch)
        {
            if (low == crouch) return;
            Vector3 p = transform.position;
            if (!crouch && Physics.CheckCapsule(p + Up * .39f, p + Up * 1.51f,
                .30f, World, IgnoreTriggers)) return;
            low = crouch;
            body.height = low ? .90f : 1.82f;
            body.center = Up * (body.height * .5f);
        }

        bool Side(Vector3 dir, out RaycastHit hit)
        {
            return Physics.Raycast(transform.position + Up * .72f, dir, out hit, .91f,
                World, IgnoreTriggers) && Mathf.Abs(hit.normal.y) < .15f;
        }

        void TryWall()
        {
            if (wallSpent || wallLock > 0 || low || planar.magnitude < 5.5f || vy < -7) return;
            Vector3 side = Vector3.Cross(Up, planar.normalized);
            if (!Side(side, out var h) && !Side(-side, out h)) return;
            Vector3 along = Vector3.ProjectOnPlane(planar, h.normal);
            along.y = 0;
            if (along.magnitude < 4.5f) return;
            normal = new Vector3(h.normal.x, 0, h.normal.z).normalized;
            tangent = along.normalized;
            wallTime = 1.55f;
            turnTime = 0;
            wallSpent = true;
            vy = Mathf.Clamp(vy, .65f, 3f);
            grace = 0;
        }

        void Step(float dt, Vector2 axes, bool sprint, bool crouch, bool startSlide, bool dodge)
        {
            bool ground = body.isGrounded && vy <= 0;
            if (ground)
            {
                wallTime = 0;
                wallSpent = airDash = false;
                grace = .105f;
                vy = -2f;
            }
            else grace -= dt;
            jumpBuffer -= dt;
            cool -= dt;
            wallLock -= dt;
            slide -= dt;
            dash -= dt;
            exitCarry -= dt;
            dodgeWindow -= dt;
            Vector3 wish = Quaternion.Euler(0, yaw, 0) * new Vector3(axes.x, 0, axes.y);
            slideBuffer = startSlide ? .15f : slideBuffer - dt;
            if (slideBuffer > 0 && ground && planar.magnitude >= 5 && dash <= 0 && slide <= 0)
            {
                slideBuffer = 0;
                slide = .72f;
                planar = planar.normalized * Mathf.Max(11, planar.magnitude);
            }
            if (dodge && cool <= 0 && (ground || !airDash))
            {
                DodgePressed=true;
                dashDir = wish.sqrMagnitude > .01f ? wish.normalized :
                    (planar.sqrMagnitude > 1 ? planar.normalized : Quaternion.Euler(0, yaw, 0) * Vector3.back);
                if (!ground) airDash = true;
                turnTime = exitCarry = slide = wallTime = 0;
                wallLock = .22f;
                dash = .155f;
                cool = .52f;
                dodgeWindow = .38f;
            }
            if (jumpBuffer > 0 && slide > 0 && !crouch) { slide = 0; exitCarry = .12f; }
            Posture(crouch || slide > 0);
            if (!ground && wallTime <= 0 && dash <= 0 && axes.y > .1f) TryWall();
            bool attached = RunningWall;
            if (wallTime > 0 && (!Side(-normal, out var h) || Vector3.Dot(h.normal, normal) < .86f))
                wallTime = 0;

            if (attached && !RunningWall) exitCarry = .12f;
            if (jumpBuffer > 0 && !low && (wallTime > 0 || grace > 0))
            {
                if (wallTime > 0) planar = tangent * 9.5f + normal * 5.8f;
                turnTime = wallTime = grace = jumpBuffer = dash = 0;
                wallLock = .12f;
                vy = 7.65f;
                ground = false;
            }
            if (dash > 0) planar = dashDir * 15f;
            else if (wallTime > 0)
            {
                // Camera yaw never participates in travel once attached.
                planar = tangent * 10.4f - normal * 1.15f;
                vy -= 3.2f * dt;
                wallTime -= dt;
                if (wallTime <= 0) exitCarry = .12f;
            }
            else if (slide > 0)
            {
                if (exitCarry <= 0) planar = Vector3.MoveTowards(planar, Vector3.zero, 5f * dt);
            }
            else
            {
                float speed = low ? 3f : sprint ? 9f : 5.7f;
                if (exitCarry <= 0 && (ground || axes.sqrMagnitude > .01f))
                    planar = Vector3.MoveTowards(planar, wish * speed, (ground ? 48 : 9) * dt);
            }
            if (wallTime <= 0 && !ground) vy = Mathf.Max(-32, vy - 23f * dt);
            // The arc changes the outgoing velocity. The camera stays under direct control.
            if (turnTime > 0)
            {
                float t = Mathf.Min(dt, turnTime);
                planar = Quaternion.AngleAxis(turnSide * 55 * t / .18f, Up) * planar;
                turnTime -= t;
            }
            CollisionFlags flags = body.Move(Velocity * dt);
            if ((flags & CollisionFlags.Sides) != 0) turnTime = 0;
            if (turnTime>0 && (axes.y<-.3f || axes.x*turnSide<-.25f)) turnTime=exitCarry=0;
            if ((flags & CollisionFlags.Above) != 0 && vy > 0) vy = 0;
        }

        // Called once by the room so interactions see the pose of this frame.
        public void Tick(float dt, bool allowTravel = true)
        {
            Grip = Snap = Fire = Melee = Touch = Finish = Retry = false;
            SmokePress = SmokeHeld = SmokeRelease = DodgePressed = false;
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || m == null) return;
            if (k.escapeKey.wasPressedThisFrame) { Pause(!Paused); return; }
            if (Paused) { if (m.leftButton.wasPressedThisFrame) Pause(false); return; }
            var axes = Vector2.ClampMagnitude(new Vector2(
                (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)), 1);
            Drive(dt,axes,m.delta.ReadValue()*sensitivity,k.qKey.isPressed,k.leftShiftKey.isPressed,
                k.leftCtrlKey.isPressed,k.leftCtrlKey.wasPressedThisFrame,k.spaceKey.wasPressedThisFrame,
                k.leftAltKey.wasPressedThisFrame,allowTravel);
            Fire = m.leftButton.wasPressedThisFrame;
            Melee = m.rightButton.wasPressedThisFrame;
            Touch = k.eKey.wasPressedThisFrame;
            Finish = k.fKey.wasPressedThisFrame;
            if (k.tKey.wasPressedThisFrame) { GripToggle = !GripToggle; toggleOn = false; }
            if (GripToggle && (k.gKey.wasPressedThisFrame || m.backButton.wasPressedThisFrame))
                toggleOn = !toggleOn;
            Grip = GripToggle ? toggleOn : (k.gKey.isPressed || m.backButton.isPressed);
            SmokePress = k.xKey.wasPressedThisFrame;
            SmokeHeld = k.xKey.isPressed;
            SmokeRelease = k.xKey.wasReleasedThisFrame;
            Snap = k.rKey.wasPressedThisFrame || m.forwardButton.wasPressedThisFrame;
            Retry = k.f5Key.wasPressedThisFrame;
        }
        public void Drive(float dt,Vector2 axes,Vector2 delta,bool lookBack,bool sprint,bool crouch,
            bool startSlide,bool jump,bool dodge,bool allowTravel=true)
        {
            DodgePressed=false;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
            behind = Mathf.MoveTowards(behind, lookBack ? 180 : 0, dt * 1125);
            steering = axes.x;

            if (allowTravel && jump) jumpBuffer = .135f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 100));
            for (int i = 0; allowTravel && i < steps; i++)
                Step(dt / steps, axes, sprint, crouch,
                    i == 0 && startSlide,
                    i == 0 && dodge);
            float blend = 1 - Mathf.Exp(-dt * 16);
            float bank = RunningWall ? Vector3.Dot(normal, Vector3.Cross(Up, tangent)) * 7 : -axes.x * 2;
            roll = Mathf.Lerp(roll, bank * bankStrength, blend);
            lean = Mathf.Lerp(lean, Mathf.Clamp(-vy * .005f, -.035f, .05f) * inertia, blend);
            height = Mathf.Lerp(height, low ? .68f : 1.61f, blend);
            jolt *= Mathf.Exp(-dt * 16);
            kick*=Mathf.Exp(-dt*15);
            twist*=Mathf.Exp(-dt*12);
            widening*=Mathf.Exp(-dt*13);
            gait+=dt*planar.magnitude*1.72f;
            bob=Mathf.Lerp(bob,OnGround&&!Sliding?Mathf.Clamp01(Speed/8):0,blend);
            float step=Mathf.Sin(gait*2)*bob*.021f*inertia;
            if (low) height = Mathf.Min(height, .83f);
            eye.transform.SetPositionAndRotation(transform.position + Up * (height + lean + step + jolt * inertia),
                Quaternion.Euler(pitch+kick*inertia, yaw + behind, roll+(twist+.39f*bob*Mathf.Sin(gait))*bankStrength));
            var lens = eye.Lens;
            lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, 75 + fieldStrength *
                (Mathf.Clamp((planar.magnitude - 6) * .85f, 0, 5)+widening+(Dodging?4:Sliding?2:0)), blend);
            eye.Lens = lens;
        }
    }
}
