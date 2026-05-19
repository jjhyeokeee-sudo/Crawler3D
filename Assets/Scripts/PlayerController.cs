using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed   = 6f;
    public float gravity     = -20f;
    public float rotateSpeed = 12f;

    [Header("Dash")]
    public float dashSpeed    = 18f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 1.0f;

    public bool  IsDashing         { get; private set; }
    public float DashCooldownRatio => dashCooldownTimer > 0f ? dashCooldownTimer / dashCooldown : 0f;
    public float SpeedBoostTimer   { get; private set; }

    private CharacterController cc;
    private Vector3 vel;
    private Vector3 dashDir;
    private float   dashTimer;
    private float   dashCooldownTimer;
    private TrailRenderer dashTrail;
    private Vector3 knockbackVel;
    private float   ghostTimer;
    private float   footTimer;
    private GameObject speedAura;
    private MeshRenderer speedAuraMR;

    private float _baseMoveSpeed;
    private float _baseDashCooldown;

    void OnDestroy()
    {
        SkillTreeManager.OnTreeChanged -= RefreshTreeBonuses;
    }

    public void RefreshTreeBonuses()
    {
        var st = SkillTreeManager.Instance;
        if (st == null) return;

        moveSpeed    = _baseMoveSpeed    + st.GetTotalBonus(StatType.MoveSpeed);
        dashCooldown = Mathf.Max(0.2f, _baseDashCooldown + st.GetTotalBonus(StatType.DashCooldown));
    }

    public void ApplyKnockback(Vector3 dir, float force = 5f)
    {
        knockbackVel = new Vector3(dir.x, 0f, dir.z).normalized * force;
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        StartCoroutine(SpeedBoostCoroutine(multiplier, duration));
    }

    void SpawnDashGhost()
    {
        var ghost = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        ghost.name = "DashGhost";
        ghost.transform.SetPositionAndRotation(transform.position, transform.rotation);
        ghost.transform.localScale = new Vector3(0.65f, 0.9f, 0.65f);
        var ghostCol = ghost.GetComponent<Collider>(); ghostCol.enabled = false; Destroy(ghostCol);

        var mr  = ghost.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.3f, 0.85f, 1f, 0.45f));
        mr.SetPropertyBlock(mpb);
        StartCoroutine(FadeGhost(ghost, mr));
    }

    System.Collections.IEnumerator FadeGhost(GameObject ghost, MeshRenderer mr)
    {
        var mpb     = new MaterialPropertyBlock();
        float elapsed  = 0f;
        const float dur = 0.18f;
        while (elapsed < dur && ghost != null)
        {
            float t = elapsed / dur;
            mpb.SetColor("_BaseColor", new Color(0.3f, 0.85f, 1f, (1f - t) * 0.45f));
            if (mr != null) mr.SetPropertyBlock(mpb);
            ghost.transform.localScale = Vector3.Lerp(new Vector3(0.65f, 0.9f, 0.65f), Vector3.one * 0.2f, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (ghost != null) Destroy(ghost);
    }

    void SpawnFootDust()
    {
        for (int i = 0; i < 2; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "FootDust";
            go.transform.position   = transform.position + Random.insideUnitSphere * 0.2f;
            go.transform.localScale = Vector3.one * Random.Range(0.08f, 0.14f);
            var col = go.GetComponent<Collider>(); col.enabled = false; Destroy(col);

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.6f, 0.55f, 0.45f, 0.6f));
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity  = false;
            rb.linearDamping        = 8f;
            Vector3 puff   = new Vector3(Random.Range(-1f, 1f), Random.Range(0.5f, 1.5f), Random.Range(-1f, 1f));
            rb.AddForce(puff, ForceMode.Impulse);
            Destroy(go, 0.35f);
        }
    }

    System.Collections.IEnumerator SpeedBoostCoroutine(float multiplier, float duration)
    {
        float treeBonus = SkillTreeManager.Instance?.GetTotalBonus(StatType.MoveSpeed) ?? 0f;
        moveSpeed = (_baseMoveSpeed + treeBonus) * multiplier;
        FloatingText.Spawn($"SPEED +{Mathf.RoundToInt((multiplier - 1f) * 100f)}%",
                           transform.position + Vector3.up * 2f, new Color(1f, 0.6f, 0.1f), 52f);
        SpeedBoostTimer = duration;
        while (SpeedBoostTimer > 0f)
        {
            SpeedBoostTimer -= Time.deltaTime;
            yield return null;
        }
        SpeedBoostTimer = 0f;
        RefreshTreeBonuses();
    }

    void Start()
    {
        cc               = GetComponent<CharacterController>();
        _baseMoveSpeed   = moveSpeed;
        _baseDashCooldown= dashCooldown;
        SkillTreeManager.OnTreeChanged += RefreshTreeBonuses;
        RefreshTreeBonuses();

        var trGO = new GameObject("DashTrail");
        trGO.transform.SetParent(transform, false);
        dashTrail = trGO.AddComponent<TrailRenderer>();
        dashTrail.time        = 0.18f;
        dashTrail.startWidth  = 0.45f;
        dashTrail.endWidth    = 0f;
        dashTrail.material    = new Material(Shader.Find("Sprites/Default"));
        dashTrail.startColor  = new Color(0.35f, 0.85f, 1f, 0.75f);
        dashTrail.endColor    = new Color(0.35f, 0.85f, 1f, 0f);
        dashTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        dashTrail.emitting    = false;

        // Speed boost ground ring
        speedAura = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        speedAura.name = "SpeedAura";
        speedAura.transform.SetParent(transform, false);
        speedAura.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        speedAura.transform.localScale    = new Vector3(1.5f, 0.02f, 1.5f);
        Destroy(speedAura.GetComponent<Collider>());
        speedAuraMR = speedAura.GetComponent<MeshRenderer>();
        speedAura.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

        float h = 0f, v = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  h = -1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h =  1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  v = -1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    v =  1f;

        // Dash 시작
        if (kb.leftShiftKey.wasPressedThisFrame && !IsDashing && dashCooldownTimer <= 0f)
        {
            Vector3 inputDir = new Vector3(h, 0f, v).normalized;
            dashDir           = inputDir.magnitude > 0.1f ? inputDir : transform.forward;
            IsDashing         = true;
            dashTimer         = dashDuration;
            dashCooldownTimer = dashCooldown;
            if (dashTrail != null) dashTrail.emitting = true;
        }

        if (IsDashing)
        {
            dashTimer -= Time.deltaTime;
            cc.Move(dashDir * dashSpeed * Time.deltaTime);

            ghostTimer -= Time.deltaTime;
            if (ghostTimer <= 0f)
            {
                ghostTimer = 0.05f;
                SpawnDashGhost();
            }

            if (dashTimer <= 0f)
            {
                IsDashing = false;
                if (dashTrail != null) dashTrail.emitting = false;
            }
        }
        else
        {
            if (knockbackVel.magnitude > 0.15f)
            {
                cc.Move(knockbackVel * Time.deltaTime);
                knockbackVel = Vector3.Lerp(knockbackVel, Vector3.zero, Time.deltaTime * 10f);
            }
            else
            {
                knockbackVel = Vector3.zero;
                Vector3 dir = new Vector3(h, 0f, v).normalized;
                if (dir.magnitude > 0.1f)
                {
                    cc.Move(dir * moveSpeed * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        Quaternion.LookRotation(dir),
                        rotateSpeed * Time.deltaTime);

                    footTimer -= Time.deltaTime;
                    if (footTimer <= 0f)
                    {
                        footTimer = 0.22f;
                        SpawnFootDust();
                    }
                }
            }
        }

        if (cc.isGrounded && vel.y < 0f) vel.y = -2f;
        vel.y += gravity * Time.deltaTime;
        cc.Move(vel * Time.deltaTime);

        // Speed boost aura
        if (speedAura != null && speedAuraMR != null)
        {
            bool boosted = SpeedBoostTimer > 0f;
            speedAura.SetActive(boosted);
            if (boosted)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(1f, 0.75f, 0.1f, pulse * 0.7f));
                speedAuraMR.SetPropertyBlock(mpb);
            }
        }
    }
}
