using System.Collections.Generic;

namespace Gloomdelve
{
    /// <summary>
    /// Which stages a run goes through. GameConfig.stages is the catalogue of everything there is: one block of
    /// stages per area (its levels and its boss arena), then the stages every run ends with (camp, final vault).
    /// Each run draws GameConfig.areasPerRun of the area blocks by its seed and plays them in that drawn order
    /// (the first one too, unless GameConfig.firstAreaFixed pins the run's start to the first area of the catalogue),
    /// then the ending stages. The same seed always gives the same run. An area can have two bosses: the one
    /// marked lateBoss is fought when the area comes third or fourth, the other when it comes first or second.
    /// To add an area: add its block of stages to GameConfig.stages - it joins the draw by itself.
    /// </summary>
    public static class RunPlan
    {
        /// <summary>Fills run.stageOrder / run.stageNames if the run has no plan yet.</summary>
        public static void Ensure(RunState run, GameConfig cfg)
        {
            if (run.stageOrder != null && run.stageOrder.Length > 0) return;
            Build(cfg, run.seed, out run.stageOrder, out run.stageNames);
        }

        /// <summary>Every stage of the catalogue in its written order (editor play-tests and debug starts).</summary>
        public static void UseWholeCatalogue(RunState run, GameConfig cfg)
        {
            run.stageOrder = new int[cfg.stages.Length];
            run.stageNames = new string[cfg.stages.Length];
            for (int i = 0; i < cfg.stages.Length; i++) { run.stageOrder[i] = i; run.stageNames[i] = cfg.stages[i].displayName; }
        }

        /// <summary>A run that is just one stage of the catalogue (Challenge: a single boss fight).</summary>
        public static void UseSingleStage(RunState run, int catalogueIndex, string name)
        {
            run.stageOrder = new[] { catalogueIndex };
            run.stageNames = new[] { name ?? "" };
        }

        public static void Build(GameConfig cfg, int seed, out int[] order, out string[] names)
        {
            // area blocks: the area / boss stages of each area, in the order the areas first appear (a stage added
            // later for an area - its second boss, written after the ending - still joins that area's block);
            // everything else is the ending
            var blocks = new List<List<int>>();
            var blockOf = new Dictionary<AreaConfig, List<int>>();
            var ending = new List<int>();
            for (int i = 0; i < cfg.stages.Length; i++)
            {
                var st = cfg.stages[i];
                if (st.kind == LevelKind.Area || st.kind == LevelKind.Boss)
                {
                    if (st.area == null || !blockOf.TryGetValue(st.area, out var bl))
                    {
                        bl = new List<int>();
                        blocks.Add(bl);
                        if (st.area != null) blockOf[st.area] = bl;
                    }
                    bl.Add(i);
                }
                else ending.Add(i);
            }

            var picked = new List<List<int>>();
            int want = cfg.areasPerRun <= 0 ? blocks.Count : System.Math.Min(cfg.areasPerRun, blocks.Count);
            if (cfg.areasPerRun <= 0) picked.AddRange(blocks);      // 0 = every area, in the written order
            else
            {
                var pool = new List<List<int>>(blocks);
                var rng = new Rng(Rng.Hash(seed, 9173));
                if (cfg.firstAreaFixed && pool.Count > 0) { picked.Add(pool[0]); pool.RemoveAt(0); }
                while (picked.Count < want && pool.Count > 0)
                {
                    int k = rng.Range(0, pool.Count);
                    picked.Add(pool[k]);
                    pool.RemoveAt(k);
                }
            }

            var o = new List<int>();
            var n = new List<string>();
            for (int b = 0; b < picked.Count; b++)
            {
                var stages = Fight(cfg, picked[b], b >= 2);
                foreach (int i in stages)
                {
                    var st = cfg.stages[i];
                    o.Add(i);
                    n.Add($"{b + 1}-{(st.kind == LevelKind.Boss ? stages.Count : st.levelNumber)}");     // numbered by place in this run
                }
            }
            foreach (int i in ending) { o.Add(i); n.Add(cfg.stages[i].displayName); }
            order = o.ToArray();
            names = n.ToArray();
        }

        /// <summary>
        /// One area's stages as a run plays them: its levels, then one boss. An area with a harder boss
        /// (StageDef.lateBoss) fights that one when it comes third or later in the run ('late'), the other one when it
        /// comes first or second; an area with only one boss fights it wherever it comes. Its levels come first.
        /// </summary>
        public static List<int> Fight(GameConfig cfg, List<int> block, bool late)
        {
            var levels = new List<int>();
            int early = -1, lateOne = -1;
            foreach (int i in block)
            {
                var st = cfg.stages[i];
                if (st.kind != LevelKind.Boss) levels.Add(i);
                else if (st.lateBoss) { if (lateOne < 0) lateOne = i; }
                else if (early < 0) early = i;
            }
            int boss = late ? (lateOne >= 0 ? lateOne : early) : (early >= 0 ? early : lateOne);
            if (boss >= 0) levels.Add(boss);
            return levels;
        }
    }
}
