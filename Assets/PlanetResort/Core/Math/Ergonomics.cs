using System;

namespace PlanetResort.Core
{
    /// <summary>
    /// The numbers that make the game comfortable in the hand, kept apart from the engine so they can be tested.
    /// Canvas units: the interface is drawn 1,080 units across a phone's short side, so one unit is roughly
    /// 0.37 pt on an iPhone and 0.38 dp on a typical Android phone.
    /// </summary>
    public static class Ergonomics
    {
        /// <summary>Canvas units across the short side of a phone: what every layout is designed for.</summary>
        public const float PhoneShortSide = 1080f;
        /// <summary>Anything up to this many inches across its short side is treated as a phone.</summary>
        public const float PhoneInches = 3.2f;
        /// <summary>The most a large screen may enlarge the canvas (and so shrink each control) relative to a phone.</summary>
        public const float MaxTabletFactor = 1.8f;
        /// <summary>Used when the pixel density cannot be trusted and the screen has tablet proportions.</summary>
        public const float UnknownTabletFactor = 1.35f;

        /// <summary>
        /// Smallest square a finger can hit reliably: 120 units is about 44 pt (Apple's guideline) and 46 dp
        /// (Android asks for 48) on a phone.
        /// </summary>
        public const float MinHit = 120f;

        /// <summary>How far a finger may wander and still be tapping, in inches (about 1.8 mm).</summary>
        public const float SlopInches = 0.07f;

        /// <summary>Share of its height a sheet must be pulled down to close when let go slowly.</summary>
        public const float SheetCloseFraction = 0.3f;
        /// <summary>Downward speed, in canvas units per second, at which a short flick closes a sheet.</summary>
        public const float SheetFlickSpeed = 1600f;
        /// <summary>A flick still has to move the sheet this far, so a twitch is not a close.</summary>
        public const float SheetFlickMin = 24f;

        /// <summary>Seconds without a touch before frames are rationed.</summary>
        public const float IdleFpsAfter = 40f;
        /// <summary>Seconds without a touch before the screen may sleep as the phone normally would.</summary>
        public const float IdleSleepAfter = 600f;
        /// <summary>Frame rate while idle.</summary>
        public const int IdleFps = 30;

        /// <summary>
        /// Canvas units across a screen's short side. Every phone gets the 1,080 the layouts are drawn for. A
        /// bigger screen (tablet, unfolded foldable) gets proportionally more, up to <see cref="MaxTabletFactor"/>,
        /// so a button ends up a little larger than on a phone (a tablet is held further away) instead of twice
        /// the size. Without a trustworthy density, tablet proportions alone earn a moderate step.
        /// </summary>
        public static float ShortSideUnits(float shortPx, float longPx, float dpi, bool trustDpi)
        {
            float f = 1f;
            if (trustDpi && dpi >= 90f && dpi <= 1000f) f = shortPx / dpi / PhoneInches;
            else if (shortPx > 0f && longPx / shortPx < 1.6f) f = UnknownTabletFactor;
            return PhoneShortSide * Math.Max(1f, Math.Min(MaxTabletFactor, f));
        }

        /// <summary>Extra margin on each side (x horizontally, y vertically) that grows a w x h control to <paramref name="min"/>.</summary>
        public static void HitPadding(float w, float h, float min, out float x, out float y)
        {
            x = Math.Max(0f, (min - w) * 0.5f);
            y = Math.Max(0f, (min - h) * 0.5f);
        }

        /// <summary>
        /// As <see cref="HitPadding(float,float,float,out float,out float)"/>, for a control sitting in a row or column
        /// whose items are gapX / gapY apart (negative = not laid out on that axis). Each side may only grow into half
        /// the gap, so two neighbours never overlap and a tap always lands on the control nearest the finger.
        /// </summary>
        public static void HitPadding(float w, float h, float min, float gapX, float gapY, out float x, out float y)
        {
            HitPadding(w, h, min, out x, out y);
            if (gapX >= 0f) x = Math.Min(x, gapX * 0.5f);
            if (gapY >= 0f) y = Math.Min(y, gapY * 0.5f);
        }

        /// <summary>Tap slop in screen pixels for a screen of the given density (160 assumed when unknown).</summary>
        public static float SlopPixels(float dpi) => Math.Max(10f, (dpi > 0f ? dpi : 160f) * SlopInches);

        /// <summary>A drag that has moved (dx, dy) is up-and-down (a scroll) rather than sideways (a slide).</summary>
        public static bool IsVerticalDrag(float dx, float dy) => Math.Abs(dy) > Math.Abs(dx);

        /// <summary>Seconds after one tap within which a second touch counts as its partner (double tap, or tap-and-slide zoom).</summary>
        public const float DoubleTapSeconds = 0.32f;

        /// <summary>Fraction of the screen's short side a one-thumb zoom slide must travel to halve or double the view.</summary>
        public const float OneFingerZoomSpan = 0.4f;

        /// <summary>
        /// One-thumb zoom (double tap, then slide without lifting): the pinch factor for a slide of dy screen
        /// pixels (positive = up) on a screen whose short side is shortPx. Sliding down zooms in (> 1), as in maps.
        /// </summary>
        public static float OneFingerZoom(float dy, float shortPx)
        {
            float span = Math.Max(1f, shortPx * OneFingerZoomSpan);
            return (float)Math.Pow(2.0, -dy / span);
        }

        /// <summary>Whether a sheet 'height' tall, released 'pulled' units down while moving 'downSpeed', should close.</summary>
        public static bool SheetShouldClose(float pulled, float downSpeed, float height)
        {
            if (pulled <= 0f) return false;
            return pulled > height * SheetCloseFraction || (downSpeed > SheetFlickSpeed && pulled > SheetFlickMin);
        }

        /// <summary>Smallest and largest in-game text scale, and the step the Settings slider moves in.</summary>
        public const float TextScaleMin = 0.85f, TextScaleMax = 1.35f, TextScaleStep = 0.05f;

        /// <summary>
        /// The in-game text scale that matches the phone's own text size setting (Android font scale, iOS
        /// Dynamic Type as a multiple of the default), snapped to the slider's steps and kept in range.
        /// </summary>
        public static float TextScaleFromSystem(float systemScale)
        {
            if (!(systemScale > 0f) || float.IsInfinity(systemScale)) return 1f;
            float s = Math.Max(TextScaleMin, Math.Min(TextScaleMax, systemScale));
            float steps = (float)Math.Round((s - TextScaleMin) / TextScaleStep);
            return (float)Math.Round(TextScaleMin + steps * TextScaleStep, 2);
        }

        /// <summary>The frame rate to ask for: the player's choice, or less when idle.</summary>
        public static int FrameRate(int target, bool idle) => idle ? Math.Min(IdleFps, target) : target;

        /// <summary>Idle state after 'quietSeconds' without input, when the saver is on and nobody is deliberately watching.</summary>
        public static bool Idle(float quietSeconds, bool saverOn, bool watching) => saverOn && !watching && quietSeconds > IdleFpsAfter;

        /// <summary>Whether the screen may go to sleep after 'quietSeconds' without input.</summary>
        public static bool MaySleep(float quietSeconds, bool saverOn, bool watching) => saverOn && !watching && quietSeconds > IdleSleepAfter;
    }
}
