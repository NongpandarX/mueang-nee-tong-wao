using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VillageRoofRepair
{
    const string Request = "Library/VillageRoofRepair.request";
    const string MeshPath = "Assets/Art/HouseGable.asset";
    static VillageRoofRepair() { EditorApplication.delayCall += Apply; }
    private static void Apply()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/BanBuaMarket.unity" || scene.isDirty)
        { Debug.LogWarning("ROOF_REPAIR_WAITING: open and save BanBuaMarket in Edit Mode."); return; }
        var village = GameObject.Find("Village Expansion");
        var houses = village != null ? village.transform.Find("Houses") : null;
        if (houses == null) throw new Exception("House group missing; no roof changes saved.");
        foreach (Transform house in houses)
            if (house.Find("House walls") == null || house.Find("Visual Details/Roof left") == null || house.Find("Visual Details/Roof right") == null)
                throw new Exception("House roof/walls missing: " + house.name);
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "House Gables" };
            mesh.vertices = new[] {
                new Vector3(-3f,3.19f,-2.41f),new Vector3(3f,3.19f,-2.41f),new Vector3(0f,4.57f,-2.41f),
                new Vector3(-3f,3.19f,2.41f),new Vector3(3f,3.19f,2.41f),new Vector3(0f,4.57f,2.41f)
            };
            // Front and rear faces point outward, with normal lighting.
            mesh.triangles = new[]{0,2,1,3,4,5};
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,MeshPath);
        }
        int count=0;
        foreach (Transform house in houses)
        {
            var details=house.Find("Visual Details");
            if(details.Find("Closed gable walls") != null) continue;
            var wall=house.Find("House walls").GetComponent<MeshRenderer>();
            if(wall == null || wall.sharedMaterial == null) throw new Exception("House wall material missing: " + house.name);
            var go=new GameObject("Closed gable walls",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(details,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=wall.sharedMaterial;
            count++;
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Roof scene save failed.");
        File.Delete(Request);
        Debug.Log("HOUSE_GABLES_REPAIRED: "+count+" houses, front/back gables closed, original colliders preserved.");
    }
}

// Apply after leaving Play Mode.
