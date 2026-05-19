using UnityEngine;
using UnityEditor;

public static class MutantHitboxSetup
{
    [MenuItem("Tools/Setup Mutant Hitbox")]
    static void Setup()
    {
        const string prefabPath = "Assets/Prefabs/Mutant.prefab";

        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefabAsset == null)
        {
            Debug.LogError("[MutantHitboxSetup] Mutant.prefab not found at " + prefabPath);
            return;
        }

        using var scope = new PrefabUtility.EditPrefabContentsScope(prefabPath);
        var root = scope.prefabContentsRoot;

        var rightHand = FindDeep(root.transform, "RightHand");
        if (rightHand == null)
        {
            // mixamorig 접두사로도 탐색
            rightHand = FindDeepContains(root.transform, "RightHand");
        }
        if (rightHand == null)
        {
            Debug.LogError("[MutantHitboxSetup] 'RightHand' bone not found.");
            return;
        }

        // Kinematic Rigidbody — 애니메이션 뼈에 트리거 이벤트가 발생하려면 필수
        var rb = rightHand.GetComponent<Rigidbody>();
        if (rb == null) rb = rightHand.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic    = true;
        rb.useGravity     = false;
        rb.interpolation  = RigidbodyInterpolation.None;

        // SphereCollider
        var col = rightHand.GetComponent<SphereCollider>();
        if (col == null) col = rightHand.gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius    = 0.3f;
        col.center    = Vector3.zero;

        // EnemyHitbox
        if (rightHand.GetComponent<EnemyHitbox>() == null)
            rightHand.gameObject.AddComponent<EnemyHitbox>();

        Debug.Log($"[MutantHitboxSetup] Done on '{rightHand.name}' — Kinematic Rigidbody + SphereCollider(r=0.3, trigger) + EnemyHitbox.");
    }

    [MenuItem("Tools/Fix Attack Animation Events")]
    static void FixAnimEvents()
    {
        const string fbxPath = "Assets/Delete/Animation/mutant swiping.fbx";

        // 실제 클립 길이 확인
        float clipLen = 0f;
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is AnimationClip c && !c.name.Contains("__preview__"))
            { clipLen = c.length; break; }
        }
        if (clipLen <= 0f) { Debug.LogError("[FixAnimEvents] Clip not found."); return; }
        Debug.Log($"[FixAnimEvents] Clip length = {clipLen:F3}s");

        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) { Debug.LogError("[FixAnimEvents] ModelImporter not found."); return; }

        // EnableHitbox = 40% 지점 (팔 내려오기 시작)
        // DisableHitbox = 75% 지점 (스윙 완료)
        float enableTime  = clipLen * 0.40f;
        float disableTime = clipLen * 0.75f;

        var clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;

        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].events = new[]
            {
                new AnimationEvent { time = enableTime,  functionName = "EnableHitbox" },
                new AnimationEvent { time = disableTime, functionName = "DisableHitbox" }
            };
            Debug.Log($"[FixAnimEvents] '{clips[i].name}': EnableHitbox={enableTime:F3}s  DisableHitbox={disableTime:F3}s");
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        Debug.Log("[FixAnimEvents] Saved and reimported.");
    }

    [MenuItem("Tools/Check Mutant Attack Clip")]
    static void CheckClip()
    {
        const string clipPath = "Assets/Delete/Animation/mutant swiping.fbx";
        var clips = AssetDatabase.LoadAllAssetsAtPath(clipPath);
        foreach (var obj in clips)
        {
            if (obj is AnimationClip clip && !clip.name.Contains("__preview__"))
            {
                Debug.Log($"[ClipInfo] '{clip.name}'  length={clip.length:F3}s  frameRate={clip.frameRate}  events={clip.events.Length}");
                foreach (var ev in clip.events)
                    Debug.Log($"  event '{ev.functionName}' at {ev.time:F3}s");
            }
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform child in t)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    static Transform FindDeepContains(Transform t, string name)
    {
        if (t.name.Contains(name)) return t;
        foreach (Transform child in t)
        {
            var found = FindDeepContains(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
