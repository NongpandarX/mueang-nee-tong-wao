using UnityEditor;

/// <summary>
/// Automatically configures normal maps, linear PBR maps, and smooth normals
/// for all Poly Haven CC0 and custom Thai prop assets under Assets/Art/PaKhamHouse/.
/// </summary>
public sealed class PaKhamHouseAssetImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Art/PaKhamHouse/"))
            return;

        var importer = (TextureImporter)assetImporter;
        string lower = assetPath.ToLowerInvariant();
        importer.maxTextureSize = 1024;
        importer.anisoLevel = 8;

        if (lower.Contains("_nor_gl") || lower.Contains("_nor_dx") || lower.Contains("_normal"))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
        }
        else if (lower.Contains("_rough") || lower.Contains("_arm") || lower.Contains("_ao") || lower.Contains("_metal") || lower.Contains("_disp"))
        {
            importer.sRGBTexture = false;
        }
    }

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Art/PaKhamHouse/"))
            return;

        var importer = (ModelImporter)assetImporter;
        importer.isReadable = true;
        importer.importVisibility = false;
        importer.importCameras = false;
        importer.importLights = false;

        if (assetPath.StartsWith("Assets/Art/PaKhamHouse/ThaiProps/"))
        {
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 65f;
        }
    }
}
