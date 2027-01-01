using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace StumpMirror // idk what to call this
{
    [BepInPlugin("com.brady.stumpmirror", "StumpMirror", "1.0.5")]
    public class Plugin : BaseUnityPlugin
    {
        private const string BundleResourceName = "StumpMirror.Assets.stump_mirror";

        private GameObject? _mirrorRoot;
        private RenderTexture? _mirrorRt;
        private Material? _mirrorMaterial;
        private bool _spawned;

        private void Start()
        {
            GorillaTagger.OnPlayerSpawned(SpawnMirror);
        }

        private void SpawnMirror()
        {
            if (_spawned)
                return;

            _spawned = true;

            try
            {
                byte[] bundleBytes = LoadEmbeddedResource(BundleResourceName);
                AssetBundle bundle = AssetBundle.LoadFromMemory(bundleBytes);
                if (bundle == null)
                {
                    Logger.LogError("Failed to load embedded stump_mirror AssetBundle."); //I'm stupid if dis happens lol
                    return;
                }

                try
                {
                    GameObject? prefab = bundle.LoadAsset<GameObject>("mirror")
                        ?? bundle.LoadAllAssets<GameObject>().FirstOrDefault();

                    if (prefab == null)
                    {
                        Logger.LogError("No GameObject prefab found inside stump_mirror AssetBundle.");
                        return;
                    }

                    _mirrorRoot = Instantiate(prefab);
                    _mirrorRoot.name = "OldStumpMirror";
                    _mirrorRoot.transform.position = new Vector3(-64.4f, 11.4f, -81.5f);
                    _mirrorRoot.transform.rotation = Quaternion.Euler(358.5472f, 295.2838f, 0.8f);

                    foreach (Collider col in _mirrorRoot.GetComponentsInChildren<Collider>(true))
                    {
                        Destroy(col);
                    }

                    MeshRenderer[] renderers = _mirrorRoot.GetComponentsInChildren<MeshRenderer>(true);
                    foreach (MeshRenderer renderer in renderers)
                    {
                        Material[] mats = renderer.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            Material? mat = mats[i];
                            string matName = mat != null ? mat.name : "<none>";
                            string shaderName = mat != null && mat.shader != null ? mat.shader.name : "<none>";
                            Logger.LogInfo($"Renderer '{renderer.name}'[{i}] material='{matName}' shader='{shaderName}'"); //applys .mat to mirror outting
                        }
                    }

                    (MeshRenderer? glassRenderer, int materialIndex) = FindGlassRenderer(renderers);

                    if (glassRenderer != null && materialIndex >= 0)
                    {
                        AttachMirrorCamera(glassRenderer, materialIndex, _mirrorRoot.transform);
                        Logger.LogInfo($"Attached MirrorCamera to glass renderer '{glassRenderer.name}'[{materialIndex}]."); 
                    }
                    else
                    {
                        Logger.LogWarning("Could not identify glass MeshRenderer on OldStumpMirror."); //prob wont happen
                    }

                    Logger.LogInfo($"Spawned OldStumpMirror at {_mirrorRoot.transform.position}"); 
                }
                finally
                {
                    bundle.Unload(false);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to spawn OldStumpMirror: {ex}"); // logs for myself
            }
        }

        private static (MeshRenderer? renderer, int materialIndex) FindGlassRenderer(MeshRenderer[] renderers)
        {
            foreach (MeshRenderer renderer in renderers)
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material? mat = mats[i];
                    if (mat != null && mat.name.IndexOf("square", StringComparison.OrdinalIgnoreCase) >= 0)
                        return (renderer, i);
                }
            }

            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer.name.IndexOf("square", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    renderer.name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    renderer.name.IndexOf("reflect", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (renderer.sharedMaterials.Length > 0)
                        return (renderer, 0);
                }
            }

            foreach (MeshRenderer renderer in renderers)
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material? mat = mats[i];
                    if (mat == null || mat.shader == null || !mat.shader.isSupported)
                        return (renderer, i);

                    string shaderName = mat.shader.name;
                    if (string.Equals(shaderName, "Standard", StringComparison.OrdinalIgnoreCase) ||
                        shaderName.IndexOf("Error", StringComparison.OrdinalIgnoreCase) >= 0)
                        return (renderer, i);
                }
            }

            return (null, -1);
        }

        private void AttachMirrorCamera(MeshRenderer glassRenderer, int materialIndex, Transform root) // should work.. I think?
        {
            _mirrorRt = new RenderTexture(512, 1024, 24, RenderTextureFormat.ARGB32)
            {
                name = "OldStumpMirror_RT",
                filterMode = FilterMode.Bilinear,
                vrUsage = VRTextureUsage.None
            };
            _mirrorRt.Create();

            Shader? mirrorShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Texture")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Sprites/Default");

            Logger.LogInfo($"Using mirror shader: {(mirrorShader != null ? mirrorShader.name : "<none>")}");

            if (mirrorShader != null)
            {
                _mirrorMaterial = new Material(mirrorShader)
                {
                    name = "OldStumpMirror_Glass"
                };

                if (_mirrorMaterial.HasProperty("_BaseColor"))
                    _mirrorMaterial.SetColor("_BaseColor", Color.white);
                if (_mirrorMaterial.HasProperty("_Color"))
                    _mirrorMaterial.SetColor("_Color", Color.white);

                if (_mirrorMaterial.HasProperty("_BaseMap"))
                {
                    _mirrorMaterial.SetTexture("_BaseMap", _mirrorRt);
                    _mirrorMaterial.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
                    _mirrorMaterial.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
                }

                if (_mirrorMaterial.HasProperty("_MainTex"))
                {
                    _mirrorMaterial.SetTexture("_MainTex", _mirrorRt);
                    _mirrorMaterial.SetTextureScale("_MainTex", new Vector2(-1f, 1f));
                    _mirrorMaterial.SetTextureOffset("_MainTex", new Vector2(1f, 0f));
                }

                Material[] mats = glassRenderer.sharedMaterials;
                mats[materialIndex] = _mirrorMaterial;
                glassRenderer.sharedMaterials = mats;
            }

            Vector3 lookDir = ComputeGlassNormal(glassRenderer, materialIndex, root);

            GameObject camObj = new GameObject("MirrorCamera");
            camObj.transform.SetParent(glassRenderer.transform, false);
            camObj.transform.position = glassRenderer.bounds.center + lookDir * 0.01f;
            camObj.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);

            Camera mirrorCam = camObj.AddComponent<Camera>(); // I love unity expolorer!!
            mirrorCam.targetTexture = _mirrorRt;
            mirrorCam.stereoTargetEye = StereoTargetEyeMask.None;
            mirrorCam.depth = -10f;
            mirrorCam.fieldOfView = 105f;
            mirrorCam.aspect = 0.85f;
            mirrorCam.nearClipPlane = 0.01f;
            mirrorCam.farClipPlane = 80f;
            mirrorCam.allowHDR = false;
            mirrorCam.allowMSAA = false;

            int mirrorOnlyLayer = LayerMask.NameToLayer("MirrorOnly");
            int firstPersonOnlyLayer = LayerMask.NameToLayer("FirstPersonOnly");
            int mask = Camera.main != null ? Camera.main.cullingMask : ~0;

            if (mirrorOnlyLayer >= 0)
                mask |= (1 << mirrorOnlyLayer);
            if (firstPersonOnlyLayer >= 0)
                mask &= ~(1 << firstPersonOnlyLayer);

            mirrorCam.cullingMask = mask;
            ConfigureUrpCameraData(mirrorCam);
            mirrorCam.enabled = true;
            camObj.AddComponent<MirrorRenderDriver>().Initialize(mirrorCam, glassRenderer.transform);
        }

        private static void ConfigureUrpCameraData(Camera cam)
        {
            if (cam == null) return;
            try
            {
                Type? urpCamDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
                if (urpCamDataType == null) return;

                Component? camData = cam.GetComponent(urpCamDataType) ?? cam.gameObject.AddComponent(urpCamDataType);
                if (camData == null) return;

                urpCamDataType.GetProperty("allowXRRendering")?.SetValue(camData, false);
                urpCamDataType.GetProperty("renderPostProcessing")?.SetValue(camData, false);
                urpCamDataType.GetProperty("renderShadows")?.SetValue(camData, false);

                PropertyInfo? reqColor = urpCamDataType.GetProperty("requiresColorOption");
                if (reqColor != null && reqColor.PropertyType.IsEnum)
                    reqColor.SetValue(camData, Enum.ToObject(reqColor.PropertyType, 0));

                PropertyInfo? reqDepth = urpCamDataType.GetProperty("requiresDepthOption");
                if (reqDepth != null && reqDepth.PropertyType.IsEnum)
                    reqDepth.SetValue(camData, Enum.ToObject(reqDepth.PropertyType, 0));
            }
            catch { }
        }

        private sealed class MirrorRenderDriver : MonoBehaviour
        {
            private Camera? _cam;
            private Transform? _mirrorTransform;
            private float _nextRenderTime;

            public void Initialize(Camera cam, Transform mirrorTransform)
            {
                _cam = cam;
                _mirrorTransform = mirrorTransform;
            }

            private void LateUpdate()
            {
                if (_cam == null || _mirrorTransform == null || Time.unscaledTime < _nextRenderTime)
                    return;

                _nextRenderTime = Time.unscaledTime + 0.25f;
                Camera? mainCam = Camera.main;
                bool nearMirror = mainCam == null || Vector3.SqrMagnitude(mainCam.transform.position - _mirrorTransform.position) <= 256f;
                if (_cam.enabled != nearMirror)
                    _cam.enabled = nearMirror;
            }
        }

        private Vector3 ComputeGlassNormal(MeshRenderer glassRenderer, int submeshIndex, Transform root)
        {
            MeshFilter? filter = glassRenderer.GetComponent<MeshFilter>();
            Mesh? mesh = filter != null ? filter.sharedMesh : null;
            bool isReadable = mesh != null && mesh.isReadable;

            if (mesh != null && isReadable && submeshIndex >= 0 && submeshIndex < mesh.subMeshCount)
            {
                int[] tris = mesh.GetTriangles(submeshIndex);
                Vector3[] normals = mesh.normals;
                if (tris != null && normals != null && normals.Length > 0)
                {
                    Vector3 sum = Vector3.zero;
                    for (int i = 0; i < tris.Length; i++)
                    {
                        int idx = tris[i];
                        if (idx >= 0 && idx < normals.Length)
                        {
                            sum += normals[idx];
                        }
                    }

                    if (sum.sqrMagnitude > 1e-6f)
                    {
                        Vector3 worldNormal = glassRenderer.transform.TransformDirection(sum.normalized).normalized;
                        Logger.LogInfo($"MirrorCamera lookDir={worldNormal} (mesh.isReadable={isReadable})");
                        return worldNormal;
                    }
                }
            }

            Vector3 fallbackDir = root.forward;
            Logger.LogInfo($"MirrorCamera lookDir={fallbackDir} (mesh.isReadable={isReadable})");
            return fallbackDir;
        }

        private static byte[] LoadEmbeddedResource(string resourceName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
                throw new FileNotFoundException($"Embedded resource '{resourceName}' not found.");

            using MemoryStream ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }

        private void OnDestroy()
        {
            if (_mirrorRt != null)
            {
                _mirrorRt.Release();
                Destroy(_mirrorRt);
            }

            if (_mirrorMaterial != null)
                Destroy(_mirrorMaterial);

            if (_mirrorRoot != null)
                Destroy(_mirrorRoot);
        }
    }
}
