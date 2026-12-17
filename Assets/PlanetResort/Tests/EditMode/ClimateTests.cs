using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>Every planet has its own weather (hot, snowy, stormy...) and a slightly different shop.</summary>
    public class ClimateTests
    {
        static GameData D => TestData.Data;

        static ClimateDef Copy(ClimateDef c, float thunder) => new ClimateDef
        {
            id = c.id, name = c.name, icon = c.icon, desc = c.desc, temp = c.temp, swing = c.swing, precip = c.precip, thunder = thunder,
            length = c.length, size = c.size, cloud = c.cloud, wind = c.wind, loves = c.loves, hates = c.hates, mood = c.mood
        };

        /// <summary>Ticks a weather system whose planet always wants a front until one starts.</summary>
        static Weather FirstFront(ClimateDef c, uint seed = 99)
        {
            var w = new Weather(new PlanetDef { rainChance = 1f }, c, seed);
            for (int i = 0; i < 4000 && !w.Raining; i++) w.Tick(0.5f, Vector3.up);
            Assert.IsTrue(w.Raining, c.id + ": no front ever formed");
            return w;
        }

        [Test]
        public void EachClimateBringsItsOwnKindOfFront()
        {
            Weather snow = FirstFront(D.FindClimate("snowy"));
            Assert.AreEqual(Precip.Snow, snow.Kind);
            Assert.AreEqual("weather.snow", snow.RadioKey(true));
            Assert.AreEqual("weather.clear.snow", snow.RadioKey(false));

            Weather dust = FirstFront(D.FindClimate("scorching"));
            Assert.AreEqual(Precip.Dust, dust.Kind);
            Assert.IsFalse(dust.Thunder, "dust storms bring no thunder");
            Assert.AreEqual("weather.dust", dust.RadioKey(true));

            Weather storm = FirstFront(Copy(D.FindClimate("stormy"), 1f));
            Assert.IsTrue(storm.Thunder);
            Assert.AreEqual("weather.storm", storm.RadioKey(true));
            Assert.AreEqual("weather.clear", storm.RadioKey(false));

            Weather shower = FirstFront(Copy(D.FindClimate("temperate"), 0f));
            Assert.AreEqual(Precip.Rain, shower.Kind);
            Assert.IsFalse(shower.Thunder);
            Assert.AreEqual("weather.rain", shower.RadioKey(true));

            Assert.Greater(storm.Harshness, shower.Harshness, "a thunderstorm drives guests indoors harder than a shower");
            Assert.Less(snow.Harshness, shower.Harshness, "snow is half the fun, so it puts guests off less than rain");
        }

        [Test]
        public void StormyPlanetsThunderAndOthersMostlyDoNot()
        {
            int Thunderstorms(string climate)
            {
                var w = new Weather(new PlanetDef { rainChance = 1f }, D.FindClimate(climate), 7);
                int storms = 0;
                w.RainChanged += starting => { if (starting && w.Thunder) storms++; };
                int fronts = 0;
                w.RainChanged += starting => { if (starting) fronts++; };
                for (int i = 0; i < 200000 && fronts < 60; i++) w.Tick(1f, Vector3.up);
                Assert.AreEqual(60, fronts, climate + " fronts");
                return storms;
            }
            Assert.Greater(Thunderstorms("stormy"), 30, "most fronts on a stormy planet are thunderstorms");
            Assert.AreEqual(0, Thunderstorms("scorching"));
            Assert.AreEqual(0, Thunderstorms("snowy"));
            Assert.Less(Thunderstorms("mild"), 10);
        }

        [Test]
        public void HotPlanetsAreHotAndSnowyOnesFreeze()
        {
            float Midday(string planet) { PlanetDef p = D.Planet(planet); return new Weather(p, D.ClimateFor(p), 1).TemperatureAt(Vector3.up, 1f); }
            Assert.Greater(Midday("scorchio"), 35f);
            Assert.Less(Midday("glacia"), 0f);
            Assert.Greater(Midday("scorchio"), Midday("paradiso"));
            Assert.Greater(Midday("paradiso"), Midday("glacia"));

            PlanetDef g = D.Planet("glacia");
            var w = new Weather(g, D.ClimateFor(g), 1);
            Assert.Less(w.TemperatureAt(Vector3.up, -1f), w.TemperatureAt(Vector3.up, 1f), "midnight is colder than midday");

            // The resort itself reports the same figure the HUD shows.
            using (var r = new TestResort(planet: D.Planet("scorchio")))
                Assert.Greater(r.Sim.Temperature, 25f);
        }

        [Test]
        public void EveryWeatherKeyHasRadioLines()
        {
            foreach (ClimateDef c in D.Climates)
                foreach (bool thunder in new[] { false, true })
                {
                    var w = new Weather(new PlanetDef(), c, 3) { Thunder = thunder };
                    foreach (string key in new[] { w.RadioKey(true), w.RadioKey(false), w.IdleKey })
                        Assert.IsNotNull(D.RadioFor(key), c.id + (thunder ? " (thunder)" : "") + ": no radio lines for " + key);
                }
        }

        [Test]
        public void APlanetWithoutAClimateGetsASensibleOne()
        {
            Assert.AreEqual("snowy", D.ClimateFor(new PlanetDef { id = "x", snowLat = 0.4f, rainChance = 0.3f }).id);
            Assert.AreEqual("scorching", D.ClimateFor(new PlanetDef { id = "x", snowLat = 1f, rainChance = 0.05f, dryness = 0.5f }).id);
            Assert.AreEqual("humid", D.ClimateFor(new PlanetDef { id = "x", snowLat = 1f, rainChance = 0.5f, dryness = 0.2f }).id);
            Assert.AreEqual("temperate", D.ClimateFor(new PlanetDef { id = "x", snowLat = 1f, rainChance = 0.25f, dryness = 0.3f }).id);
            Assert.AreEqual("temperate", D.ClimateFor(new PlanetDef { id = "x", climate = "no_such_climate", snowLat = 1f, rainChance = 0.25f }).id);
            // Content without any climates (the minimal test catalogue) still gets weather.
            ClimateDef fallback = TestContent.Data.ClimateFor(TestContent.Data.Planets[0]);
            Assert.IsNotNull(fallback);
            Assert.AreEqual("rain", fallback.precip);
        }

        [Test]
        public void ShopsDifferFromPlanetToPlanet()
        {
            PlanetDef glacia = D.Planet("glacia"), paradiso = D.Planet("paradiso"), scorchio = D.Planet("scorchio");
            BuildingDef igloo = D.Building("glacia_igloo_village"), icecream = D.Building("ice_cream"), snowman = D.Building("snowman");
            BuildingDef lounge = D.Building("scorchio_lava_lounge");
            Assert.IsTrue(D.Sells(glacia, igloo));
            Assert.IsFalse(D.Sells(paradiso, igloo), "a local speciality is not sold elsewhere");
            Assert.IsFalse(D.Sells(null, igloo), "nor in the shared catalogue");
            Assert.IsFalse(D.Sells(glacia, icecream), "Glacia does not sell ice cream");
            Assert.IsTrue(D.Sells(paradiso, icecream));
            Assert.IsTrue(D.Sells(null, icecream));
            Assert.IsFalse(D.Sells(scorchio, snowman), "nor Scorchio snowmen");
            Assert.IsTrue(D.Sells(scorchio, lounge));
            Assert.IsFalse(D.Sells(paradiso, D.Building("wild_palm")), "wild scatter is never for sale");

            // Every pair of planets differs, and every planet still sells nearly everything.
            var shops = new List<HashSet<string>>();
            int shared = 0;
            foreach (BuildingDef b in D.Buildings) if (!b.wild && !b.IsLocal) shared++;
            foreach (PlanetDef p in D.Planets)
            {
                var sold = new HashSet<string>();
                foreach (BuildingDef b in D.Buildings) if (D.Sells(p, b)) sold.Add(b.id);
                Assert.Greater(sold.Count, shared * 9 / 10, p.id + " sells too little");
                foreach (HashSet<string> other in shops) Assert.IsFalse(sold.SetEquals(other), p.id + " has the same shop as another planet");
                shops.Add(sold);
            }
        }

        [Test]
        public void GuestsLikeWhatTheClimateSuits()
        {
            using (var r = new TestResort(planet: D.Planet("glacia")))
            {
                Assert.Less(r.Sim.ClimateLiking(D.Building("lagoon_pool")), 0f, "an open-air pool in the snow");
                Assert.Greater(r.Sim.ClimateLiking(D.Building("sauna_barrel")), 0f, "a sauna in the snow");
                Assert.Greater(r.Sim.ClimateLiking(D.Building("glacia_cocoa_chalet")), 0f, "hot cocoa in the snow");
            }
            using (var r = new TestResort(planet: D.Planet("scorchio")))
            {
                Assert.Greater(r.Sim.ClimateLiking(D.Building("lagoon_pool")), 0f, "a pool in the heat");
                Assert.Greater(r.Sim.ClimateLiking(D.Building("ice_cream")), 0f, "ice cream in the heat");
                Assert.Less(r.Sim.ClimateLiking(D.Building("hot_springs")), 0f, "hot springs in the heat");
                Assert.AreEqual(0f, r.Sim.ClimateLiking(D.Building("burger_shack")));
            }
        }

        [Test]
        public void PlacingIsRefusedForWhatThePlanetDoesNotSellButOldBuildingsStay()
        {
            // A Glacia save from before the shop changed still has its ice cream stand after loading.
            PlanetSave save;
            using (var r = new TestResort(planet: D.Planet("glacia"), sandbox: true))
            {
                Placed hut = r.Place(D.Building("ice_cream"));
                Assert.IsNotNull(hut, "the world itself places anything (the shop is what refuses)");
                Assert.IsFalse(r.Sim.Offers(hut.def));
                save = r.Sim.ToSave();
            }
            using (var r = new TestResort(planet: D.Planet("glacia"), save: save))
            {
                bool found = false;
                foreach (Placed p in r.World.Items) found |= p.def.id == "ice_cream";
                Assert.IsTrue(found, "an old building the shop no longer sells survives a reload");
            }
        }
    }
}
