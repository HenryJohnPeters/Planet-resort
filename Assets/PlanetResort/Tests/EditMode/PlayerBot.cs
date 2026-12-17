using System;
using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// A plain, sensible player: follows the objective list, makes sure every need is covered, and reinvests
    /// profit in more beds and matching facilities. No upgrades, no adverts, no price fiddling, so it marks
    /// the pace a careful beginner sets rather than the best possible play. Pays for everything.
    /// </summary>
    public sealed class PlayerBot
    {
        public readonly TestResort R;
        public readonly float[] LevelTime = new float[64];
        public int Built, Skipped;
        /// <summary>Money kept back so running costs never push the resort into the red.</summary>
        public float Reserve = 400f;

        readonly ResortSim sim;
        readonly HashSet<int> connected = new HashSet<int>();
        static readonly float[] Share = { 0.14f, 0.14f, 1f, 0.16f, 0.06f, 0.07f };

        public PlayerBot(TestResort r)
        {
            R = r; sim = r.Sim;
            sim.LevelUp += level => { if (level < LevelTime.Length && LevelTime[level] == 0f) LevelTime[level] = (float)sim.Clock.Time; };
        }

        bool Afford(int cost) => sim.Economy.Money >= cost + Reserve;

        bool TryBuild(BuildingDef def)
        {
            if (def == null || !Afford(def.cost)) return false;
            if (R.Place(def, false) == null) { Skipped++; return false; }
            Built++;
            return true;
        }

        /// <summary>Best thing on offer for a need that the bank balance and the guests' wallets can both stand.</summary>
        BuildingDef Pick(int need, bool night)
        {
            float budget = R.TypicalCash(sim.Package) * (need == Need.Rest ? 0.3f : 0.1f);
            BuildingDef best = null;
            foreach (BuildingDef d in R.AvailableForNeed(need))
            {
                if (need == Need.Fun && d.night != night) continue;
                if (d.water) continue;
                if (best == null) { best = d; continue; } // list is cheapest first: the first entry is the fallback
                if (d.price <= budget && Afford(d.cost)) best = d;
            }
            return best;
        }

        float Capacity(int need, bool night)
        {
            float c = 0f;
            foreach (Placed p in R.World.ByNeed[need]) if (need != Need.Fun || p.def.night == night) c += p.Capacity;
            return c;
        }

        /// <summary>One decision. Call every 20 simulated seconds or so.</summary>
        public void Step()
        {
            World w = R.World;
            if (w.Ports.Count == 0) { TryBuild(R.Cheapest("port")); return; }

            ObjectiveDef o = sim.Progress.CurrentObjective;
            if (o != null)
            {
                switch (o.kind)
                {
                    case "build": if (w.CountOfId(o.target) < o.amount && TryBuild(sim.Data.Building(o.target))) return; break;
                    case "buildCat": if (w.CountOf(o.target) < o.amount && TryBuild(R.Cheapest(o.target))) return; break;
                    case "deco": if (w.DecoCount < o.amount && Afford(60)) { PlaceDecoration(); return; } break;
                    case "paths": if (w.Paths.TotalLength < o.amount && Afford(120) && ConnectNext()) return; break;
                    case "guests": if (R.Beds * 0.85f < o.amount + 2 && TryBuild(Pick(Need.Rest, false))) return; break;
                }
            }

            // Every need covered before anything else.
            int[] order = { Need.Rest, Need.Food, Need.Relax, Need.Fun, Need.Shop };
            foreach (int k in order) if (w.ByNeed[k].Count == 0 && R.AvailableForNeed(k).Count > 0) { TryBuild(Pick(k, false)); return; }

            // Then grow: more beds once the place is filling up, with facilities kept in proportion.
            int beds = R.Beds;
            for (int kind = 0; kind <= Need.Count; kind++)
            {
                if (kind == Need.Rest) continue;
                bool night = kind == Need.Count;
                int need = night ? Need.Fun : kind;
                if (Capacity(need, night) < beds * Share[kind] && TryBuild(Pick(need, night))) return;
            }
            if (sim.Tourists.Population >= beds * 0.75f - 1 && TryBuild(Pick(Need.Rest, false))) return;
            if (w.Ports.Count * 110 < beds) { BuildingDef port = R.Priciest("port"); if (!TryBuild(port)) TryBuild(R.Cheapest("port")); return; }
            // Spare cash goes on paths and flowers.
            if (sim.Economy.Money > 2500f + Reserve)
            {
                if (w.DecoCount < beds && Afford(60)) PlaceDecoration();
                else if (connected.Count < w.Items.Count - w.DecoCount - 1) ConnectNext();
            }
        }

        int decoIndex;
        void PlaceDecoration()
        {
            var decos = new List<BuildingDef>();
            foreach (BuildingDef d in sim.Data.Buildings) if (!d.wild && d.IsDeco && d.unlock <= R.Level && d.cost <= 60 && sim.Offers(d)) decos.Add(d);
            if (decos.Count == 0) return;
            if (R.Place(decos[decoIndex++ % decos.Count], false) != null) Built++;
        }

        bool ConnectNext()
        {
            World w = R.World;
            if (w.Ports.Count == 0) return false;
            foreach (Placed p in new List<Placed>(w.Items))
            {
                if (p.def.IsDeco || p.def.IsPort || p.def.water || !connected.Add(p.uid)) continue;
                return R.Connect(w.Ports[0].entranceDir, p.entranceDir, false) != null;
            }
            return false;
        }
    }
}
