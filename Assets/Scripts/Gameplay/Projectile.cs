using UnityEngine;

namespace Riverhold
{
    /// <summary>Homing arrow or tower bolt. Damage is applied on impact.</summary>
    public class Projectile : MonoBehaviour
    {
        int team;
        float damage;
        Unit targetUnit;
        Building targetBuilding;
        Color color;
        float speed = 24f;
        float life = 2.4f;

        public void Init(Vector3 start, Unit targetUnit, Building targetBuilding, float damageValue, int fromTeam, bool bolt = false)
        {
            this.targetUnit = targetUnit;
            this.targetBuilding = targetBuilding;
            damage = damageValue;
            team = fromTeam;
            color = Cfg.TeamColor(team);
            transform.position = start;

            if (bolt)
            {
                speed = 30f;
                life = 3f;
                var matBolt = Prims.Mat(Cfg.Shade(color, 1.35f), 0.5f, 0f);
                var matCore = Prims.Mat("#FFF0B0", 0.55f, 0f);
                Prims.AddSphere(transform, "Bolt", Vector3.zero, 0.3f, matBolt);
                Prims.AddSphere(transform, "Core", Vector3.zero, 0.16f, matCore);
                Prims.AddCyl(transform, "Trail", new Vector3(0f, 0f, -0.42f), 0.045f, 0.7f, matBolt, new Vector3(90f, 0f, 0f));
            }
            else
            {
                var matWood = Prims.Mat("#8A5A2B", 0.1f, 0f);
                var matTip = Prims.Mat("#D7DCE3", 0.5f, 0.3f);
                var matTeam = Prims.Mat(Cfg.Shade(color, 1.15f), 0.2f, 0f);
                Prims.AddCyl(transform, "Shaft", Vector3.zero, 0.028f, 0.82f, matWood, new Vector3(90f, 0f, 0f));
                Prims.AddCube(transform, "Tip", new Vector3(0f, 0f, 0.45f), new Vector3(0.09f, 0.09f, 0.16f), matTip, new Vector3(0f, 0f, 45f));
                Prims.AddCube(transform, "FletchA", new Vector3(0f, 0.045f, -0.36f), new Vector3(0.02f, 0.14f, 0.2f), matTeam);
                Prims.AddCube(transform, "FletchB", new Vector3(0f, 0f, -0.36f), new Vector3(0.14f, 0.02f, 0.2f), matTeam);
            }
            Vector3 dir = TargetPoint() - start;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        Vector3 TargetPoint()
        {
            if (targetUnit != null && targetUnit.alive)
                return targetUnit.transform.position + Vector3.up * 0.95f;
            if (targetBuilding != null && targetBuilding.alive)
                return targetBuilding.transform.position + Vector3.up * 1.25f;
            return transform.position;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.phase != Phase.Battle) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool unitGone = targetUnit == null || !targetUnit.alive;
            bool buildingGone = targetBuilding == null || !targetBuilding.alive;
            if ((targetUnit == null && targetBuilding == null) || unitGone && buildingGone)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 tp = TargetPoint();
            Vector3 delta = tp - transform.position;
            float dist = delta.magnitude;
            float step = speed * dt;
            if (dist <= step + 0.2f)
            {
                if (!unitGone) targetUnit.TakeDamage(damage, team);
                else if (!buildingGone) targetBuilding.TakeDamage(damage, team);
                Fx.Hit(tp, color, 2);
                Destroy(gameObject);
                return;
            }
            Vector3 dir = delta / dist;
            transform.position += dir * step;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            life -= dt;
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
