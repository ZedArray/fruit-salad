using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Fruit : MonoBehaviour, IDamageable
{
    public float moveSpeed = 10f;
    private FruitInput input;

    //0:topright 1:bottomleft
    [SerializeField]
    private Transform[] boundaries;

    [SerializeField]
    private Transform shadow;
    private Vector3 shadowOffset;

    [SerializeField]
    private GameObject warning;

    [SerializeField]
    private Vector2 padding;

    private Vector3 LastPos = Vector2.zero;

    [SerializeField]
    private float rotationThresholdMagnitude;

    [SerializeField]
    private float angularSpeedFactor;

    // world units between fruit and a new tap before it plays the woosh
    [SerializeField]
    private float wooshDistance = 3f;

    [SerializeField]
    private TextMeshProUGUI coinCounter;

    [SerializeField]
    private scoreCounter sc;

    [SerializeField]
    private Combo combo;

    [SerializeField]
    private NearMiss nearMiss;

    // slightly bigger trigger than the fruit; solid (non-trigger) colliders can't get inside it
    [SerializeField]
    private Collider2D blocker;
    private readonly List<Collider2D> blocking = new List<Collider2D>();
    private ContactFilter2D solidOnly = new ContactFilter2D { useTriggers = false };

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private int coinCaught;
    public static Fruit instance;
    public static bool dead = false;
    public static float idle;
    public static bool hit = false;

    [SerializeField]
    private bool godMode = false;

    // static, so reset before any Start (StageManager checks it) reads last run's value
    void Awake() => dead = false;

    void Start()
    {
        instance = this;
        input = GetComponent<FruitInput>();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        shadowOffset = shadow.position - this.transform.position;
        idle = 0f;
        coinCaught = 0;
        sr = GetComponent<SpriteRenderer>();
#if !UNITY_EDITOR
        godMode = false;
#endif
    }

    void Update()
    {
        if (dead || Time.timeScale == 0f)
        {
            return;
        }
        input.Read();
        Vector3 worldPos = input.Target;
        if (input.PressedThisFrame && Vector2.Distance(transform.position, worldPos) >= wooshDistance && SFXManager.instance != null)
            SFXManager.instance.PlaySound("Woosh");
        sr.size = input.Held ? new Vector2(1.2f, 1.2f) : new Vector2(1f, 1f);

        if (Mathf.Abs(Vector3.Distance(LastPos, worldPos)) >= rotationThresholdMagnitude)
        {
            rb.AddTorque(
                (angularSpeedFactor * Vector3.Magnitude(worldPos - LastPos)),
                ForceMode2D.Impulse
            );
        }

        // smoothly move fruit to cursor
        transform.position = Vector3.Lerp(transform.position, worldPos, moveSpeed * Time.deltaTime);
        transform.position = new Vector2(
            Mathf.Clamp(
                transform.position.x,
                boundaries[1].position.x + padding.x,
                boundaries[0].position.x - padding.x
            ),
            Mathf.Clamp(
                transform.position.y,
                boundaries[1].position.y + padding.y,
                boundaries[0].position.y - padding.y
            )
        );

        // fake collisions: push the fruit back out of any solid collider its blocker trigger overlaps
        Physics2D.SyncTransforms();
        blocker.Overlap(solidOnly, blocking);
        foreach (Collider2D other in blocking)
        {
            if (other.attachedRigidbody == rb) continue;
            ColliderDistance2D d = blocker.Distance(other);
            if (d.isOverlapped) transform.position += (Vector3)(d.pointB - d.pointA);
        }

        anim.SetFloat(
            "velocity",
            (
                (Mathf.Approximately(Vector3.Distance(LastPos, worldPos), 0))
                    ? 0f
                    : ((Vector3.Distance(LastPos, worldPos) < 0) ? -1f : 1f)
            )
        );

        if ((Mathf.Approximately(Vector3.Distance(LastPos, worldPos), 0)))
        {
            idle += Time.deltaTime;
        }
        else
        {
            idle = 0f;
        }

        bool idleWarning = AntiIdleUtensilSpawner.instance.doStage && !AntiIdleUtensilSpawner.disabled && idle >= AntiIdleUtensilSpawner.instance.maxIdleTime;
        // only on the frame the warning appears, not every idle frame
        if (idleWarning && !warning.activeSelf && SFXManager.instance != null) SFXManager.instance.PlaySound("IdleWarning");
        warning.SetActive(idleWarning);
        shadow.position = transform.position + shadowOffset;
        LastPos = worldPos;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Coin") && !dead)
        {
            Destroy(collision.gameObject);
            if (SFXManager.instance != null) SFXManager.instance.PlaySound("CoinPickup");
            coinCaught += 1;
            coinCounter.text = coinCaught.ToString();
            sc.TryAddScore();
        }
        if (collision.CompareTag("SafeZone"))
        {
            godMode = true;
        }
    }

    public void TakeDamage(int damage)
    {
        if (godMode || dead) return;
        hit = true;
        if (combo.abilityActive)
        {
            combo.resetCombo();
        }
        else
        {
            kill();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Slash"))
        {
            hit = false;
        }
        if (collision.CompareTag("SafeZone"))
        {
            godMode = false;
        }
    }

    private void dieAnim()
    {
        CameraShake.shake(0.3f);
        SFXManager.instance.PlaySound("Death");
        anim.SetTrigger("Die");
    }

    public void kill()
    {
        if (!godMode && !dead)
        {
            dead = true;
            dieAnim();
        }
    }

    public void animEnd()
    {
        sc.gameOver();
        Destroy(shadow.gameObject, 0.09f);
        Destroy(gameObject, 0.1f);
    }

    public int getCoinCaught()
    {
        return coinCaught;
    }

    private void OnDestroy()
    {
        //TODO: Switch with correct end scene
        //TransitionManager.instance.startTransition(0);
        return;
    }
}
