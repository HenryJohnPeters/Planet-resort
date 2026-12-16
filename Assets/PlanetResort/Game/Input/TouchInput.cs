using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PlanetResort.Game
{
    /// <summary>
    /// Something that can respond to world gestures. Handlers are asked in priority order and the first to
    /// return true owns that gesture, which is how construction and camera controls stay cleanly separated.
    /// </summary>
    public abstract class GestureHandler : MonoBehaviour
    {
        public virtual int Priority => 0;
        public virtual bool OnTap(Vector2 pos) => false;
        public virtual bool OnDoubleTap(Vector2 pos) => false;
        public virtual bool OnLongPress(Vector2 pos) => false;
        /// <summary>Return true to capture this one-finger drag until it ends.</summary>
        public virtual bool OnDragBegin(Vector2 startPos) => false;
        public virtual void OnDrag(Vector2 pos, Vector2 delta) { }
        public virtual void OnDragEnd(Vector2 pos, bool cancelled) { }
        /// <summary>Two-finger gesture, per frame. pinch is a scale factor (>1 = fingers moving apart).</summary>
        public virtual bool OnTwoFinger(float pinch, float twistDegrees, Vector2 pan, Vector2 centre) => false;
        public virtual void OnTwoFingerEnd() { }
        /// <summary>
        /// When one finger of a pinch lifts and the other stays down, handlers that return true here are
        /// offered the rest as an ordinary drag (the camera keeps panning). Tools that draw with one finger
        /// leave it false so a pinch never turns into a stray stroke.
        /// </summary>
        public virtual bool ContinuesAfterPinch => false;
        /// <summary>
        /// Whether a double tap followed by an up-or-down slide may zoom the camera right now. Tools that read
        /// quick taps and strokes (drawing paths, sculpting) return false so their gestures stay their own.
        /// </summary>
        public virtual bool AllowsOneFingerZoom => true;

        protected virtual void OnEnable() { TouchInput.Register(this); }
        protected virtual void OnDisable() { TouchInput.Unregister(this); }
    }

    /// <summary>
    /// Turns raw touches (or mouse input on desktop/editor) into taps, drags, pinches and twists, ignoring
    /// anything that starts on the UI. Double tap and slide up or down zooms with one thumb.
    /// Mouse: left = one finger, wheel = pinch, right-drag = twist, middle-drag = two-finger pan.
    /// </summary>
    public sealed class TouchInput : MonoBehaviour
    {
        static readonly List<GestureHandler> handlers = new List<GestureHandler>();
        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        static PointerEventData pointerData;

        public static bool AnyTouchDown { get; private set; }
        /// <summary>Unscaled time of the last touch, click, wheel or key: what the idle battery saver watches.</summary>
        public static float LastInputTime { get; private set; }

        /// <summary>Counts as fresh attention without a touch (the app has just come back to the front).</summary>
        public static void MarkInput() { LastInputTime = Time.unscaledTime; }
        /// <summary>Set by modal UI to stop all world gestures.</summary>
        public static bool Blocked;

        enum Phase { Idle, Pending, Dragging, Two, Zoom, Dead }
        Phase phase;
        Vector2 startPos, lastPos, lastTapPos;
        float startTime, lastTapTime = -10f, zoomPrevY;
        bool longPressFired, secondTouch;
        GestureHandler captor;
        float prevDist, prevAngle; Vector2 prevCentre;
        bool twoActive;
        Vector2 mouseAltPrev;

        public static void Register(GestureHandler h)
        {
            if (handlers.Contains(h)) return;
            handlers.Add(h);
            handlers.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        }

        public static void Unregister(GestureHandler h) => handlers.Remove(h);

        /// <summary>Hold time after which a resting finger is a long press rather than a tap.</summary>
        public const float LongPressSeconds = 0.55f;

        /// <summary>
        /// How far a finger may wander, in screen pixels, and still count as a tap: about 1.8 mm on any screen.
        /// A fixed pixel count is far too small on a 450 dpi phone, where the UI then mistakes every slightly
        /// shaky tap in a list for a scroll.
        /// </summary>
        public static float Slop => SlopFor(Screen.dpi);

        public static float SlopFor(float dpi) => PlanetResort.Core.Ergonomics.SlopPixels(dpi);

        float DragThreshold => Slop;

        void Start() { ApplyUiThreshold(); }

        /// <summary>Gives Unity's UI the same finger-sized threshold, so buttons in scrolling lists keep their taps.</summary>
        public static void ApplyUiThreshold()
        {
            EventSystem es = EventSystem.current;
            if (es != null) es.pixelDragThreshold = Mathf.RoundToInt(Slop);
        }

        public static bool OverUI(Vector2 pos)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            if (pointerData == null) pointerData = new PointerEventData(es);
            pointerData.position = pos;
            uiHits.Clear();
            es.RaycastAll(pointerData, uiHits);
            return uiHits.Count > 0;
        }

        void Update()
        {
            int count; Vector2 p0, p1 = Vector2.zero;
            bool mouse = Input.touchCount == 0 && Input.mousePresent;
            if (mouse)
            {
                count = Input.GetMouseButton(0) ? 1 : 0;
                p0 = Input.mousePosition;
                HandleMouseExtras(p0);
            }
            else
            {
                count = Input.touchCount;
                p0 = count > 0 ? Input.GetTouch(0).position : Vector2.zero;
                if (count > 1) p1 = Input.GetTouch(1).position;
            }
            AnyTouchDown = count > 0;
            if (count > 0 || Input.anyKey || (mouse && Input.mouseScrollDelta.sqrMagnitude > 0f)) LastInputTime = Time.unscaledTime;

            if (Blocked)
            {
                if (phase == Phase.Dragging) EndDrag(lastPos, true);
                if (twoActive) EndTwo();
                phase = count > 0 ? Phase.Dead : Phase.Idle;
                return;
            }

            switch (phase)
            {
                case Phase.Idle:
                    if (count == 1)
                    {
                        if (OverUI(p0)) { phase = Phase.Dead; break; }
                        phase = Phase.Pending; startPos = lastPos = p0; startTime = Time.unscaledTime; longPressFired = false;
                        // Down again straight after a tap, in the same place: a double tap, or the start of a one-thumb zoom.
                        secondTouch = startTime - lastTapTime < PlanetResort.Core.Ergonomics.DoubleTapSeconds
                                      && (p0 - lastTapPos).magnitude < DragThreshold * 3f;
                    }
                    else if (count >= 2)
                    {
                        if (OverUI(p0) || OverUI(p1)) { phase = Phase.Dead; break; }
                        BeginTwo(p0, p1);
                    }
                    break;

                case Phase.Pending:
                    if (count >= 2) { BeginTwo(p0, p1); break; }
                    if (count == 0)
                    {
                        // Any release before the long press fired is a tap: there is no dead zone in between.
                        if (!longPressFired) Tap(lastPos);
                        phase = Phase.Idle;
                        break;
                    }
                    lastPos = p0;
                    if ((p0 - startPos).magnitude > DragThreshold)
                    {
                        Vector2 moved = p0 - startPos;
                        if (secondTouch && PlanetResort.Core.Ergonomics.IsVerticalDrag(moved.x, moved.y) && OneFingerZoomAllowed())
                        {
                            // Double tap and slide: zoom with one thumb, held on the spot that was tapped.
                            phase = Phase.Zoom; twoActive = true; lastTapTime = -10f;
                            zoomPrevY = startPos.y;
                            UpdateZoom(p0);
                            break;
                        }
                        captor = null;
                        for (int i = 0; i < handlers.Count; i++)
                        {
                            GestureHandler h = handlers[i]; // a handler may unregister itself inside the callback
                            if (h.isActiveAndEnabled && h.OnDragBegin(startPos)) { captor = h; break; }
                        }
                        phase = Phase.Dragging;
                        if (captor != null) captor.OnDrag(p0, p0 - startPos);
                    }
                    else if (!longPressFired && Time.unscaledTime - startTime > LongPressSeconds)
                    {
                        longPressFired = true;
                        for (int i = 0; i < handlers.Count; i++)
                        {
                            GestureHandler h = handlers[i];
                            if (h.isActiveAndEnabled && h.OnLongPress(p0)) break;
                        }
                    }
                    break;

                case Phase.Dragging:
                    if (count >= 2) { EndDrag(lastPos, true); BeginTwo(p0, p1); break; }
                    if (count == 0) { EndDrag(lastPos, false); phase = Phase.Idle; break; }
                    if (captor != null && p0 != lastPos) captor.OnDrag(p0, p0 - lastPos);
                    lastPos = p0;
                    break;

                case Phase.Two:
                    if (count < 2)
                    {
                        EndTwo();
                        if (count == 1 && ContinueAfterPinch(p0)) break;
                        phase = count == 0 ? Phase.Idle : Phase.Dead;
                        break;
                    }
                    UpdateTwo(p0, p1);
                    break;

                case Phase.Zoom:
                    if (count >= 2) { EndTwo(); BeginTwo(p0, p1); break; }
                    if (count == 0) { EndTwo(); phase = Phase.Idle; break; }
                    UpdateZoom(p0);
                    lastPos = p0;
                    break;

                case Phase.Dead:
                    if (count == 0) phase = Phase.Idle;
                    break;
            }
        }

        void UpdateZoom(Vector2 p)
        {
            float dy = p.y - zoomPrevY;
            if (Mathf.Abs(dy) < 0.01f) return;
            zoomPrevY = p.y;
            float shortPx = Mathf.Min(Screen.width, Screen.height);
            DispatchTwo(PlanetResort.Core.Ergonomics.OneFingerZoom(dy, shortPx), 0f, Vector2.zero, startPos);
        }

        static bool OneFingerZoomAllowed()
        {
            for (int i = 0; i < handlers.Count; i++)
            {
                GestureHandler h = handlers[i];
                if (h.isActiveAndEnabled && !h.AllowsOneFingerZoom) return false;
            }
            return true;
        }

        void Tap(Vector2 pos)
        {
            bool isDouble = Time.unscaledTime - lastTapTime < PlanetResort.Core.Ergonomics.DoubleTapSeconds && (pos - lastTapPos).magnitude < DragThreshold * 3f;
            lastTapTime = isDouble ? -10f : Time.unscaledTime; lastTapPos = pos;
            for (int i = 0; i < handlers.Count; i++)
            {
                GestureHandler h = handlers[i];
                if (!h.isActiveAndEnabled) continue;
                if (isDouble ? h.OnDoubleTap(pos) : h.OnTap(pos)) break;
            }
        }

        /// <summary>The finger left behind by a pinch carries on as a drag for a handler that wants it.</summary>
        bool ContinueAfterPinch(Vector2 pos)
        {
            for (int i = 0; i < handlers.Count; i++)
            {
                GestureHandler h = handlers[i];
                if (!h.isActiveAndEnabled || !h.ContinuesAfterPinch) continue;
                if (!h.OnDragBegin(pos)) continue;
                captor = h; phase = Phase.Dragging;
                startPos = lastPos = pos; startTime = Time.unscaledTime; longPressFired = true;
                return true;
            }
            return false;
        }

        void EndDrag(Vector2 pos, bool cancelled)
        {
            if (captor != null) captor.OnDragEnd(pos, cancelled);
            captor = null;
        }

        void BeginTwo(Vector2 a, Vector2 b)
        {
            phase = Phase.Two; twoActive = true;
            prevDist = Mathf.Max(1f, (a - b).magnitude);
            prevAngle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            prevCentre = (a + b) * 0.5f;
        }

        void UpdateTwo(Vector2 a, Vector2 b)
        {
            float dist = Mathf.Max(1f, (a - b).magnitude);
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            Vector2 centre = (a + b) * 0.5f;
            DispatchTwo(dist / prevDist, Mathf.DeltaAngle(prevAngle, angle), centre - prevCentre, centre);
            prevDist = dist; prevAngle = angle; prevCentre = centre;
        }

        void DispatchTwo(float pinch, float twist, Vector2 pan, Vector2 centre)
        {
            for (int i = 0; i < handlers.Count; i++)
            {
                GestureHandler h = handlers[i];
                if (h.isActiveAndEnabled && h.OnTwoFinger(pinch, twist, pan, centre)) break;
            }
        }

        void EndTwo()
        {
            twoActive = false;
            for (int i = 0; i < handlers.Count; i++)
            {
                GestureHandler h = handlers[i];
                if (h.isActiveAndEnabled) h.OnTwoFingerEnd();
            }
        }

        void HandleMouseExtras(Vector2 pos)
        {
            if (Blocked) return;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && !OverUI(pos)) DispatchTwo(Mathf.Pow(1.12f, wheel), 0f, Vector2.zero, pos);
            bool right = Input.GetMouseButton(1), middle = Input.GetMouseButton(2);
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) mouseAltPrev = pos;
            if ((right || middle) && !OverUI(pos))
            {
                Vector2 d = pos - mouseAltPrev;
                if (d.sqrMagnitude > 0f)
                {
                    if (right) DispatchTwo(1f, d.x * 0.3f, Vector2.zero, pos);
                    else DispatchTwo(1f, 0f, d, pos);
                }
                mouseAltPrev = pos;
            }
            if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2)) EndTwo();
        }
    }
}
