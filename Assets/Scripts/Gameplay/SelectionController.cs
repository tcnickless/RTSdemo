using System.Collections.Generic;

namespace Riverhold
{
    /// <summary>Holds the player's current selection. Units and buildings are never mixed.</summary>
    public class SelectionController
    {
        readonly GameManager gm;
        public readonly List<Unit> Units = new List<Unit>();
        public Building Building;
        public int Version;

        public SelectionController(GameManager gm)
        {
            this.gm = gm;
        }

        public void Clear(bool notify = true)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i] != null) Units[i].SetSelected(false);
            Units.Clear();
            if (Building != null)
            {
                Building.SetSelected(false);
                Building = null;
            }
            if (notify) Notify();
        }

        public int BuilderCount()
        {
            int n = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i] != null && Units[i].alive && Units[i].IsBuilder) n++;
            return n;
        }

        public bool HasBuilder { get { return BuilderCount() > 0; } }

        public List<Unit> AliveUnits()
        {
            var list = new List<Unit>();
            for (int i = 0; i < Units.Count; i++)
                if (Units[i] != null && Units[i].alive) list.Add(Units[i]);
            return list;
        }

        public List<Unit> AliveBuilders()
        {
            var list = new List<Unit>();
            for (int i = 0; i < Units.Count; i++)
                if (Units[i] != null && Units[i].alive && Units[i].IsBuilder) list.Add(Units[i]);
            return list;
        }

        public void SelectUnits(IEnumerable<Unit> incoming, bool additive)
        {
            var next = new List<Unit>();
            if (additive)
            {
                for (int i = 0; i < Units.Count; i++)
                {
                    var old = Units[i];
                    if (old != null && old.alive && old.team == Cfg.PlayerTeam && !next.Contains(old)) next.Add(old);
                }
            }
            if (incoming != null)
            {
                foreach (var u in incoming)
                {
                    if (u == null || !u.alive || u.team != Cfg.PlayerTeam) continue;
                    if (!next.Contains(u)) next.Add(u);
                }
            }

            for (int i = 0; i < Units.Count; i++)
                if (Units[i] != null) Units[i].SetSelected(false);
            if (Building != null)
            {
                Building.SetSelected(false);
                Building = null;
            }
            Units.Clear();
            for (int i = 0; i < next.Count; i++)
            {
                next[i].SetSelected(true);
                Units.Add(next[i]);
            }
            Notify();
        }

        public void SelectBuilding(Building b)
        {
            if (b == null || !b.alive || b.team != Cfg.PlayerTeam)
            {
                Clear();
                return;
            }
            for (int i = 0; i < Units.Count; i++)
                if (Units[i] != null) Units[i].SetSelected(false);
            Units.Clear();
            if (Building != null) Building.SetSelected(false);
            Building = b;
            Building.SetSelected(true);
            Notify();
        }

        public void ToggleUnit(Unit u)
        {
            if (u == null || !u.alive || u.team != Cfg.PlayerTeam) return;
            if (Building != null)
            {
                Building.SetSelected(false);
                Building = null;
            }
            if (Units.Contains(u))
            {
                u.SetSelected(false);
                Units.Remove(u);
            }
            else
            {
                Units.Add(u);
                u.SetSelected(true);
            }
            Notify();
        }

        public void ToggleBuilding(Building b)
        {
            if (b == null || !b.alive || b.team != Cfg.PlayerTeam) return;
            if (Building == b)
            {
                Clear();
                return;
            }
            SelectBuilding(b);
        }

        public void RemoveUnit(Unit u)
        {
            if (u == null) return;
            if (Units.Remove(u))
            {
                u.SetSelected(false);
                Notify();
            }
        }

        public void RemoveBuilding(Building b)
        {
            if (b == null) return;
            if (Building == b)
            {
                b.SetSelected(false);
                Building = null;
                Notify();
            }
        }

        void Notify()
        {
            Version++;
            if (gm != null && gm.ui != null) gm.ui.OnSelectionChanged();
        }
    }
}
