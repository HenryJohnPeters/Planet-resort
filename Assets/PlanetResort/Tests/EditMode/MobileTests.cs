using NUnit.Framework;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// The rules that make the game comfortable on a phone: interface scale across screen sizes, finger-sized
    /// touch areas and slop, swipe-to-close sheets, the idle battery saver and takings paid on return.
    /// </summary>
    public class MobileTests
    {
        [Test]
        public void EveryPhoneGetsTheDesignedCanvasAndTabletsGetMore()
        {
            // Short side in pixels, long side, density: a range of real phones.
            float[,] phones =
            {
                { 1170f, 2532f, 460f },  // 6.1 in iPhone
                { 1290f, 2796f, 460f },  // 6.7 in iPhone
                { 750f, 1334f, 326f },   // 4.7 in iPhone SE
                { 1080f, 2400f, 420f },  // typical Android
                { 1440f, 3120f, 505f },  // large Android flagship
                { 720f, 1600f, 270f },   // budget Android
                { 1080f, 2092f, 408f },  // foldable, folded
            };
            for (int i = 0; i < phones.GetLength(0); i++)
                Assert.AreEqual(Ergonomics.PhoneShortSide, Ergonomics.ShortSideUnits(phones[i, 0], phones[i, 1], phones[i, 2], true), 0.01f,
                    "phone " + i + " keeps the layout it was designed for");

            float mini = Ergonomics.ShortSideUnits(1488f, 2266f, 326f, true);   // 8.3 in tablet
            float big = Ergonomics.ShortSideUnits(1640f, 2360f, 264f, true);    // 10.9 in tablet
            float fold = Ergonomics.ShortSideUnits(1812f, 2176f, 374f, true);   // foldable, open
            Assert.Greater(mini, Ergonomics.PhoneShortSide * 1.3f, "controls do not balloon on a small tablet");
            Assert.Greater(big, mini, "bigger glass, more room");
            Assert.LessOrEqual(big, Ergonomics.PhoneShortSide * Ergonomics.MaxTabletFactor + 0.01f, "but never tiny controls");
            Assert.Greater(fold, Ergonomics.PhoneShortSide, "an unfolded foldable is a small tablet");

            // Without a density to trust: proportions decide, and a phone shape is always a phone.
            Assert.AreEqual(Ergonomics.PhoneShortSide, Ergonomics.ShortSideUnits(1080f, 1920f, 96f, false), 0.01f);
            Assert.AreEqual(Ergonomics.PhoneShortSide * Ergonomics.UnknownTabletFactor, Ergonomics.ShortSideUnits(1536f, 2048f, 0f, false), 0.01f);
            Assert.AreEqual(Ergonomics.PhoneShortSide * Ergonomics.UnknownTabletFactor, Ergonomics.ShortSideUnits(1536f, 2048f, 0f, true), 0.01f,
                "a density of 0 is not trusted");
        }

        [Test]
        public void SmallControlsGetAFingerSizedTouchArea()
        {
            Ergonomics.HitPadding(72f, 72f, Ergonomics.MinHit, out float x, out float y);
            Assert.AreEqual(24f, x, 0.001f); Assert.AreEqual(24f, y, 0.001f);
            Ergonomics.HitPadding(400f, 104f, Ergonomics.MinHit, out x, out y);
            Assert.AreEqual(0f, x, 0.001f, "wide buttons are already wide enough");
            Assert.AreEqual(8f, y, 0.001f);
            Ergonomics.HitPadding(160f, 160f, Ergonomics.MinHit, out x, out y);
            Assert.AreEqual(0f, x); Assert.AreEqual(0f, y, "big controls are left alone");

            // 120 canvas units on a 393 pt wide phone is the 44 pt Apple asks for, near enough.
            float points = Ergonomics.MinHit / Ergonomics.PhoneShortSide * 393f;
            Assert.That(points, Is.InRange(42f, 48f));
        }

        [Test]
        public void TapSlopIsAPhysicalDistance()
        {
            float mm(float px, float dpi) => px / dpi * 25.4f;
            foreach (float dpi in new[] { 270f, 326f, 420f, 460f, 505f })
                Assert.That(mm(Ergonomics.SlopPixels(dpi), dpi), Is.InRange(1.6f, 2f), "about 1.8 mm at " + dpi + " dpi");
            Assert.GreaterOrEqual(Ergonomics.SlopPixels(0f), 10f, "unknown density still gets a usable slop");
            Assert.Greater(Ergonomics.SlopPixels(460f), 10f, "Unity's default of 10 px is under 0.6 mm on a modern phone");
        }

        [Test]
        public void SlidersSlideSidewaysAndListsScrollUpAndDown()
        {
            Assert.IsTrue(Ergonomics.IsVerticalDrag(4f, -30f));
            Assert.IsTrue(Ergonomics.IsVerticalDrag(-10f, 25f));
            Assert.IsFalse(Ergonomics.IsVerticalDrag(30f, 4f));
            Assert.IsFalse(Ergonomics.IsVerticalDrag(-25f, 25f), "a perfect diagonal slides");
        }

        [Test]
        public void SheetsCloseWhenPulledWellDownOrFlicked()
        {
            const float h = 800f;
            Assert.IsFalse(Ergonomics.SheetShouldClose(0f, 5000f, h), "not moved, not closed");
            Assert.IsFalse(Ergonomics.SheetShouldClose(-10f, 0f, h), "pulled up");
            Assert.IsFalse(Ergonomics.SheetShouldClose(120f, 300f, h), "a little tug springs back");
            Assert.IsTrue(Ergonomics.SheetShouldClose(h * 0.35f, 0f, h), "dragged a third of the way");
            Assert.IsTrue(Ergonomics.SheetShouldClose(60f, 2400f, h), "a quick flick");
            Assert.IsFalse(Ergonomics.SheetShouldClose(10f, 2400f, h), "a twitch is not a flick");
        }

        [Test]
        public void TheIdleSaverRestsOnlyWhenNobodyIsWatching()
        {
            Assert.AreEqual(60, Ergonomics.FrameRate(60, false));
            Assert.AreEqual(Ergonomics.IdleFps, Ergonomics.FrameRate(60, true));
            Assert.AreEqual(30, Ergonomics.FrameRate(30, true), "never raises a lower choice");

            Assert.IsFalse(Ergonomics.Idle(5f, true, false), "just touched");
            Assert.IsTrue(Ergonomics.Idle(Ergonomics.IdleFpsAfter + 1f, true, false));
            Assert.IsFalse(Ergonomics.Idle(999f, false, false), "switched off in Settings");
            Assert.IsFalse(Ergonomics.Idle(999f, true, true), "showcase and postcard modes are for watching");

            Assert.IsFalse(Ergonomics.MaySleep(Ergonomics.IdleFpsAfter + 1f, true, false), "resting is not sleeping");
            Assert.IsTrue(Ergonomics.MaySleep(Ergonomics.IdleSleepAfter + 1f, true, false));
            Assert.IsFalse(Ergonomics.MaySleep(Ergonomics.IdleSleepAfter + 1f, true, true));
            Assert.Greater(Ergonomics.IdleSleepAfter, Ergonomics.IdleFpsAfter * 5f);
        }

        [Test]
        public void TextStartsAtThePhonesOwnSize()
        {
            Assert.AreEqual(1f, Ergonomics.TextScaleFromSystem(1f), 1e-4f, "standard stays standard");
            Assert.AreEqual(1.15f, Ergonomics.TextScaleFromSystem(1.15f), 1e-4f, "Android 'large'");
            Assert.AreEqual(1.1f, Ergonomics.TextScaleFromSystem(19f / 17f), 1e-4f, "iOS Extra Large snaps to a slider step");
            Assert.AreEqual(Ergonomics.TextScaleMax, Ergonomics.TextScaleFromSystem(2f), 1e-4f, "huge accessibility sizes stop at the largest the layouts take");
            Assert.AreEqual(Ergonomics.TextScaleMin, Ergonomics.TextScaleFromSystem(0.8f), 1e-4f);
            Assert.AreEqual(1f, Ergonomics.TextScaleFromSystem(0f), "unknown means standard");
            Assert.AreEqual(1f, Ergonomics.TextScaleFromSystem(float.NaN));
            for (float x = 0.5f; x < 2.5f; x += 0.013f)
            {
                float t = Ergonomics.TextScaleFromSystem(x);
                float steps = (t - Ergonomics.TextScaleMin) / Ergonomics.TextScaleStep;
                Assert.AreEqual(System.Math.Round(steps), steps, 1e-3, "always a slider step, for " + x);
            }
        }

        [Test]
        public void PathFindingCacheShrinksWhenMemoryIsShort()
        {
            using (var r = new TestResort(level: 3))
            {
                FlowFieldCache flow = r.Sim.Flow;
                flow.Clear();
                int vertices = r.Sim.Terrain.Grid.VertexCount;
                for (int g = 0; g < 40; g++) flow.Get(g * 37 % vertices);
                flow.Process(100);
                Assert.AreEqual(40, flow.Count);
                // Guests have just used the first five: those must survive the trim.
                for (int g = 0; g < 5; g++) Assert.IsNotNull(flow.Get(g * 37 % vertices));
                Assert.AreEqual(30, flow.Trim(10));
                Assert.AreEqual(10, flow.Count);
                Assert.AreEqual(0, flow.Trim(20), "nothing to drop");
                for (int g = 0; g < 5; g++) Assert.IsNotNull(flow.Get(g * 37 % vertices), "recently used field " + g + " was kept");
                Assert.AreEqual(10, flow.Trim(0));
                Assert.IsNull(flow.Get(5), "a dropped field is simply worked out again");
                flow.Process(10);
                Assert.IsNotNull(flow.Get(5));
            }
        }

        [Test]
        public void TheFasterSaveChecksumMatchesTheOldOne()
        {
            // The standard CRC-32 check value: saves written before the table-driven version still load.
            Assert.AreEqual(0xCBF43926u, SaveStore.Crc32("123456789"));
            Assert.AreEqual(0u, SaveStore.Crc32(""));
            string text = "Planet Resort \u00e9t\u00e9 \U0001F680 " + new string('x', 5000);
            uint slow = 0xFFFFFFFFu;
            foreach (byte b in System.Text.Encoding.UTF8.GetBytes(text))
            {
                slow ^= b;
                for (int k = 0; k < 8; k++) slow = (slow & 1) != 0 ? (slow >> 1) ^ 0xEDB88320u : slow >> 1;
            }
            Assert.AreEqual(~slow, SaveStore.Crc32(text));
        }

        [Test]
        public void NeighboursInATightRowNeverShareATouch()
        {
            // An 80-wide swatch on its own grows to 120 (20 each side)...
            Ergonomics.HitPadding(80f, 104f, 120f, -1f, -1f, out float x, out float y);
            Assert.AreEqual(20f, x, 1e-4f);
            Assert.AreEqual(8f, y, 1e-4f);
            // ...but in a row 8 apart it may only take half the gap, so the touch areas meet and never overlap.
            Ergonomics.HitPadding(80f, 104f, 120f, 8f, -1f, out x, out y);
            Assert.AreEqual(4f, x, 1e-4f);
            Assert.AreEqual(8f, y, 1e-4f, "the row does not limit the other direction");
            Ergonomics.HitPadding(80f, 104f, 120f, 0f, 6f, out x, out y);
            Assert.AreEqual(0f, x, 1e-4f, "touching neighbours keep exactly their own area");
            Assert.AreEqual(3f, y, 1e-4f);
            Ergonomics.HitPadding(200f, 140f, 120f, 2f, 2f, out x, out y);
            Assert.AreEqual(0f, x, 1e-4f, "big controls are never grown");
            Assert.AreEqual(0f, y, 1e-4f);
        }

        [Test]
        public void OneThumbZoomFollowsTheSlide()
        {
            const float shortPx = 1080f;
            Assert.AreEqual(1f, Ergonomics.OneFingerZoom(0f, shortPx), 1e-5f);
            Assert.Greater(Ergonomics.OneFingerZoom(-50f, shortPx), 1f, "sliding down zooms in");
            Assert.Less(Ergonomics.OneFingerZoom(50f, shortPx), 1f, "sliding up zooms out");
            float span = shortPx * Ergonomics.OneFingerZoomSpan;
            Assert.AreEqual(2f, Ergonomics.OneFingerZoom(-span, shortPx), 1e-4f, "one span doubles the view");
            // A slide in several small steps ends where one long slide would: the zoom tracks the thumb exactly.
            float stepped = 1f;
            for (int i = 0; i < 10; i++) stepped *= Ergonomics.OneFingerZoom(-span / 10f, shortPx);
            Assert.AreEqual(Ergonomics.OneFingerZoom(-span, shortPx), stepped, 1e-4f);
            // There and back again leaves the view where it started.
            Assert.AreEqual(1f, Ergonomics.OneFingerZoom(120f, shortPx) * Ergonomics.OneFingerZoom(-120f, shortPx), 1e-5f);
            Assert.IsFalse(float.IsNaN(Ergonomics.OneFingerZoom(10f, 0f)), "a zero-size screen does not break it");
        }

        [Test]
        public void ComingBackPaysTheSameTakingsAsAColdStart()
        {
            using (var r = new TestResort(level: 3))
            {
                // A real working resort: offline pay follows its operating rate and the guests' spending ceiling
                // (see GameplayFixTests), so the expectations are read from it rather than set by hand.
                r.Build(14);
                r.RunDays(1f);
                Assert.Greater(r.Sim.OfflineRate, 0f, "a working resort earns while away");
                double before = r.Sim.Economy.Money;
                Assert.AreEqual(0, r.Sim.ApplyOffline(30), "a glance at a message earns nothing");
                float rate = r.Sim.OfflineRate;
                int tenMinutes = r.Sim.ApplyOffline(600);
                Assert.AreEqual((int)(600 * rate * ResortSim.OfflineShare), tenMinutes, 1, "30% of the rate for ten minutes away");
                Assert.AreEqual(before + tenMinutes, r.Sim.Economy.Money, 0.5);
                int capped = r.Sim.ApplyOffline(2 * 3600);
                Assert.AreEqual(capped, r.Sim.ApplyOffline(9 * 3600), 1, "two hours is the most that is ever banked");

                r.Sim.Economy.NetRate = -5f;
                Assert.AreEqual(0, r.Sim.ApplyOffline(3600), "a loss-making resort is not charged for the time away");
            }
            using (var sandbox = new TestResort(level: 3, sandbox: true))
            {
                sandbox.Sim.Economy.NetRate = 10f;
                Assert.AreEqual(0, sandbox.Sim.ApplyOffline(3600), "the sandbox has no takings to bank");
            }
        }
    }
}
