using UnityEngine;

// Turns the character to face where it walks and fires bullets with Space.
// Bullets go the way the character faces (8 directions: hold two keys for diagonals)
// and bounce off walls, so you can shoot around corners.
public class PlayerShooter : MonoBehaviour
{
    public GameObject bulletPrefab;
    public float cooldown = 0.3f;
    public Transform visual;

    Vector3 facing = Vector3.forward;
    float nextShot;

    void Start()
    {
        if (visual == null) visual = transform.Find("Cube");
    }

    void Update()
    {
        Vector3 move = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) move.z += 1f;
        if (Input.GetKey(KeyCode.S)) move.z -= 1f;
        if (Input.GetKey(KeyCode.A)) move.x -= 1f;
        if (Input.GetKey(KeyCode.D)) move.x += 1f;
        if (move.sqrMagnitude > 0.01f) facing = move.normalized;

        if (visual != null)
        {
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(facing, Vector3.up), 15f * Time.deltaTime);
            // little hop while walking
            float hop = move.sqrMagnitude > 0.01f ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.12f : 0f;
            visual.localPosition = new Vector3(0f, hop, 0f);
        }

        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= nextShot && bulletPrefab != null)
        {
            nextShot = Time.time + cooldown;
            var b = Instantiate(bulletPrefab, transform.position + facing * 0.75f, Quaternion.identity);
            var bullet = b.GetComponent<Bullet>();
            if (bullet != null) bullet.Launch(facing);
        }
    }
}
