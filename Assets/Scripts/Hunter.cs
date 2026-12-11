using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A creature that hunts the player through the maze.
// Touching it restarts the level. Shoot it (Space) to stun it; enough hits knock it out for a while.
[RequireComponent(typeof(Collider))]
public class Hunter : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 2.2f;
    public float startDelay = 2f;

    [Header("Health")]
    public int maxHealth = 3;
    public float stunTime = 0.6f;
    public float respawnTime = 8f;

    MazeGrid grid;
    Transform player;
    Transform model;
    Vector3 spawnPoint;
    Vector3 modelBaseScale;
    int health;
    float stunnedUntil;
    bool knockedOut;
    Collider col;
    Renderer[] renderers;
    MaterialPropertyBlock block;

    void Start()
    {
        grid = FindAnyObjectByType<MazeGrid>();
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        model = transform.Find("Model");
        if (model != null) modelBaseScale = model.localScale;
        spawnPoint = transform.position;
        health = maxHealth;
        col = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void Update()
    {
        if (knockedOut || player == null) return;

        // idle wobble
        if (model != null)
        {
            float t = Time.time * 8f;
            model.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t)) * 0.12f, 0f);
        }

        if (Time.timeSinceLevelLoad < startDelay || Time.time < stunnedUntil) return;

        Vector3 target = grid != null ? grid.NextStep(transform.position, player.position)
                                      : new Vector3(player.position.x, transform.position.y, player.position.z);
        Vector3 to = target - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.0001f)
        {
            Vector3 step = to.normalized * speed * Time.deltaTime;
            if (step.sqrMagnitude > to.sqrMagnitude) step = to;
            transform.position += step;
            Quaternion look = Quaternion.LookRotation(to.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (knockedOut) return;
        if (other.CompareTag("Player"))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Hit()
    {
        if (knockedOut) return;
        health--;
        stunnedUntil = Time.time + stunTime;
        StopCoroutine("Flash");
        StartCoroutine("Flash");
        if (health <= 0) StartCoroutine(KnockOut());
    }

    IEnumerator Flash()
    {
        SetTint(new Color(1f, 0.4f, 0.4f));
        if (model != null) model.localScale = modelBaseScale * 1.25f;
        yield return new WaitForSeconds(0.12f);
        SetTint(Color.white);
        if (model != null) model.localScale = modelBaseScale;
    }

    IEnumerator KnockOut()
    {
        knockedOut = true;
        col.enabled = false;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            if (model != null) model.localScale = modelBaseScale * Mathf.Lerp(1f, 0f, t / 0.35f);
            yield return null;
        }
        if (model != null) model.gameObject.SetActive(false);

        yield return new WaitForSeconds(respawnTime);

        transform.position = spawnPoint;
        health = maxHealth;
        if (model != null)
        {
            model.gameObject.SetActive(true);
            model.localScale = modelBaseScale;
        }
        stunnedUntil = Time.time + 1f;
        col.enabled = true;
        knockedOut = false;
    }

    void SetTint(Color c)
    {
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }
    }
}
