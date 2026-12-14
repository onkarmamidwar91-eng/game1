using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine.AI;
using Kurukshetra.Core;
using UnityEngine.UI;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Shared Editor helpers for instantiating Blender FBX models, UI canvases, and registering Build Settings scenes.
    /// </summary>
    public static class SceneBuildHelper
    {
        public static GameObject PlaceModel(string fbxName, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            string path = $"Assets/Art/Models/{fbxName}.fbx";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[Kurukshetra] Model not found at {path}; placing placeholder cube.");
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = fbxName + "_Placeholder";
                fallback.transform.SetPositionAndRotation(position, rotation);
                if (parent != null) fallback.transform.SetParent(parent, true);
                return fallback;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (Quaternion.Angle(instance.transform.localRotation, Quaternion.identity) > 1f)
            {
                var wrapper = new GameObject(fbxName);
                instance.transform.SetParent(wrapper.transform, false);
                instance = wrapper;
            }
            instance.transform.SetPositionAndRotation(position, rotation);
            if (parent != null) instance.transform.SetParent(parent, true);
            return instance;
        }

        public static Canvas CreateCanvas(string name = "UICanvas")
        {
            var obj = new GameObject(name);
            var canvas = obj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = obj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            obj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static EventSystem CreateEventSystem()
        {
            var obj = new GameObject("EventSystem");
            var es = obj.AddComponent<EventSystem>();
            obj.AddComponent<InputSystemUIInputModule>();
            return es;
        }

        public static Font GetReleaseFont(bool bold = false)
        {
            string primary = bold ? "Assets/Art/Fonts/PalatinoBold.ttf" : "Assets/Art/Fonts/Palatino.ttf";
            Font f = AssetDatabase.LoadAssetAtPath<Font>(primary);
            if (f == null) f = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Palatino.ttf");
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        public static void ApplyFrame(Image img, string frameSpritePath, Color fallbackColor, bool sliced = true)
        {
            if (img == null) return;
            Sprite sp = LoadSprite(frameSpritePath);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                if (sliced)
                {
                    img.pixelsPerUnitMultiplier = frameSpritePath.Contains("Frame_Button") ? 2.2f : 1.7f;
                }
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        public static Image CreateFullScreenBackdrop(Transform parent, string spritePath, Color tint)
        {
            Sprite sp = LoadSprite(spritePath);
            if (sp == null) return null;

            var obj = new GameObject("Backdrop_" + sp.name);
            obj.transform.SetParent(parent, false);
            obj.transform.SetAsFirstSibling();
            var img = obj.AddComponent<Image>();
            img.sprite = sp;
            img.color = tint;
            img.raycastTarget = false;
            var rect = img.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var fitter = obj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sp.rect.height > 0f ? (sp.rect.width / sp.rect.height) : (16f / 9f);
            return img;
        }

        public static Image CreatePortraitMedallion(Transform parent, string name, string initialPortraitPath, Vector2 anchor, Vector2 anchoredPos, float size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(size, size);

            var bgObj = new GameObject("PortraitBg");
            bgObj.transform.SetParent(root.transform, false);
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.06f, 0.04f, 0.90f);
            bgImg.rectTransform.anchorMin = new Vector2(0.08f, 0.08f);
            bgImg.rectTransform.anchorMax = new Vector2(0.92f, 0.92f);
            bgImg.rectTransform.offsetMin = Vector2.zero;
            bgImg.rectTransform.offsetMax = Vector2.zero;

            var pObj = new GameObject("PortraitImage");
            pObj.transform.SetParent(root.transform, false);
            var pImg = pObj.AddComponent<Image>();
            pImg.preserveAspect = true;
            pImg.sprite = LoadSprite(initialPortraitPath);
            pImg.enabled = pImg.sprite != null;
            pImg.rectTransform.anchorMin = new Vector2(0.10f, 0.10f);
            pImg.rectTransform.anchorMax = new Vector2(0.90f, 0.90f);
            pImg.rectTransform.offsetMin = Vector2.zero;
            pImg.rectTransform.offsetMax = Vector2.zero;

            var frameObj = new GameObject("PortraitFrame");
            frameObj.transform.SetParent(root.transform, false);
            var fImg = frameObj.AddComponent<Image>();
            fImg.raycastTarget = false;
            ApplyFrame(fImg, "Assets/Art/UI/Frames/Frame_Portrait.png", new Color(0.85f, 0.65f, 0.22f, 0.95f), false);
            fImg.rectTransform.anchorMin = Vector2.zero;
            fImg.rectTransform.anchorMax = Vector2.one;
            fImg.rectTransform.offsetMin = Vector2.zero;
            fImg.rectTransform.offsetMax = Vector2.zero;

            return pImg;
        }

        public static void ConfigureArtImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            bool anyChanged = false;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool dirty = false;
                if (path.StartsWith("Assets/Art/Textures/") && path.Contains("Tex_Normal_"))
                {
                    if (ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        dirty = true;
                    }
                }
                else if (path.StartsWith("Assets/Art/UI/"))
                {
                    if (ti.textureType != TextureImporterType.Sprite)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        dirty = true;
                    }
                    if (ti.spriteImportMode != SpriteImportMode.Single)
                    {
                        ti.spriteImportMode = SpriteImportMode.Single;
                        dirty = true;
                    }
                    if (!ti.alphaIsTransparency)
                    {
                        ti.alphaIsTransparency = true;
                        dirty = true;
                    }

                    Vector4 desiredBorder = Vector4.zero;
                    if (path.EndsWith("Frame_Button.png")) desiredBorder = new Vector4(36f, 36f, 36f, 36f);
                    else if (path.EndsWith("Frame_Panel.png")) desiredBorder = new Vector4(56f, 56f, 56f, 56f);
                    else if (path.EndsWith("Frame_Dialogue.png")) desiredBorder = new Vector4(64f, 56f, 64f, 56f);

                    if (desiredBorder != Vector4.zero && ti.spriteBorder != desiredBorder)
                    {
                        ti.spriteBorder = desiredBorder;
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    ti.SaveAndReimport();
                    anyChanged = true;
                }
            }

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Models" });
            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;
                if (mi.materialSearch != ModelImporterMaterialSearch.Everywhere)
                {
                    mi.materialSearch = ModelImporterMaterialSearch.Everywhere;
                    mi.SaveAndReimport();
                    anyChanged = true;
                }
            }

            if (anyChanged) AssetDatabase.Refresh();
        }

        public static Text CreateText(Transform parent, string name, string content, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, int fontSize = 26, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = GetReleaseFont(fontSize >= 28);
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = new Color(0.97f, 0.90f, 0.72f, 1f);

            var outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.03f, 0.02f, 0.85f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            var shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.88f);
            shadow.effectDistance = new Vector2(2f, -2f);

            var rect = txt.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return txt;
        }

        public static Button CreateButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            ApplyFrame(img, "Assets/Art/UI/Frames/Frame_Button.png", new Color(0.24f, 0.14f, 0.09f, 0.94f), true);
            var btn = obj.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.12f, 0.92f, 1f);
            colors.selectedColor = new Color(1.32f, 1.16f, 0.88f, 1f);
            colors.pressedColor = new Color(0.80f, 0.66f, 0.52f, 1f);
            btn.colors = colors;

            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Text txt = CreateText(obj.transform, "Label", label, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24, TextAnchor.MiddleCenter);
            txt.font = GetReleaseFont(true);
            txt.rectTransform.offsetMin = new Vector2(16f, 6f);
            txt.rectTransform.offsetMax = new Vector2(-16f, -6f);
            return btn;
        }

        public static Slider CreateSlider(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color fillColor)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var bgObj = new GameObject("Background");
            bgObj.transform.SetParent(root.transform, false);
            var bg = bgObj.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.10f, 0.09f, 0.85f);
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(root.transform, false);
            var faRect = fillArea.AddComponent<RectTransform>();
            faRect.anchorMin = Vector2.zero;
            faRect.anchorMax = Vector2.one;
            faRect.offsetMin = new Vector2(4f, 4f);
            faRect.offsetMax = new Vector2(-4f, -4f);

            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            var fillImg = fillObj.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = Vector2.one;
            fillImg.rectTransform.offsetMin = Vector2.zero;
            fillImg.rectTransform.offsetMax = Vector2.zero;

            var slider = root.AddComponent<Slider>();
            slider.interactable = false;
            slider.fillRect = fillImg.rectTransform;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        public static void SaveAndRegisterScene(Scene scene, string scenePath)
        {
            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);

            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == scenePath))
            {
                list.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        public static void EnsureMeshColliders(GameObject root)
        {
            if (root == null) return;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }

        public static void BakeNavMesh(GameObject root, bool renderMeshes = true)
        {
            if (root == null) return;
            NavMeshSurface surface = root.GetComponent<NavMeshSurface>();
            if (surface == null) surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = renderMeshes ? NavMeshCollectGeometry.RenderMeshes : NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
        }

        public static void AddSceneMusic(string clipAssetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipAssetPath);
            if (clip == null) return;
            var obj = new GameObject("SceneMusic");
            SceneMusicPlayer player = obj.AddComponent<SceneMusicPlayer>();
            var so = new SerializedObject(player);
            so.FindProperty("musicTrack").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void EnsureTags(params string[] requiredTags)
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0) return;

            var tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            if (tagsProp == null) return;

            foreach (string tag in requiredTags)
            {
                bool found = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    int idx = tagsProp.arraySize;
                    tagsProp.InsertArrayElementAtIndex(idx);
                    tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
