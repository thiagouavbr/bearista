#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Bearista.Art;

namespace Bearista.Art.Editor
{
    /// <summary>
    /// Zero-config AssetPostprocessor & One-Click Setup tool for Bearista V1 Art Package.
    /// Automatically configures Normal Maps, FBX Animation Clips (Idle / Walk / Walk_Carry with Loop),
    /// URP / Built-in Materials, Otter AnimatorController, and ready-to-drag Prefabs immediately on import!
    /// </summary>
    [InitializeOnLoad]
    public class BearistaArtAutoSetup : AssetPostprocessor
    {
        private const string ModelsDir = "Assets/Art/Models";
        private const string TexturesDir = "Assets/Art/Textures";
        private const string MaterialsDir = "Assets/Art/Materials";
        private const string AnimationsDir = "Assets/Art/Animations";
        private const string PrefabsDir = "Assets/Art/Prefabs";

        private static bool _rebuildScheduled;

        static BearistaArtAutoSetup()
        {
            // Runs automatically right after Unity finishes compiling this script on first .unitypackage import!
            EditorApplication.delayCall += AutoBootstrapIfFirstImport;
        }

        private static void AutoBootstrapIfFirstImport()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoBootstrapIfFirstImport;
                return;
            }

            bool hasModels = File.Exists($"{ModelsDir}/Otter_Waiter.fbx");
            bool hasPrefabs = File.Exists($"{PrefabsDir}/Otter_Waiter.prefab");
            if (hasModels && !hasPrefabs)
            {
                ForceReimportAndRebuild(silent: true);
            }
        }

        public static void ForceReimportAndRebuild(bool silent)
        {
            // Re-import textures & models so OnPreprocessTexture / OnPreprocessModel / OnPreprocessAnimation apply cleanly
            if (Directory.Exists(TexturesDir))
            {
                foreach (string f in Directory.GetFiles(TexturesDir, "*.png"))
                {
                    AssetDatabase.ImportAsset(f.Replace("\\", "/"), ImportAssetOptions.ForceUpdate);
                }
            }
            if (Directory.Exists(ModelsDir))
            {
                foreach (string f in Directory.GetFiles(ModelsDir, "*.fbx"))
                {
                    AssetDatabase.ImportAsset(f.Replace("\\", "/"), ImportAssetOptions.ForceUpdate);
                }
            }
            RebuildAllBearistaAssets(silent);
        }

        // 1. Automatically configure PNG Texture Importers (Normal maps -> NormalMap, BaseColor -> sRGB)
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TexturesDir, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            TextureImporter ti = (TextureImporter)assetImporter;
            string lower = Path.GetFileName(assetPath).ToLowerInvariant();

            if (lower.Contains("_normal"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
            }

            ti.mipmapEnabled = true;
            ti.maxTextureSize = lower.Contains("coffee_mug") ? 1024 : 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        // 2. Automatically configure FBX Model Importers (Scale, Rig, clean looped Animation Clips)
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsDir, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ModelImporter mi = (ModelImporter)assetImporter;
            mi.globalScale = 1.0f;
            mi.useFileScale = true;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            if (fileName.Equals("Otter_Waiter", StringComparison.OrdinalIgnoreCase))
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.importAnimation = true;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.EndsWith("Otter_Waiter.fbx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ModelImporter mi = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = mi.defaultClipAnimations;
            }
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            // Keep only the Armature clips (filter out duplicate Drink_Socket-only takes) and rename cleanly to Idle / Walk / Walk_Carry
            var cleaned = clips
                .Where(c => c.takeName.IndexOf("Otter_Armature", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            c.name.IndexOf("Drink_Socket", StringComparison.OrdinalIgnoreCase) < 0)
                .ToArray();

            if (cleaned.Length == 0)
            {
                cleaned = clips;
            }

            foreach (var clip in cleaned)
            {
                string n = clip.name;
                if (n.IndexOf("Walk_Carry", StringComparison.OrdinalIgnoreCase) >= 0) clip.name = "Walk_Carry";
                else if (n.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) >= 0) clip.name = "Walk";
                else if (n.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0) clip.name = "Idle";

                clip.loopTime = true;
                clip.loopPose = true;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
            }

            mi.clipAnimations = cleaned;
        }

        // 3. Automatically build Materials, AnimatorController & Prefabs once import finishes!
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            bool touchedArt = importedAssets.Any(p =>
                p.StartsWith(ModelsDir, StringComparison.OrdinalIgnoreCase) ||
                p.StartsWith(TexturesDir, StringComparison.OrdinalIgnoreCase));

            if (touchedArt && !_rebuildScheduled)
            {
                _rebuildScheduled = true;
                EditorApplication.delayCall += () =>
                {
                    _rebuildScheduled = false;
                    RebuildAllBearistaAssets(silent: true);
                };
            }
        }

        [MenuItem("Bearista/1. Rebuild All Materials, Animator & Prefabs")]
        public static void MenuRebuildAll()
        {
            ForceReimportAndRebuild(silent: false);
        }

        public static void RebuildAllBearistaAssets(bool silent)
        {
            EnsureFolder(MaterialsDir);
            EnsureFolder(AnimationsDir);
            EnsureFolder(PrefabsDir);

            // Detect active render pipeline shader (URP / HDRP / Built-in Standard)
            Shader litShader = DetectLitShader();

            Material matOtter = CreateOrUpdateMaterial("Otter_Waiter_Mat", litShader, "otter_waiter_basecolor.png", "otter_waiter_normal.png", smoothness: 0.35f);
            Material matBear = CreateOrUpdateMaterial("Bear_Customer_Mat", litShader, "bear_happy.png", "bear_customer_normal.png", smoothness: 0.32f);
            Material matCounter = CreateOrUpdateMaterial("Cabin_Counter_Mat", litShader, "cabin_counter_basecolor.png", "cabin_counter_normal.png", smoothness: 0.42f);
            Material matTable = CreateOrUpdateMaterial("Cabin_TableSet_Mat", litShader, "cabin_tableset_basecolor.png", "cabin_tableset_normal.png", smoothness: 0.42f);
            Material matMug = CreateOrUpdateMaterial("Coffee_Mug_Mat", litShader, "coffee_mug_basecolor.png", "coffee_mug_normal.png", smoothness: 0.68f);
            Material matRoom = CreateOrUpdateMaterial("Cabin_Room_Mat", litShader, "cabin_room_basecolor.png", "cabin_room_normal.png", smoothness: 0.36f);

            AnimatorController otterController = BuildOtterAnimatorController();

            BuildOtterPrefab(matOtter, otterController);
            BuildBearPrefab(matBear);
            BuildStaticPrefab("Cabin_Counter", matCounter);
            BuildStaticPrefab("Cabin_TableSet", matTable);
            BuildStaticPrefab("Coffee_Mug", matMug);
            BuildStaticPrefab("Cabin_Room", matRoom);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string msg = "[Bearista V1] Configuração automática concluída! 6 materiais, AnimatorController da lontra e 6 Prefabs prontos foram gerados em Assets/Art/Prefabs/.";
            Debug.Log(msg);
            if (!silent)
            {
                EditorUtility.DisplayDialog("Bearista V1 Art Setup", msg, "OK");
            }
        }

        [MenuItem("Bearista/2. Setup Cozy Cabin Lighting")]
        public static void SetupCozyCabinLighting()
        {
            // 1. Warm Sunset Directional Light (streaming from right cabin window)
#if UNITY_2023_1_OR_NEWER
            Light dirLight = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
#else
            Light dirLight = UnityEngine.Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
#endif
            if (dirLight == null)
            {
                GameObject go = new GameObject("Bearista_SunLight");
                dirLight = go.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }
            dirLight.color = new Color(1.0f, 0.824f, 0.616f); // #FFD29D
            dirLight.intensity = 1.2f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.55f;
            dirLight.transform.rotation = Quaternion.Euler(48f, -55f, 0f);

            // 2. Warm Counter Accent Point Light
            GameObject existingPt = GameObject.Find("Bearista_CounterWarmLight");
            if (existingPt == null)
            {
                existingPt = new GameObject("Bearista_CounterWarmLight");
            }
            Light pt = existingPt.GetComponent<Light>() ?? existingPt.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.722f, 0.40f); // #FFB866
            pt.intensity = 1.8f;
            pt.range = 7.0f;
            pt.shadows = LightShadows.None;
            existingPt.transform.position = new Vector3(0f, 2.4f, 2.0f);

            // 3. Warm Cozy Ambient Lighting (no cold blue shadows)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.353f, 0.251f, 0.169f); // #5A402B

            Debug.Log("[Bearista V1] Iluminação aconchegante da cabana aplicada à cena atual (Sol dourado + Luz quente no balcão + Luz ambiente amadeirada).");
            EditorUtility.DisplayDialog("Bearista V1 Lighting", "Iluminação aconchegante da cabana aplicada com sucesso à cena atual!", "OK");
        }

        private static Shader DetectLitShader()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                string rpType = GraphicsSettings.currentRenderPipeline.GetType().Name;
                if (rpType.Contains("Universal"))
                {
                    Shader urp = Shader.Find("Universal Render Pipeline/Lit");
                    if (urp != null) return urp;
                }
                else if (rpType.Contains("HD"))
                {
                    Shader hdrp = Shader.Find("HDRP/Lit");
                    if (hdrp != null) return hdrp;
                }
            }
            Shader std = Shader.Find("Standard");
            return std != null ? std : Shader.Find("Universal Render Pipeline/Lit");
        }

        private static Material CreateOrUpdateMaterial(string matName, Shader shader, string baseColorFile, string normalFile, float smoothness)
        {
            string matPath = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{baseColorFile}");
            Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{normalFile}");

            if (baseTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
                if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", baseTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseTex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            if (normTex != null)
            {
                if (mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normTex);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normTex);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
            }

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static AnimatorController BuildOtterAnimatorController()
        {
            string fbxPath = $"{ModelsDir}/Otter_Waiter.fbx";
            if (!File.Exists(fbxPath)) return null;

            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            AnimationClip idleClip = clips.FirstOrDefault(c => c.name.Equals("Idle", StringComparison.OrdinalIgnoreCase))
                                     ?? clips.FirstOrDefault(c => c.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0);
            AnimationClip walkClip = clips.FirstOrDefault(c => c.name.Equals("Walk", StringComparison.OrdinalIgnoreCase))
                                     ?? clips.FirstOrDefault(c => c.name.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                                                  c.name.IndexOf("Carry", StringComparison.OrdinalIgnoreCase) < 0);
            AnimationClip carryClip = clips.FirstOrDefault(c => c.name.Equals("Walk_Carry", StringComparison.OrdinalIgnoreCase))
                                      ?? clips.FirstOrDefault(c => c.name.IndexOf("Carry", StringComparison.OrdinalIgnoreCase) >= 0);

            string ctrlPath = $"{AnimationsDir}/Otter_Waiter.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsCarrying", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle", new Vector3(240, 80, 0));
            AnimatorState stWalk = sm.AddState("Walk", new Vector3(520, 20, 0));
            AnimatorState stCarry = sm.AddState("Walk_Carry", new Vector3(520, 160, 0));

            stIdle.motion = idleClip;
            stWalk.motion = walkClip;
            stCarry.motion = carryClip != null ? carryClip : walkClip;
            sm.defaultState = stIdle;

            // Idle <-> Walk
            var t1 = stIdle.AddTransition(stWalk);
            t1.hasExitTime = false; t1.duration = 0.12f;
            t1.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");
            t1.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");

            var t2 = stWalk.AddTransition(stIdle);
            t2.hasExitTime = false; t2.duration = 0.12f;
            t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");

            // Idle <-> Walk_Carry
            var t3 = stIdle.AddTransition(stCarry);
            t3.hasExitTime = false; t3.duration = 0.12f;
            t3.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");

            var t4 = stCarry.AddTransition(stIdle);
            t4.hasExitTime = false; t4.duration = 0.12f;
            t4.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");
            t4.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");

            // Walk <-> Walk_Carry
            var t5 = stWalk.AddTransition(stCarry);
            t5.hasExitTime = false; t5.duration = 0.10f;
            t5.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");

            var t6 = stCarry.AddTransition(stWalk);
            t6.hasExitTime = false; t6.duration = 0.10f;
            t6.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");
            t6.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void BuildOtterPrefab(Material mat, AnimatorController ctrl)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/Otter_Waiter.fbx");
            if (src == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = "Otter_Waiter";
            AssignMaterialToRenderers(inst, mat);

            Animator anim = inst.GetComponentInChildren<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;

            OtterAnimatorBridge bridge = inst.AddComponent<OtterAnimatorBridge>();
            bridge.animator = anim;
            bridge.drinkSocket = FindDeep(inst.transform, "Drink_Socket");
            bridge.autoDetectMovement = true;

            PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabsDir}/Otter_Waiter.prefab");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        private static void BuildBearPrefab(Material mat)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/Bear_Customer.fbx");
            if (src == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = "Bear_Customer";
            AssignMaterialToRenderers(inst, mat);

            BearMoodController mood = inst.AddComponent<BearMoodController>();
            mood.targetRenderer = inst.GetComponentInChildren<Renderer>();
            mood.bearHappy = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/bear_happy.png");
            mood.bearImpatient = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/bear_impatient.png");
            mood.bearAngry = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/bear_angry.png");

            PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabsDir}/Bear_Customer.prefab");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        private static void BuildStaticPrefab(string name, Material mat)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/{name}.fbx");
            if (src == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = name;
            AssignMaterialToRenderers(inst, mat);

            PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabsDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        private static void AssignMaterialToRenderers(GameObject root, Material mat)
        {
            if (mat == null) return;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
