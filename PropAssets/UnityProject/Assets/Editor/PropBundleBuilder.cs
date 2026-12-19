using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Turns the interchange folder written by the Blender scripts (catalogue.json, meshes/*.json,
/// textures/*.png) into one of the asset bundles of props the mod ships (PropAssets/sets.json
/// names them). A bundle carries static meshes, its own atlas textures and the catalogue only:
/// no materials, shaders, colliders or scripts, so this project needs nothing of the game's. A
/// bundle with no props yet is built too, with its catalogue and no atlas. Run from the command
/// line (see build_bundle.ps1):
///   Unity.exe -batchmode -quit -projectPath . -executeMethod PropBundleBuilder.Build
///             [-buildFolder path] [-outFolder path] [-bundleName name]
///   Unity.exe -batchmode -quit -projectPath . -executeMethod PropBundleBuilder.Verify [-outFolder path] [-bundleName name]
/// </summary>
public static class PropBundleBuilder
{
    public const string FirstBundle = "reallife_props";
    public const string CatalogueAsset = "catalogue";

    private const string Generated = "Assets/Generated";
    private const string Tag = "[PropBundle] ";

    // ---------------------------------------------------------------- the interchange format

    [Serializable]
    public class Catalogue
    {
        public int version;
        public TextureEntry[] textures;
        public Item[] items;
    }

    [Serializable]
    public class TextureEntry
    {
        public string name;
        public string file;
        public string type;     // color | mask | decal (colour with its alpha: road paint laid by a decal projector)
        public int maxSize;
    }

    [Serializable]
    public class Item
    {
        public string id;
        public string mesh;
        public string material;     // lit | glow
        public int triangles;
        public int bones;           // a skinned model (the pets): how many bones carry it; 0 for every other prop
        public float[] size;
        public PartEntry[] parts;   // a building: what each submesh is drawn with (null for a prop of one material)
    }

    [Serializable]
    public class PartEntry
    {
        public string game;         // null: the bundle's atlas; else the kind of the game's own material (brick, roof, glass, fence)
        public float[] fallback;    // sRGB colour for the plain stand-in when the game has no such material
        public float metallic;
        public float smoothness;
        public int triangles;
    }

    [Serializable]
    public class MeshFile
    {
        public string name;
        public float[] vertices;
        public float[] normals;
        public float[] uv;
        public int[] triangles;
        public int[] submeshes;     // a building: the triangles of each submesh, in order (they sum to the triangles above)
        public string[] bones;      // a skinned model (skins.py): its bones' names, in the order the mod makes them
        public float[] joints;      // each bone's joint at rest
        public int[] boneIndex;     // for each point the four bones that carry it...
        public float[] boneWeight;  // ...and their shares, which sum to one
    }

    private const int WeightsPerVertex = 4;

    // ---------------------------------------------------------------- entry points

    public static void Build()
    {
        Run(() =>
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            string buildFolder = Path.GetFullPath(Argument("-buildFolder", Path.Combine(project, "..", "build")));
            string outFolder = OutFolder(project);
            string cataloguePath = Path.Combine(buildFolder, "catalogue.json");
            Check(File.Exists(cataloguePath), "no catalogue.json in " + buildFolder + ". Run the Blender scripts first.");
            string catalogueText = File.ReadAllText(cataloguePath);
            Catalogue catalogue = JsonUtility.FromJson<Catalogue>(catalogueText);
            string bundleName = BundleName();
            Check(catalogue.items != null && catalogue.textures != null, "the catalogue has no list of items or of textures");
            // An atlas with nothing drawn on it would be video memory for nothing.
            Check(catalogue.items.Length > 0 || catalogue.textures.Length == 0, "the catalogue has textures and no items");
            Check(catalogue.items.Length == 0 || catalogue.textures.Length > 0, "the catalogue has items and no textures");

            if (AssetDatabase.IsValidFolder(Generated))
            {
                AssetDatabase.DeleteAsset(Generated);
            }
            Directory.CreateDirectory(Generated + "/Meshes");
            Directory.CreateDirectory(Generated + "/Textures");
            AssetDatabase.Refresh();

            var paths = new List<string>();
            var names = new List<string>();

            var textureNames = new HashSet<string>();
            foreach (TextureEntry texture in catalogue.textures)
            {
                Check(textureNames.Add(texture.name), "texture '" + texture.name + "' is listed twice");
                string source = Path.Combine(buildFolder, texture.file);
                Check(File.Exists(source), "texture file missing: " + source);
                string target = Generated + "/Textures/" + texture.name + Path.GetExtension(texture.file);
                File.Copy(source, target, true);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
                ConfigureTexture(target, texture);
                paths.Add(target);
                names.Add(texture.name);
            }

            var ids = new HashSet<string>();
            var meshes = new HashSet<string>();
            int triangles = 0;
            foreach (Item item in catalogue.items)
            {
                Check(!string.IsNullOrEmpty(item.id) && !string.IsNullOrEmpty(item.mesh), "an item has no id or mesh");
                Check(ids.Add(item.id), "prop '" + item.id + "' is listed twice");
                Check(item.material == "lit" || item.material == "glow", "prop '" + item.id + "' wants unknown material '" + item.material + "'");
                if (meshes.Add(item.mesh))
                {
                    string source = Path.Combine(buildFolder, "meshes", item.mesh + ".json");
                    Check(File.Exists(source), "mesh file missing: " + source);
                    Mesh mesh = BuildMesh(JsonUtility.FromJson<MeshFile>(File.ReadAllText(source)), item.mesh);
                    triangles += TriangleCount(mesh);
                    string target = Generated + "/Meshes/" + item.mesh + ".asset";
                    AssetDatabase.CreateAsset(mesh, target);
                    paths.Add(target);
                    names.Add(item.mesh);
                }
            }

            string catalogueTarget = Generated + "/" + CatalogueAsset + ".json";
            File.WriteAllText(catalogueTarget, catalogueText);
            AssetDatabase.ImportAsset(catalogueTarget, ImportAssetOptions.ForceSynchronousImport);
            paths.Add(catalogueTarget);
            names.Add(CatalogueAsset);
            AssetDatabase.SaveAssets();

            string staging = Path.Combine(project, "BundleOutput");
            Directory.CreateDirectory(staging);
            var bundle = new AssetBundleBuild
            {
                assetBundleName = bundleName,
                assetNames = paths.ToArray(),
                addressableNames = names.ToArray()
            };
            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(staging, new[] { bundle },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode | BuildAssetBundleOptions.ForceRebuildAssetBundle,
                BuildTarget.StandaloneWindows64);
            Check(manifest != null, "BuildAssetBundles returned nothing");

            // Only the bundle itself ships; Unity's manifest files stay in the staging folder.
            Directory.CreateDirectory(outFolder);
            string shipped = Path.Combine(outFolder, bundleName);
            File.Copy(Path.Combine(staging, bundleName), shipped, true);
            Debug.Log(Tag + "BUILT " + shipped + "  " + (new FileInfo(shipped).Length / 1024) + " KB, " + meshes.Count + " meshes (" + triangles + " triangles), "
                      + textureNames.Count + " textures, " + catalogue.items.Length + " props");
        });
    }

    /// <summary>Loads the shipped bundle the way the mod does and lists what is in it; fails on anything the mod would trip over.</summary>
    public static void Verify()
    {
        Run(() =>
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            string shipped = Path.Combine(OutFolder(project), BundleName());
            Check(File.Exists(shipped), "no bundle at " + shipped);
            AssetBundle bundle = AssetBundle.LoadFromFile(shipped);
            Check(bundle != null, "AssetBundle.LoadFromFile failed for " + shipped);
            try
            {
                var meshes = new Dictionary<string, Mesh>();
                var textures = new Dictionary<string, Texture2D>();
                TextAsset catalogueAsset = null;
                int triangles = 0;
                long textureBytes = 0;
                long meshBytes = 0;
                foreach (UnityEngine.Object asset in bundle.LoadAllAssets())
                {
                    if (asset is Mesh mesh)
                    {
                        meshes[mesh.name] = mesh;
                        triangles += TriangleCount(mesh);
                        meshBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);
                    }
                    else if (asset is Texture2D texture)
                    {
                        textures[texture.name] = texture;
                        long bytes = (long)texture.width * texture.height * 4 / 3;      // BC7 is one byte a pixel; a third more for the mipmaps
                        textureBytes += bytes;
                        Check(texture.mipmapCount > 1, "texture '" + texture.name + "' has no mipmaps");
                        // Unity quietly keeps a texture whose sides are not powers of two as RGBA32: four times the memory.
                        Check(texture.format == TextureFormat.BC7, "texture '" + texture.name + "' is " + texture.format + ", not BC7: are its sides powers of two?");
                        Debug.Log(Tag + "  texture " + texture.name + ": " + texture.width + "x" + texture.height + " " + texture.format + ", " + texture.mipmapCount
                                  + " mips, " + texture.filterMode + ", aniso " + texture.anisoLevel + ", " + (bytes / 1024) + " KB");
                    }
                    else if (asset is TextAsset text && text.name == CatalogueAsset)
                    {
                        catalogueAsset = text;
                    }
                    else
                    {
                        throw new Exception("unexpected asset in the bundle: " + asset.name + " (" + asset.GetType().Name + ")");
                    }
                }
                Check(catalogueAsset != null, "the bundle has no catalogue");
                Catalogue catalogue = JsonUtility.FromJson<Catalogue>(catalogueAsset.text);
                foreach (TextureEntry texture in catalogue.textures)
                {
                    Check(textures.ContainsKey(texture.name), "texture '" + texture.name + "' is not in the bundle");
                }
                foreach (Item item in catalogue.items)
                {
                    Check(meshes.TryGetValue(item.mesh, out Mesh mesh), "prop '" + item.id + "': mesh '" + item.mesh + "' is not in the bundle");
                    Vector3 size = mesh.bounds.size;
                    Check(item.size != null && item.size.Length == 3, "prop '" + item.id + "' has no size");
                    Check((size - new Vector3(item.size[0], item.size[1], item.size[2])).magnitude < 0.002f, "prop '" + item.id + "': the mesh is " + size.ToString("F3") + ", the catalogue says otherwise");
                    Check(TriangleCount(mesh) == item.triangles, "prop '" + item.id + "': triangle count differs from the catalogue");
                    // One submesh per material: a prop is drawn with one, a building with the parts its catalogue row lists (README, "Buildings").
                    int wanted = item.parts != null && item.parts.Length > 1 ? item.parts.Length : 1;
                    Check(mesh.subMeshCount == wanted, "prop '" + item.id + "': the mesh has " + mesh.subMeshCount + " submeshes, its catalogue row wants " + wanted);
                    VerifySkin(mesh, item);
                    for (int part = 0; part < wanted && wanted > 1; part++)
                    {
                        Check(part > 0 || string.IsNullOrEmpty(item.parts[0].game), "prop '" + item.id + "': part 0 is the atlas's, it names no game material");
                        Check((int)mesh.GetIndexCount(part) / 3 == item.parts[part].triangles, "prop '" + item.id + "': part " + part + "'s triangle count differs from the catalogue");
                        Check(part == 0 || (item.parts[part].fallback != null && item.parts[part].fallback.Length == 3), "prop '" + item.id + "': part " + part + " has no stand-in colour");
                    }
                    Debug.Log(Tag + "  prop " + item.id + ": " + mesh.vertexCount + " vertices, " + item.triangles + " triangles, " + size.x.ToString("F2") + " x " + size.y.ToString("F2")
                              + " x " + size.z.ToString("F2") + " m, " + item.material);
                }
                Debug.Log(Tag + "VERIFIED " + shipped + "  " + (new FileInfo(shipped).Length / 1024) + " KB on disk: " + catalogue.items.Length + " props, "
                          + meshes.Count + " meshes (" + triangles + " triangles, " + (meshBytes / 1024) + " KB in memory), " + textures.Count + " textures (" + (textureBytes / 1024) + " KB in memory)");
            }
            finally
            {
                bundle.Unload(true);
            }
        });
    }

    // ---------------------------------------------------------------- meshes

    private static Mesh BuildMesh(MeshFile file, string name)
    {
        Check(file != null && file.vertices != null && file.vertices.Length >= 9 && file.vertices.Length % 3 == 0, name + ": no vertices");
        int count = file.vertices.Length / 3;
        Check(count <= 65535, name + ": more than 65535 vertices");
        Check(file.normals != null && file.normals.Length == count * 3, name + ": normals do not match the vertices");
        Check(file.uv != null && file.uv.Length == count * 2, name + ": uv does not match the vertices");
        Check(file.triangles != null && file.triangles.Length >= 3 && file.triangles.Length % 3 == 0, name + ": no triangles");

        var vertices = new Vector3[count];
        var normals = new Vector3[count];
        var uv = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            vertices[i] = new Vector3(file.vertices[i * 3], file.vertices[i * 3 + 1], file.vertices[i * 3 + 2]);
            normals[i] = new Vector3(file.normals[i * 3], file.normals[i * 3 + 1], file.normals[i * 3 + 2]).normalized;
            uv[i] = new Vector2(file.uv[i * 2], file.uv[i * 2 + 1]);
        }
        for (int t = 0; t < file.triangles.Length; t++)
        {
            Check(file.triangles[t] >= 0 && file.triangles[t] < count, name + ": a triangle points outside the vertices");
        }

        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;
        if (file.submeshes != null && file.submeshes.Length > 1)
        {
            int total = 0;
            for (int part = 0; part < file.submeshes.Length; part++)
            {
                total += file.submeshes[part];
            }
            Check(total * 3 == file.triangles.Length, name + ": its submeshes do not add up to its triangles");
            mesh.subMeshCount = file.submeshes.Length;
            int start = 0;
            for (int part = 0; part < file.submeshes.Length; part++)
            {
                var indices = new int[file.submeshes[part] * 3];
                Array.Copy(file.triangles, start, indices, 0, indices.Length);
                mesh.SetTriangles(indices, part, false);
                start += indices.Length;
            }
        }
        else
        {
            mesh.SetTriangles(file.triangles, 0, false);
        }
        bool skinned = file.bones != null && file.bones.Length > 0;
        if (skinned)
        {
            AddSkin(mesh, file, count, name);       // before Optimize, which reorders the points with what carries them
        }
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        mesh.Optimize();
        if (!skinned)
        {
            mesh.UploadMeshData(true);      // static: no copy kept in main memory
        }
        return mesh;
    }

    // A skinned model: every bone rests unturned at its joint, so its bind pose is the way back from there.
    private static void AddSkin(Mesh mesh, MeshFile file, int count, string name)
    {
        int bones = file.bones.Length;
        Check(file.joints != null && file.joints.Length == bones * 3, name + ": its joints do not match its bones");
        Check(file.boneIndex != null && file.boneIndex.Length == count * WeightsPerVertex, name + ": boneIndex must be 4 per vertex");
        Check(file.boneWeight != null && file.boneWeight.Length == count * WeightsPerVertex, name + ": boneWeight must be 4 per vertex");
        var weights = new BoneWeight[count];
        for (int i = 0; i < count; i++)
        {
            int o = i * WeightsPerVertex;
            float total = 0f;
            for (int k = 0; k < WeightsPerVertex; k++)
            {
                Check(file.boneIndex[o + k] >= 0 && file.boneIndex[o + k] < bones && file.boneWeight[o + k] >= 0f, name + ": point " + i + " is carried by a bone there is not");
                total += file.boneWeight[o + k];
            }
            Check(Mathf.Abs(total - 1f) < 0.002f, name + ": the shares of point " + i + " sum to " + total);
            weights[i] = new BoneWeight
            {
                boneIndex0 = file.boneIndex[o], weight0 = file.boneWeight[o] / total, boneIndex1 = file.boneIndex[o + 1], weight1 = file.boneWeight[o + 1] / total,
                boneIndex2 = file.boneIndex[o + 2], weight2 = file.boneWeight[o + 2] / total, boneIndex3 = file.boneIndex[o + 3], weight3 = file.boneWeight[o + 3] / total
            };
        }
        mesh.boneWeights = weights;
        var bindposes = new Matrix4x4[bones];
        for (int i = 0; i < bones; i++)
        {
            bindposes[i] = Matrix4x4.Translate(new Vector3(-file.joints[i * 3], -file.joints[i * 3 + 1], -file.joints[i * 3 + 2]));
        }
        mesh.bindposes = bindposes;
    }

    // What the mod's renderer needs of a skinned model, read back from the bundle: a bind pose for each bone, and every point carried whole.
    private static void VerifySkin(Mesh mesh, Item item)
    {
        if (item.bones <= 0)
        {
            Check(mesh.bindposes == null || mesh.bindposes.Length == 0, "prop '" + item.id + "': the mesh has bones, its catalogue row has none");
            return;
        }
        Check(mesh.isReadable, "prop '" + item.id + "': a skinned mesh must stay readable");
        Check(mesh.bindposes.Length == item.bones, "prop '" + item.id + "': the mesh has " + mesh.bindposes.Length + " bind poses, its catalogue row wants " + item.bones);
        BoneWeight[] weights = mesh.boneWeights;
        Check(weights.Length == mesh.vertexCount, "prop '" + item.id + "': " + weights.Length + " points of " + mesh.vertexCount + " are carried by bones");
        var carries = new bool[item.bones];
        for (int i = 0; i < weights.Length; i++)
        {
            BoneWeight w = weights[i];
            Check(Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1f) < 0.01f, "prop '" + item.id + "': the shares of point " + i + " do not sum to one");
            Check(w.boneIndex0 < item.bones && w.boneIndex1 < item.bones && w.boneIndex2 < item.bones && w.boneIndex3 < item.bones, "prop '" + item.id + "': point " + i + " names a bone there is not");
            carries[w.boneIndex0] = true;
        }
        for (int i = 0; i < carries.Length; i++)
        {
            Check(carries[i], "prop '" + item.id + "': its bone " + i + " carries nothing");
        }
    }

    private static int TriangleCount(Mesh mesh)
    {
        int count = 0;
        for (int part = 0; part < mesh.subMeshCount; part++)
        {
            count += (int)mesh.GetIndexCount(part) / 3;
        }
        return count;
    }

    // ---------------------------------------------------------------- textures

    private static void ConfigureTexture(string path, TextureEntry entry)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        bool mask = entry.type == "mask", decal = entry.type == "decal";
        Check(mask || decal || entry.type == "color", "texture '" + entry.name + "' has unknown type '" + entry.type + "'");
        int size = entry.maxSize > 0 ? entry.maxSize : 1024;

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = !mask;
        importer.alphaSource = mask || decal ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.alphaIsTransparency = decal;          // (the paint's edges keep its colour where it thins out)
        importer.mipmapEnabled = true;
        importer.streamingMipmaps = false;
        importer.isReadable = false;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.wrapMode = TextureWrapMode.Repeat;       // the tape's row tiles along U
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = size;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Standalone",
            overridden = true,
            maxTextureSize = size,
            format = TextureImporterFormat.BC7,
            textureCompression = TextureImporterCompression.CompressedHQ
        });
        importer.SaveAndReimport();
    }

    // ---------------------------------------------------------------- shared

    private static void Check(bool condition, string problem)
    {
        if (!condition)
        {
            throw new Exception(problem);
        }
    }

    private static string BundleName()
    {
        return Argument("-bundleName", FirstBundle);
    }

    private static string OutFolder(string project)
    {
        return Path.GetFullPath(Argument("-outFolder", Path.Combine(project, "..", "..", "Assets", "Mods", "RealLifeOverhaul", "Bundles")));
    }

    private static string Argument(string name, string fallback)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length - 1; i++)
        {
            if (arguments[i] == name)
            {
                return arguments[i + 1];
            }
        }
        return fallback;
    }

    // Batch mode: a failure must end the process with a non-zero exit code, not leave the editor open.
    private static void Run(Action work)
    {
        try
        {
            work();
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "FAILED: " + e.Message + "\n" + e.StackTrace);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            return;
        }
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(0);
        }
    }
}
