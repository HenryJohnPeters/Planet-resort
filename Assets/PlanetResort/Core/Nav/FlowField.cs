using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// "Which neighbour do I step to next?" for every vertex, for one destination. One field serves every
    /// guest heading to that building, so per-agent navigation is a single array lookup regardless of
    /// crowd size.
    /// </summary>
    public sealed class FlowField
    {
        public const byte None = 255, Arrived = 254;
        public int goal;
        public int version;
        public byte[] next;
        /// <summary>Path cost to the goal in quarter cost-units, saturating.</summary>
        public ushort[] dist;
        internal int lastUse;

        public bool Reachable(int v) => next[v] != None;
        public float Distance(int v) => dist[v] * 0.25f;
    }

    public sealed class FlowFieldCache
    {
        readonly GeoGrid grid;
        readonly NavGraph nav;
        readonly Dictionary<int, FlowField> fields = new Dictionary<int, FlowField>();
        readonly Queue<int> pending = new Queue<int>();
        readonly HashSet<int> queued = new HashSet<int>();
        readonly object gate = new object();
        Thread worker;
        volatile bool running;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        int tick;

        public int MaxFields = 160;
        public int Count { get { lock (gate) return fields.Count; } }
        public int PendingCount { get { lock (gate) return pending.Count; } }

        public FlowFieldCache(GeoGrid grid, NavGraph nav) { this.grid = grid; this.nav = nav; }

        /// <summary>
        /// Returns the field for a goal vertex, or null while the first one is still being computed. A stale
        /// field keeps being served while its replacement is prepared, so guests never stop to think.
        /// </summary>
        public FlowField Get(int goal)
        {
            if (goal < 0) return null;
            lock (gate)
            {
                tick++;
                fields.TryGetValue(goal, out FlowField f);
                if (f != null) f.lastUse = tick;
                if ((f == null || f.version != nav.Version) && queued.Add(goal))
                {
                    pending.Enqueue(goal);
                    wake.Set();
                }
                return f;
            }
        }

        /// <summary>Computes up to 'max' queued fields on the calling thread. Returns how many were done.</summary>
        public int Process(int max)
        {
            int done = 0;
            Scratch scratch = null;
            while (done < max)
            {
                int goal;
                lock (gate)
                {
                    if (pending.Count == 0) break;
                    goal = pending.Dequeue();
                }
                if (scratch == null) scratch = new Scratch(grid.VertexCount);
                int version = nav.Version;
                FlowField f = Compute(grid, nav.Cost, goal, scratch);
                f.version = version;
                lock (gate)
                {
                    queued.Remove(goal);
                    f.lastUse = tick;
                    fields[goal] = f;
                    if (fields.Count > MaxFields) Evict();
                }
                done++;
            }
            return done;
        }

        void Evict()
        {
            int victim = -1, oldest = int.MaxValue;
            foreach (KeyValuePair<int, FlowField> kv in fields)
                if (kv.Value.lastUse < oldest) { oldest = kv.Value.lastUse; victim = kv.Key; }
            if (victim >= 0) fields.Remove(victim);
        }

        /// <summary>Moves field computation onto a background thread so path-finding never costs a frame.</summary>
        public void StartWorker()
        {
            if (worker != null) return;
            running = true;
            worker = new Thread(() =>
            {
                while (running)
                {
                    try { if (Process(1) == 0) wake.WaitOne(250); }
                    catch (System.Exception e) { Debug.LogException(e); }
                }
            }) { IsBackground = true, Name = "PlanetResort.Nav", Priority = System.Threading.ThreadPriority.BelowNormal };
            worker.Start();
        }

        public void StopWorker()
        {
            running = false;
            wake.Set();
            if (worker != null) { worker.Join(500); worker = null; }
        }

        public void Clear()
        {
            lock (gate) { fields.Clear(); pending.Clear(); queued.Clear(); }
        }

        /// <summary>
        /// Drops the least recently used fields until at most 'keep' remain (the phone is short of memory).
        /// Anything dropped is simply worked out again the next time a guest needs it. Returns how many went.
        /// </summary>
        public int Trim(int keep)
        {
            int removed = 0;
            lock (gate)
            {
                while (fields.Count > System.Math.Max(0, keep)) { int before = fields.Count; Evict(); if (fields.Count == before) break; removed++; }
            }
            return removed;
        }

        sealed class Scratch
        {
            public readonly float[] dist; public readonly int[] heap; public readonly int[] heapPos; public int count;
            public Scratch(int n) { dist = new float[n]; heap = new int[n]; heapPos = new int[n]; }
        }

        /// <summary>Dijkstra outward from the goal. Blocked vertices are never entered (the goal itself always is).</summary>
        static FlowField Compute(GeoGrid g, float[] cost, int goal, Scratch s)
        {
            int n = g.VertexCount;
            var f = new FlowField { goal = goal, next = new byte[n], dist = new ushort[n] };
            float[] dist = s.dist; int[] heap = s.heap, pos = s.heapPos;
            for (int i = 0; i < n; i++) { dist[i] = float.PositiveInfinity; f.next[i] = FlowField.None; pos[i] = -1; f.dist[i] = ushort.MaxValue; }
            s.count = 0;
            dist[goal] = 0f; f.next[goal] = FlowField.Arrived;
            Push(s, goal);
            int[] nb = g.Nb;
            while (s.count > 0)
            {
                int u = Pop(s);
                float du = dist[u];
                float cu = float.IsPositiveInfinity(cost[u]) ? NavGraph.GrassCost : cost[u];
                int o = u * GeoGrid.MaxNeighbours;
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                {
                    int v = nb[o + i];
                    if (v < 0) break;
                    float cv = cost[v];
                    if (float.IsPositiveInfinity(cv)) continue;
                    float nd = du + (cu + cv) * 0.5f;
                    if (nd < dist[v])
                    {
                        dist[v] = nd;
                        // Record which of v's neighbour slots leads back to u.
                        int ov = v * GeoGrid.MaxNeighbours;
                        for (int k = 0; k < GeoGrid.MaxNeighbours; k++)
                            if (nb[ov + k] == u) { f.next[v] = (byte)k; break; }
                        if (pos[v] < 0) Push(s, v); else SiftUp(s, pos[v]);
                    }
                }
            }
            for (int i = 0; i < n; i++)
                if (!float.IsPositiveInfinity(dist[i])) f.dist[i] = (ushort)Mathf.Min(65534f, dist[i] * 4f);
            return f;
        }

        static void Push(Scratch s, int v) { s.heap[s.count] = v; s.heapPos[v] = s.count; SiftUp(s, s.count++); }

        static int Pop(Scratch s)
        {
            int top = s.heap[0];
            s.heapPos[top] = -1;
            int last = s.heap[--s.count];
            if (s.count > 0)
            {
                s.heap[0] = last; s.heapPos[last] = 0;
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < s.count && s.dist[s.heap[l]] < s.dist[s.heap[m]]) m = l;
                    if (r < s.count && s.dist[s.heap[r]] < s.dist[s.heap[m]]) m = r;
                    if (m == i) break;
                    Swap(s, i, m); i = m;
                }
            }
            return top;
        }

        static void SiftUp(Scratch s, int i)
        {
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (s.dist[s.heap[i]] >= s.dist[s.heap[p]]) break;
                Swap(s, i, p); i = p;
            }
        }

        static void Swap(Scratch s, int a, int b)
        {
            int va = s.heap[a], vb = s.heap[b];
            s.heap[a] = vb; s.heap[b] = va; s.heapPos[vb] = a; s.heapPos[va] = b;
        }
    }
}
