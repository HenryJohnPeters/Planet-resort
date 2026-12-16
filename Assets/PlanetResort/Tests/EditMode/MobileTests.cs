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
        public void ComingBackPaysTheSameTakingsAsAColdStart()
        {
            using (var r = new TestResort(level: 3))
            {
                r.Sim.Economy.NetRate = 10f;
                double before = r.Sim.Economy.Money;
                Assert.AreEqual(0, r.Sim.ApplyOffline(30), "a glance at a message earns nothing");
                Assert.AreEqual(1800, r.Sim.ApplyOffline(600), "30% of the net rate for ten minutes away");
                Assert.AreEqual(before + 1800, r.Sim.Economy.Money, 0.5);
                int capped = r.Sim.ApplyOffline(2 * 3600);
                Assert.AreEqual(capped, r.Sim.ApplyOffline(9 * 3600), "two hours is the most that is ever banked");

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
