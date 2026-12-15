using UnityEngine;

namespace Riverhold
{
    /// <summary>Tiny procedural debris/spark particle used for hits, completions and collapses.</summary>
    public class FxParticle : MonoBehaviour
    {
        Vector3 velocity;
        float gravity;
        float life;
        float maxLife;
        float spin;
        float startScale;

        public void Init(Vector3 vel, float gravityValue, float lifetime, float scale, float spinSpeed)
        {
            velocity = vel;
            gravity = gravityValue;
            life = lifetime;
            maxLife = lifetime;
            startScale = scale;
            spin = spinSpeed;
        }

        void Update()
        {
            if (GameManager.I == null || GameManager.I.phase != Phase.Battle) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            velocity.y -= gravity * dt;
            transform.position += velocity * dt;
            float gy = MapData.GroundY(transform.position.x, transform.position.z) + 0.05f;
            if (transform.position.y < gy)
            {
                transform.position = new Vector3(transform.position.x, gy, transform.position.z);
                velocity = new Vector3(velocity.x * 0.5f, -velocity.y * 0.25f, velocity.z * 0.5f);
            }
            transform.Rotate(spin * 57f * dt, spin * 31f * dt, spin * 19f * dt, Space.Self);
            life -= dt;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float t = Mathf.Clamp01(life / maxLife);
            transform.localScale = Vector3.one * (startScale * Mathf.SmoothStep(0.2f, 1f, t));
        }
    }
}
