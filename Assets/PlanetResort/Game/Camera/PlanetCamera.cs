using System;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Orbit camera for a small planet. Swipe to spin the world (the point under your finger stays under
    /// your finger), pinch to zoom, twist to turn. Zooming in tilts toward the horizon for a diorama view;
    /// zooming out pulls back to the whole globe. Also provides fly-to, follow and cinematic showcase modes.
    /// Runs before every other LateUpdate so the planet view, vegetation and living world all read this frame's pose.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlanetCamera : GestureHandler
    {
        public const float MinAltitude = 4.5f;
        public const float FieldOfView = 36f;

        public Camera Cam { get; private set; }
        public PlanetView Planet { get; private set; }
        /// <summary>Unit direction of the surface point the camera looks at.</summary>
        public Vector3 Focus { get; private set; } = Vector3.up;
        public float Altitude { get; private set; } = 60f;
        public float MaxAltitude { get; private set; } = 190f;
        /// <summary>0 = right down among the buildings, 1 = whole planet in view.</summary>
        public float Zoom01 => Mathf.InverseLerp(Mathf.Log(MinAltitude), Mathf.Log(MaxAltitude), Mathf.Log(Altitude));
        public bool Following => followTarget != null;
        public bool Showcase { get; private set; }
        public bool InputEnabled = true;
        /// <summary>Scales tilt, for accessibility (reduce motion) or player preference.</summary>
        public float TiltScale = 1f;

        public event Action UserMoved;
        public event Action FollowEnded;
        public event Action ShowcaseEnded;

        Vector3 heading = Vector3.forward;      // tangent at Focus that maps to "up the screen"
        float targetAltitude = 60f;
        Vector3 grabDir; bool grabbed;
        Vector3 spinAxis; float spinSpeed;      // inertia, radians/second
        bool dragging; float lastMoveTime;      // a fling only counts if the finger was still moving when it lifted
        Vector3 lastFocus;

        // Fly-to
        bool flying; Vector3 flyFrom, flyTo; float flyAltFrom, flyAltTo, flyT, flyDuration;
        // Follow
        Func<Vector3> followTarget; Func<bool> followAlive;
        // Showcase
        bool showcaseMenu; float showcaseTimer; Vector3 showcaseAxis = Vector3.up; float showcasePhase;
        Func<Vector3?> showcasePoi;

        public override int Priority => 0;

        public void Init(Camera cam, PlanetView planet)
        {
            Cam = cam; Planet = planet;
            cam.fieldOfView = FieldOfView;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 1500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowHDR = false;
            RecomputeLimits();
            Apply();
        }

        public void RecomputeLimits()
        {
            if (Cam == null || Planet == null) return;
            float vHalf = Cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float hHalf = Mathf.Atan(Mathf.Tan(vHalf) * Cam.aspect);
            float half = Mathf.Min(vHalf, hHalf);
            float dist = Planet.Radius * 1.16f / Mathf.Sin(half);
            MaxAltitude = Mathf.Max(60f, dist - Planet.Radius);
            targetAltitude = Mathf.Min(targetAltitude, MaxAltitude);
        }

        public void SetView(Vector3 focus, float altitude, bool instant = true)
        {
            Focus = focus.normalized;
            heading = SphereMath.Forward(Focus, 0f);
            targetAltitude = Mathf.Clamp(altitude, MinAltitude, MaxAltitude);
            if (instant) Altitude = targetAltitude;
            flying = false; spinSpeed = 0f;
            Apply();
        }

        public void FlyTo(Vector3 dir, float altitude = -1f, float duration = 0.9f)
        {
            flying = true; flyT = 0f; flyDuration = Mathf.Max(0.05f, duration);
            flyFrom = Focus; flyTo = dir.normalized;
            flyAltFrom = Altitude; flyAltTo = altitude > 0f ? Mathf.Clamp(altitude, MinAltitude, MaxAltitude) : targetAltitude;
            spinSpeed = 0f;
        }

        public void ZoomBy(float factor) { targetAltitude = Mathf.Clamp(targetAltitude * factor, MinAltitude, MaxAltitude); }

        /// <summary>Glides out until the whole planet fits on screen: the one-tap way back from a close look.</summary>
        public void ShowWholePlanet()
        {
            Interrupt();
            StopFollow();
            FlyTo(Focus, MaxAltitude, 0.8f);
        }

        public void Follow(Func<Vector3> target, Func<bool> alive, float altitude = 9f)
        {
            followTarget = target; followAlive = alive;
            targetAltitude = Mathf.Clamp(altitude, MinAltitude, MaxAltitude);
            flying = false; spinSpeed = 0f;
            Showcase = false;
        }

        public void StopFollow()
        {
            if (followTarget == null) return;
            followTarget = null; followAlive = null;
            FollowEnded?.Invoke();
        }

        /// <summary>
        /// Cinematic auto-camera. In menu mode it simply drifts around the globe; in showcase mode it
        /// also swoops between points of interest supplied by the caller.
        /// </summary>
        public void SetShowcase(bool on, bool menu = false, Func<Vector3?> pointOfInterest = null)
        {
            bool was = Showcase;
            Showcase = on; showcaseMenu = menu; showcasePoi = pointOfInterest;
            showcaseTimer = 0f;
            if (on)
            {
                StopFollow();
                showcaseAxis = (Vector3.up + Focus * 0.3f).normalized;
                if (menu) targetAltitude = Mathf.Min(MaxAltitude, Planet.Radius * 2.6f);
            }
            else if (was) ShowcaseEnded?.Invoke();
        }

        // ------------------------------------------------------------------ gestures

        bool Accepting => InputEnabled && !(Showcase && showcaseMenu);

        void Interrupt()
        {
            flying = false;
            if (Showcase && !showcaseMenu) SetShowcase(false);
            UserMoved?.Invoke();
        }

        public override bool OnDragBegin(Vector2 startPos)
        {
            if (!Accepting) return false;
            Interrupt();
            if (Following) StopFollow();
            grabbed = Planet.ScreenToSurface(startPos, out grabDir);
            spinSpeed = 0f;
            dragging = true;
            lastMoveTime = Time.unscaledTime;
            return true;
        }

        public override void OnDrag(Vector2 pos, Vector2 delta)
        {
            Vector3 before = Focus;
            if (grabbed && Planet.ScreenToSurface(pos, out Vector3 cur))
            {
                // Rotate the view so the grabbed point returns under the finger.
                RotateView(cur, grabDir);
            }
            else
            {
                // Finger is off the planet: fall back to a screen-space spin.
                float perPixel = 2f * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Altitude / Screen.height;
                float ang = perPixel / Planet.Radius;
                Vector3 right = Cam.transform.right, up = Cam.transform.up;
                Quaternion q = Quaternion.AngleAxis(-delta.x * ang * Mathf.Rad2Deg, up) * Quaternion.AngleAxis(delta.y * ang * Mathf.Rad2Deg, right);
                ApplyRotation(Quaternion.Inverse(q));
                grabbed = false;
            }
            // Track velocity for inertia.
            lastMoveTime = Time.unscaledTime;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-3f);
            Vector3 axis = Vector3.Cross(before, Focus);
            float m = axis.magnitude;
            if (m > 1e-7f)
            {
                float speed = Mathf.Asin(Mathf.Clamp01(m)) / dt;
                spinAxis = Vector3.Lerp(spinAxis, axis / m, 0.5f).normalized;
                spinSpeed = Mathf.Lerp(spinSpeed, speed, 0.5f);
            }
            else spinSpeed *= 0.6f;
            Apply();
        }

        public override void OnDragEnd(Vector2 pos, bool cancelled)
        {
            grabbed = false;
            dragging = false;
            // Drag, stop, then lift: the globe should stay put, not fling off with the speed from before the pause.
            if (cancelled || Time.unscaledTime - lastMoveTime > 0.08f) spinSpeed = 0f;
            spinSpeed = Mathf.Min(spinSpeed, 2.5f);
        }

        /// <summary>Slides the view by a screen-space amount in pixels (used for edge auto-scroll while dragging things).</summary>
        public void Pan(Vector2 pixels)
        {
            float perPixel = 2f * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Altitude / Screen.height;
            float ang = perPixel / Planet.Radius * Mathf.Rad2Deg;
            ApplyRotation(Quaternion.AngleAxis(-pixels.y * ang, Cam.transform.right) * Quaternion.AngleAxis(pixels.x * ang, Cam.transform.up));
            Apply();
        }

        void RotateView(Vector3 from, Vector3 to)
        {
            Vector3 axis = Vector3.Cross(from, to);
            float m = axis.magnitude;
            if (m < 1e-7f) return;
            float ang = Mathf.Atan2(m, Vector3.Dot(from, to));
            // Rotating the camera frame by Q puts Q*from under the finger, so Q must carry 'from' onto 'to'.
            ApplyRotation(Quaternion.AngleAxis(ang * Mathf.Rad2Deg, axis / m));
        }

        void ApplyRotation(Quaternion q)
        {
            Focus = (q * Focus).normalized;
            heading = q * heading;
            heading = (heading - Focus * Vector3.Dot(heading, Focus)).normalized;
        }

        /// <summary>The finger left on the glass after a pinch keeps panning, as in any maps app.</summary>
        public override bool ContinuesAfterPinch => !Following;

        /// <summary>
        /// Two fingers: pinch to zoom, twist to turn, move both to pan. With real fingers the zoom is direct and
        /// centred on the fingers, so the spot you pinch stays under them; the mouse wheel (editor) still
        /// zooms smoothly about the middle of the screen.
        /// </summary>
        public override bool OnTwoFinger(float pinch, float twistDegrees, Vector2 pan, Vector2 centre)
        {
            if (!Accepting) return false;
            Interrupt();
            spinSpeed = 0f;
            bool fingers = TouchInput.AnyTouchDown;
            bool anchor = fingers && !Following;
            // The ground under the fingers' midpoint, before anything moves.
            Vector3 under = Focus;
            bool held = anchor && Planet.ScreenToSurface(centre - pan, out under);

            if (Mathf.Abs(pinch - 1f) > 1e-4f)
            {
                targetAltitude = Mathf.Clamp(targetAltitude / pinch, MinAltitude, MaxAltitude);
                if (fingers) Altitude = targetAltitude; // direct manipulation: the zoom tracks the fingers exactly
            }
            if (Mathf.Abs(twistDegrees) > 0.01f) heading = Quaternion.AngleAxis(twistDegrees, Focus) * heading;

            if (held)
            {
                // Put the ground that was under the fingers back under them (covers both pan and zoom-to-point).
                Apply();
                if (Planet.ScreenToSurface(centre, out Vector3 now)) RotateView(now, under);
            }
            else if (!fingers && pan.sqrMagnitude > 0.01f && !Following) Pan(-pan); // middle-drag in the editor
            Apply();
            return true;
        }

        public override bool OnDoubleTap(Vector2 pos)
        {
            if (!Accepting) return false;
            if (!Planet.ScreenToSurface(pos, out Vector3 dir)) return false;
            Interrupt();
            if (Following) StopFollow();
            FlyTo(dir, Mathf.Max(MinAltitude * 1.6f, Altitude * 0.5f), 0.6f);
            return true;
        }

        // ------------------------------------------------------------------ update

        void LateUpdate()
        {
            if (Cam == null || Planet == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (flying)
            {
                flyT += dt / flyDuration;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flyT));
                Vector3 prev = Focus;
                Focus = SphereMath.Slerp(flyFrom, flyTo, e);
                CarryHeading(prev);
                // Arc up and back down on long hops so the journey reads clearly.
                float hop = SphereMath.Angle(flyFrom, flyTo);
                float lift = Mathf.Sin(e * Mathf.PI) * Mathf.Min(40f, hop * Planet.Radius * 0.35f);
                Altitude = Mathf.Min(MaxAltitude, Mathf.Lerp(flyAltFrom, flyAltTo, e) + lift);
                targetAltitude = flyAltTo;
                if (flyT >= 1f) flying = false;
            }
            else
            {
                if (followTarget != null)
                {
                    if (followAlive != null && !followAlive()) StopFollow();
                    else
                    {
                        Vector3 prev = Focus;
                        Focus = SphereMath.Slerp(Focus, followTarget().normalized, 1f - Mathf.Exp(-dt * 5f));
                        CarryHeading(prev);
                    }
                }
                else if (Showcase) TickShowcase(dt);
                else if (TouchInput.AnyTouchDown)
                {
                    // A finger landing on a coasting globe catches it.
                    if (!dragging) spinSpeed = 0f;
                }
                else if (spinSpeed > 1e-4f)
                {
                    ApplyRotation(Quaternion.AngleAxis(spinSpeed * dt * Mathf.Rad2Deg, spinAxis));
                    spinSpeed *= Mathf.Exp(-dt * 3.2f);
                }
                Altitude = Mathf.Lerp(Altitude, targetAltitude, 1f - Mathf.Exp(-dt * 9f));
            }
            Apply();
        }

        void CarryHeading(Vector3 previousFocus)
        {
            Vector3 axis = Vector3.Cross(previousFocus, Focus);
            float m = axis.magnitude;
            if (m > 1e-7f) heading = Quaternion.AngleAxis(Mathf.Asin(Mathf.Clamp01(m)) * Mathf.Rad2Deg, axis / m) * heading;
            heading = (heading - Focus * Vector3.Dot(heading, Focus)).normalized;
            if (heading.sqrMagnitude < 0.5f) heading = SphereMath.Forward(Focus, 0f);
        }

        void TickShowcase(float dt)
        {
            showcasePhase += dt;
            if (showcaseMenu)
            {
                ApplyRotation(Quaternion.AngleAxis(dt * 3.2f, showcaseAxis));
                targetAltitude = Mathf.Min(MaxAltitude, Planet.Radius * (2.5f + 0.25f * Mathf.Sin(showcasePhase * 0.12f)));
                return;
            }
            showcaseTimer -= dt;
            if (showcaseTimer <= 0f)
            {
                showcaseTimer = 11f;
                Vector3? poi = showcasePoi != null ? showcasePoi() : null;
                if (poi.HasValue)
                {
                    bool wide = UnityEngine.Random.value < 0.3f;
                    FlyTo(poi.Value, wide ? UnityEngine.Random.Range(28f, 55f) : UnityEngine.Random.Range(7f, 14f), 3.2f);
                    return;
                }
                targetAltitude = UnityEngine.Random.Range(30f, 70f);
            }
            // Slow orbit about the subject between hops.
            heading = Quaternion.AngleAxis(dt * 6f, Focus) * heading;
            ApplyRotation(Quaternion.AngleAxis(dt * 0.6f, Cam.transform.up));
        }

        /// <summary>Camera pitch away from straight-down, in degrees, for the current altitude.</summary>
        float Tilt()
        {
            float t = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 110f, Altitude));
            return 54f * t * Mathf.Clamp01(TiltScale);
        }

        void Apply()
        {
            if (Cam == null || Planet == null) return;
            if (Focus.sqrMagnitude < 0.5f) Focus = Vector3.up;
            if (heading.sqrMagnitude < 0.5f || Mathf.Abs(Vector3.Dot(heading, Focus)) > 0.01f)
            {
                heading = heading - Focus * Vector3.Dot(heading, Focus);
                heading = heading.sqrMagnitude > 1e-6f ? heading.normalized : SphereMath.Forward(Focus, 0f);
            }
            float ground = Mathf.Max(0f, Planet.Terrain.SampleHeight(Focus));
            Vector3 target = Focus * (Planet.Radius + ground + 0.25f);
            float tilt = Tilt() * Mathf.Deg2Rad;
            Vector3 offset = Focus * Mathf.Cos(tilt) - heading * Mathf.Sin(tilt);
            Vector3 pos = target + offset * Altitude;
            // Never dip into a hillside behind the focus point.
            float minR = Planet.Radius + Mathf.Max(0f, Planet.Terrain.SampleHeight(pos.normalized)) + 1.2f;
            if (pos.magnitude < minR) pos = pos.normalized * minR;
            Vector3 up = heading * Mathf.Cos(tilt) + Focus * Mathf.Sin(tilt);
            Cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((target - pos).normalized, up));
            // Push the near plane out as the camera climbs: nothing is ever that close from high up, and depth
            // precision (16-bit on some older GPUs) goes to the scene instead of the empty air in front of the lens.
            Cam.nearClipPlane = Mathf.Clamp(Altitude * 0.05f, 0.3f, 12f);
            lastFocus = Focus;
        }

        /// <summary>Focus xyz + altitude, for saving.</summary>
        public float[] GetState() => new[] { Focus.x, Focus.y, Focus.z, targetAltitude };

        public void SetState(float[] s)
        {
            if (s == null || s.Length < 4) return;
            var f = new Vector3(s[0], s[1], s[2]);
            if (f.sqrMagnitude < 0.5f) return;
            SetView(f, s[3]);
        }
    }
}
