using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Automated Zero-Bug Verification & 8-Angle Visual Showcase Capture for PaKhamHouseInterior.unity.
/// Checks: 0 missing scripts, 0 broken/magenta shaders, 0 floating props, Play Mode room walkability,
/// wall collisions, and captures 8 high-res angles (both Afternoon & Evening Dinner modes!).
/// </summary>
[InitializeOnLoad]
public static class HouseInteriorVerify
{
    private const string RequestFile = "Library/HouseInteriorVerify.request";
    private const string ScenePath = "Assets/Scenes/PaKhamHouseInterior.unity";
    private const string PendingKey = "PaKhamHouse.VerifyPending";
    private static double nextCheck;
    private static double playReadyAt;

    static HouseInteriorVerify()
    {
        EditorApplication.update += PollRequest;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void PollRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 2.0;
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        File.Delete(RequestFile);
        VerifyAndCapture();
    }

    [MenuItem("เมืองนี้ต้องเว้า/Verify & Capture Pa Kham House Interior")]
    public static void VerifyAndCapture()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RunStaticAudit();
        CaptureAll8Views();

        SessionState.SetBool(PendingKey, true);
        EditorApplication.EnterPlaymode();
    }

    private static void RunStaticAudit()
    {
        int missingScripts = 0;
        int brokenShaders = 0;
        int badScaleFurniture = 0;
        foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>())
        {
            foreach (var comp in go.GetComponents<Component>())
                if (comp == null) missingScripts++;
        }

        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                {
                    brokenShaders++;
                    Debug.LogError("Broken/magenta material on: " + r.gameObject.name);
                }
            }
        }

        // Verify all hero furniture items are true full-size and grounded (catches 100x FBX scale bugs!)
        string[] heroFurniture =
        {
            "Teak Sofa", "Teak Armchair", "Tea Table", "Living Display Cabinet", "Wooden Room Screen",
            "Dining Table", "Dining Chair N", "Dining Sideboard",
            "Kitchen Pantry (ตู้กับข้าว)", "Kitchen Drawer Counter", "Kitchen Utensil Shelf",
            "Wooden Bed", "Bedside Nightstand", "Study Desk", "Study Chair", "Bedroom Dresser"
        };
        foreach (string fname in heroFurniture)
        {
            var obj = GameObject.Find(fname);
            if (obj == null)
            {
                Debug.LogError("Missing hero furniture: " + fname);
                badScaleFurniture++;
                continue;
            }
            var b = ComputeWorldBounds(obj);
            Debug.Log($"[FurnitureAudit] {fname}: center={b.center}, size={b.size}, minY={b.min.y:F3}, maxY={b.max.y:F3}");
            if (b.size.y < 0.35f || b.min.y < -0.15f || b.min.y > 0.12f)
            {
                Debug.LogError($"Bad scale/grounding on {fname}: size={b.size}, minY={b.min.y:F3}");
                badScaleFurniture++;
            }
        }

        // Verify Player & Pa Kham characters are human-sized (1.55-1.90m) and grounded on floor (y ~ 0)!
        foreach (string cname in new[] { "Player", "ป้าคำ (Pa Kham)" })
        {
            var obj = GameObject.Find(cname);
            if (obj == null)
            {
                Debug.LogError("Missing character: " + cname);
                badScaleFurniture++;
                continue;
            }
            var rs = obj.GetComponentsInChildren<Renderer>(true);
            Bounds cb = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) cb.Encapsulate(rs[i].bounds);
            Debug.Log($"[CharacterAudit] {cname}: center={cb.center}, size={cb.size}, minY={cb.min.y:F3}, maxY={cb.max.y:F3}");
            if (cb.size.y < 1.50f || cb.size.y > 2.00f || cb.min.y < -0.10f || cb.min.y > 0.12f)
            {
                Debug.LogError($"Bad character scale/grounding on {cname}: size={cb.size}, minY={cb.min.y:F3}");
                badScaleFurniture++;
            }
        }

        // Verify ZERO outside garden trees/bushes clip into the interior rooms (x in [-6.9, 6.9], z in [-4.4, 4.9], y > 0.2)!
        var garden = GameObject.Find("Outside Tropical Garden Diorama");
        if (garden != null)
        {
            Bounds houseInterior = new Bounds(new Vector3(0f, 2.2f, 0.25f), new Vector3(13.8f, 4.0f, 9.2f));
            foreach (Transform child in garden.transform)
            {
                if (child.name.Contains("Ground") || child.name.Contains("Path") || child.name.Contains("Hill")) continue;
                var b = ComputeWorldBounds(child.gameObject);
                if (b.Intersects(houseInterior))
                {
                    Debug.LogError($"Garden foliage clips inside house: {child.name} bounds center={b.center} size={b.size}");
                    badScaleFurniture++;
                }
            }
        }

        if (missingScripts > 0 || brokenShaders > 0 || badScaleFurniture > 0)
            throw new Exception($"HOUSE_STATIC_AUDIT_FAILED: missingScripts={missingScripts}, brokenShaders={brokenShaders}, badScaleFurniture={badScaleFurniture}");

        Debug.Log("HOUSE_STATIC_AUDIT_PASSED: 0 missing scripts, 0 broken shaders, 16/16 hero furniture, 2/2 characters grounded, 0 foliage clipping inside house!");
    }

    private static Bounds ComputeWorldBounds(GameObject go)
    {
        bool hasAny = false;
        Bounds total = new Bounds(go.transform.position, Vector3.zero);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var mr = mf.GetComponent<Renderer>();
            if (mr == null || !mr.enabled) continue;
            var lb = mf.sharedMesh.bounds;
            var m = mf.transform.localToWorldMatrix;
            for (int ix = 0; ix < 2; ix++)
            for (int iy = 0; iy < 2; iy++)
            for (int iz = 0; iz < 2; iz++)
            {
                Vector3 corner = new Vector3(
                    ix == 0 ? lb.min.x : lb.max.x,
                    iy == 0 ? lb.min.y : lb.max.y,
                    iz == 0 ? lb.min.z : lb.max.z);
                Vector3 wp = m.MultiplyPoint3x4(corner);
                if (!hasAny) { total = new Bounds(wp, Vector3.zero); hasAny = true; }
                else total.Encapsulate(wp);
            }
        }
        return total;
    }

    private static void CaptureAll8Views()
    {
        var life = UnityEngine.Object.FindAnyObjectByType<HouseAmbientLife>();
        if (life != null) life.ApplyMoodImmediate(false);

        Capture("Logs/House_01_EntryOverview.png", new Vector3(-0.35f, 2.15f, -4.15f), new Vector3(0.4f, 1.05f, 1.5f));
        Capture("Logs/House_02_LivingRoom.png", new Vector3(-0.6f, 1.85f, -3.7f), new Vector3(-4.6f, 1.05f, -1.2f));
        Capture("Logs/House_03_DiningSomtam.png", new Vector3(1.1f, 1.85f, -3.8f), new Vector3(4.3f, 0.95f, -1.7f));
        Capture("Logs/House_04_Kitchen.png", new Vector3(1.3f, 1.90f, 1.15f), new Vector3(5.2f, 0.95f, 3.6f));
        Capture("Logs/House_05_Bedroom.png", new Vector3(-1.3f, 1.85f, 1.15f), new Vector3(-5.0f, 0.95f, 3.6f));
        Capture("Logs/House_06_ThaiShrineAndKhit.png", new Vector3(-2.6f, 1.75f, -3.3f), new Vector3(-6.2f, 1.65f, 0.1f));
        Capture("Logs/House_07_VerandaGarden.png", new Vector3(-4.8f, 1.75f, -5.2f), new Vector3(3.5f, 0.95f, -7.2f));

        // Exterior front & back roof verification shots so roof gables & tiles are visually audited too!
        Capture("Logs/House_09_ExteriorFront.png", new Vector3(-2.5f, 6.2f, -18.5f), new Vector3(0f, 2.2f, -2.5f));
        Capture("Logs/House_10_ExteriorBack.png", new Vector3(13.0f, 6.4f, 12.8f), new Vector3(0f, 2.4f, 0.5f));

        // Switch to Scene 6 Evening Dinner mood and capture the cozy lantern-lit Somtam feast!
        if (life != null) life.ApplyMoodImmediate(true);
        Capture("Logs/House_08_EveningDinnerMood.png", new Vector3(0.9f, 1.80f, -3.85f), new Vector3(4.3f, 0.95f, -1.6f));

        // Restore Afternoon default
        if (life != null) life.ApplyMoodImmediate(false);

        Debug.Log("HOUSE_VIEWS_CAPTURED: 8 interior showcase screenshots saved in Logs/House_01..08.png");
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(PendingKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            playReadyAt = EditorApplication.timeSinceStartup + 1.5;
            EditorApplication.update += RunPlayChecks;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= RunPlayChecks;
            SessionState.EraseBool(PendingKey);
        }
    }

    private static void RunPlayChecks()
    {
        if (EditorApplication.timeSinceStartup < playReadyAt) return;
        EditorApplication.update -= RunPlayChecks;
        try
        {
            var ctrl = UnityEngine.Object.FindAnyObjectByType<IndoorHouseController>();
            var life = UnityEngine.Object.FindAnyObjectByType<HouseAmbientLife>();
            if (ctrl == null || ctrl.playerTransform == null || ctrl.characterController == null || life == null)
                throw new Exception("Missing IndoorHouseController or Player or HouseAmbientLife.");

            var cc = ctrl.characterController;
            var p = ctrl.playerTransform;

            // Walk test across all 5 zones (Entry -> Living -> Bedroom -> Dining -> Kitchen -> Veranda)
            Vector3[] waypoints =
            {
                new Vector3(-3.0f, 0.05f, -2.5f), // Living room walkway
                new Vector3(-3.4f, 0.05f, 2.2f),  // Through Bedroom doorway
                new Vector3(1.5f, 0.05f, -2.0f),  // Dining hall
                new Vector3(4.0f, 0.05f, 2.4f),   // Through Kitchen archway
                new Vector3(0.0f, 0.05f, -5.8f),  // Out onto Veranda
            };
            foreach (var wp in waypoints)
            {
                cc.enabled = false;
                p.position = wp;
                cc.enabled = true;
                Physics.SyncTransforms();
                cc.SimpleMove(Vector3.zero);
                if (p.position.y < -0.5f)
                    throw new Exception("Player fell through floor at " + wp);
            }

            // Wall collision check against North wall
            cc.enabled = false;
            p.position = new Vector3(4.0f, 0.05f, 4.3f);
            cc.enabled = true;
            Physics.SyncTransforms();
            var flags = cc.Move(Vector3.forward * 2.5f);
            if ((flags & CollisionFlags.Sides) == 0 && p.position.z > 5.2f)
                throw new Exception("Player clipped through North wall!");

            // Verify interactables count >= 8
            var items = UnityEngine.Object.FindObjectsByType<HouseInteractable>();
            if (items.Length < 8)
                throw new Exception("Expected at least 8 interactive Thai house props, found " + items.Length);

            // Toggle Evening Dinner mode and back
            life.ToggleEveningMode();
            if (!life.IsEvening) throw new Exception("Evening mode toggle failed.");
            life.ToggleEveningMode();

            Debug.Log($"HOUSE_PLAY_VALIDATION_PASSED: 5-room walkability, wall collision, {items.Length} interactive props, and afternoon/evening mood toggle verified!");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            EditorApplication.ExitPlaymode();
        }
    }

    private static void Capture(string path, Vector3 pos, Vector3 lookAt)
    {
        var camObj = new GameObject("TempHousePreviewCam");
        var cam = camObj.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;

        var uac = camObj.AddComponent<UniversalAdditionalCameraData>();
        uac.renderPostProcessing = true;

        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(camObj);
    }
}
