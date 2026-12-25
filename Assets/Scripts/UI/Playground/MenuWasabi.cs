using UnityEngine;

/// <summary>
/// Menüdeki Wasabi (ikincil karakter): arka planda küçük zıplamalarla dolaşır, durunca karidese ya da kameraya bakar.
/// Yalnız modeli kullanır; oynanıştaki yapay zekâ, hasar ve yol bulma yoktur. Kinematiktir, Temari'leri hafifçe iter.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class MenuWasabi : MonoBehaviour
{
    [SerializeField] MenuPlayground playground;
    [SerializeField] Transform visual;
    [Tooltip("Durunca izlediği karakter (karides).")]
    [SerializeField] Transform watch;

    MenuPlaygroundSettings s;
    Rigidbody rb;
    Vector3 target, restPosition, restScale;
    Quaternion facing;
    float pause, hopPhase, moving;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (playground == null || visual == null)
        {
            Debug.LogError("MenuWasabi: Playground ya da Visual alanı boş.", this);
            enabled = false;
            return;
        }
        s = playground.Settings;
        restPosition = visual.localPosition;
        restScale = visual.localScale;
        target = transform.position;
        facing = transform.rotation;
        pause = 1f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 to = target - transform.position;
        to.y = 0f;
        bool walk = pause <= 0f && to.magnitude > 0.08f;
        if (!walk)
        {
            pause -= dt;
            if (pause <= 0f && to.magnitude <= 0.08f)
            {
                Vector4 a = s.wasabiArea;
                target = playground.transform.TransformPoint(new Vector3(a.x + Random.Range(-a.z, a.z), 0f, a.y + Random.Range(-a.w, a.w)));
                target.y = transform.position.y;
            }
        }
        else
        {
            rb.MovePosition(transform.position + to.normalized * Mathf.Min(s.wasabiSpeed * dt, to.magnitude));
            if (to.magnitude <= 0.12f) { target = transform.position; pause = Random.Range(s.wasabiPause.x, s.wasabiPause.y); }
        }

        Vector3 look = walk ? to : (watch != null ? watch.position : playground.View.transform.position) - transform.position;
        // Dururken yüzü kameradan tamamen dönmesin.
        if (!walk) look = look.normalized + (playground.View.transform.position - transform.position).normalized * 1.2f;
        look.y = 0f;
        if (look.sqrMagnitude > 1e-4f)
        {
            // Rigidbody üzerinden: transform'a yazmak aynı adımdaki MovePosition'ı iptal eder.
            facing = Quaternion.RotateTowards(facing, Quaternion.LookRotation(look), 220f * dt);
            rb.MoveRotation(facing);
        }

        moving = Mathf.MoveTowards(moving, walk ? 1f : 0.12f, dt * 4f);
        hopPhase += dt * s.wasabiHopsPerSecond * Mathf.PI;
        float hop = Mathf.Abs(Mathf.Sin(hopPhase));
        float sy = 1f + s.wasabiSquash * moving * (hop - 0.5f) * 2f, sxz = 1f / Mathf.Sqrt(sy);
        visual.localPosition = restPosition + Vector3.up * (s.wasabiHopHeight * hop * moving);
        visual.localScale = Vector3.Scale(restScale, new Vector3(sxz, sy, sxz));
    }
}
