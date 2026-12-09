using System;
using System.IO;
using UnityEditor;

public class AssetNamingPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        foreach (string path in importedAssets)
        {
            string prefix = GetPrefix(path);

            if (prefix == null || IsGeneratedLightingAsset(path)) continue;

            string fileName = Path.GetFileNameWithoutExtension(path);
            string prefixName = prefix.TrimEnd('_');

            if (fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

            int bestLength = 0;
            int bestDistance = int.MaxValue;

            for (int i = 1; i <= Math.Min(prefixName.Length + 2, fileName.Length); i++)
            {
                string candidate = fileName.Substring(0, i).TrimEnd('_');

                if (candidate.Length == 0) continue;

                int distance = GetLevenshteinDistance(candidate, prefixName);

                if (distance > 2 || distance >= bestDistance) continue;

                bestDistance = distance;
                bestLength = i;
            }

            if (bestLength > 0 && bestDistance <= 2)
            {
                fileName = fileName.Substring(bestLength).TrimStart('_');
            }

            AssetDatabase.RenameAsset(path, prefix + fileName);
        }
    }

    private static int GetLevenshteinDistance(string a, string b)
    {
        int[,] distances = new int[a.Length + 1, b.Length + 1];

        for (int i = 0; i <= a.Length; i++) distances[i, 0] = i;
        for (int i = 0; i <= b.Length; i++) distances[0, i] = i;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToUpperInvariant(a[i - 1]) == char.ToUpperInvariant(b[j - 1]) ? 0 : 1;

                distances[i, j] = Math.Min(
                    Math.Min(distances[i - 1, j] + 1, distances[i, j - 1] + 1),
                    distances[i - 1, j - 1] + cost);
            }
        }

        return distances[a.Length, b.Length];
    }

    // Lightmaps and reflection probes are written by the lightmapper into a folder named after the scene
    // (e.g. Scenes/MyScene/Lightmap-0_comp_light.exr). Renaming them mid-bake breaks the LightingData references and crashes the editor.
    private static bool IsGeneratedLightingAsset(string path)
    {
        if (Lightmapping.isRunning) return true;

        string folder = Path.GetDirectoryName(path)?.Replace('\\', '/');

        return !string.IsNullOrEmpty(folder) && File.Exists(folder + ".unity");
    }

    private static string GetPrefix(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();

        return extension switch
        {
            ".fbx" => "Mdl_",
            ".obj" => "Mdl_",
            ".blend" => "Mdl_",
            ".dae" => "Mdl_",
            ".3ds" => "Mdl_",
            ".dxf" => "Mdl_",
            ".max" => "Mdl_",
            ".ma" => "Mdl_",
            ".mb" => "Mdl_",

            ".mat" => "Mat_",

            ".png" => "Tex_",
            ".jpg" => "Tex_",
            ".jpeg" => "Tex_",
            ".tga" => "Tex_",
            ".psd" => "Tex_",
            ".tif" => "Tex_",
            ".tiff" => "Tex_",
            ".exr" => "Tex_",
            ".hdr" => "Tex_",
            ".bmp" => "Tex_",

            ".anim" => "Anim_",
            ".controller" => "AnimCon_",

            ".wav" => "Aud_",
            ".mp3" => "Aud_",
            ".ogg" => "Aud_",
            ".aiff" => "Aud_",
            ".aif" => "Aud_",
            ".flac" => "Aud_",
            ".mod" => "Aud_",
            ".it" => "Aud_",
            ".s3m" => "Aud_",
            ".xm" => "Aud_",

            ".shader" => "Sha_",
            ".shadergraph" => "Sha_",
            ".shadersubgraph" => "Sha_",

            _ => null
        };
    }
}