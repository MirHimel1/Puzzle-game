using UnityEngine;

// A glowing bullet that flies straight, bounces off walls and stuns Hunters.
public class Bullet : MonoBehaviour
{
    public float speed = 14f;
    public int bounces = 2;
    public float lifeTime = 3f;
    public float radius = 0.15f;

    Vector3 direction = Vector3.forward;

    public void Launch(Vector3 dir)
    {
        dir.y = 0f;
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
    }

    void Update()
    {
        lifeTime -= Time.deltaTime;
        if (lifeTime <= 0f) { Destroy(gameObject); return; }

        float remaining = speed * Time.deltaTime;
        int guard = 0;
        while (remaining > 0f && guard++ < 6)
        {
            RaycastHit hit;
            if (Physics.SphereCast(transform.position, radius, direction, out hit, remaining, ~0, QueryTriggerInteraction.Collide))
            {
                var hunter = hit.collider.GetComponentInParent<Hunter>();
                if (hunter != null)
                {
                    hunter.Hit();
                    Destroy(gameObject);
                    return;
                }

                // fly through triggers (neon, spikes, saw blades, goal) and the player
                if (hit.collider.isTrigger || hit.collider.CompareTag("Player"))
                {
                    float skip = hit.distance + 0.05f;
                    transform.position += direction * skip;
                    remaining -= skip;
                    continue;
                }

                // solid wall: bounce or disappear
                if (bounces <= 0) { Destroy(gameObject); return; }
                bounces--;
                transform.position += direction * hit.distance;
                Vector3 n = hit.normal; n.y = 0f;
                if (n.sqrMagnitude < 0.0001f) n = -direction;
                direction = Vector3.Reflect(direction, n.normalized);
                direction.y = 0f;
                direction.Normalize();
                transform.position += n.normalized * 0.02f;
                remaining -= hit.distance;
            }
            else
            {
                transform.position += direction * remaining;
                remaining = 0f;
            }
        }
    }
}
