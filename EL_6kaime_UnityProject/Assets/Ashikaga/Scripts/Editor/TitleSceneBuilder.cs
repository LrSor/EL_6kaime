using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ashikaga.Title.EditorTools
{
    /// <summary>
    /// メニュー「Tools/Ashikaga/Build Title Scene」で SCN_Title にタイトル画面の UI 一式を構築する。
    /// 何度実行しても、このツールが作ったオブジェクトだけを作り直す（Start 先のシーン設定は引き継ぐ）。
    /// </summary>
    public static class TitleSceneBuilder
    {
        private const string ScenePath = "Assets/Ashikaga/Scene/SCN_Title.unity";
        private const string TextureDir = "Assets/Ashikaga/Textures/";
        private const string BgmPath = "Assets/Ashikaga/Audio/BGM_Title.mp3";
        private const string StartTexture = "TitleText1.png";
        private const string ExitTexture = "TitleText2.png";

        // 背景のコマと表示秒数（手本動画から計測。最後のコマはボタンが出るまでの待ち時間）
        private static readonly string[] BackgroundTextures =
        {
            "TitleImage1.jpg", "TitleImage2.jpg", "TitleImage3.jpg", "TitleImage4.jpg", "TitleImage5.jpg",
        };
        private static readonly float[] BackgroundDurations = { 0.5f, 0.5f, 0.35f, 0.55f, 0.7f };
        private const int BgmFrameIndex = 4; // TitleImage5（「壁画」）

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // ボタン画像の表示倍率（PNG のピクセル → UI 単位）と、右下基準の配置（手本動画から計測）
        private const float ButtonGraphicScale = 0.22f;
        private static readonly Vector2 StartButtonPosition = new Vector2(-361f, 261f);
        private static readonly Vector2 ExitButtonPosition = new Vector2(-361f, 107f);
        private static readonly Vector2 HitAreaPadding = new Vector2(30f, 10f); // 縦は Start と Exit の判定が重ならない値に

        private const string CanvasName = "Canvas";
        private const string EventSystemName = "EventSystem";
        private const string ControllerName = "TitleController";
        private static readonly string[] GeneratedRootNames = { CanvasName, EventSystemName, ControllerName };

        private const int UILayer = 5;

        [MenuItem("Tools/Ashikaga/Build Title Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var backgroundSprites = new Sprite[BackgroundTextures.Length];
            for (int i = 0; i < BackgroundTextures.Length; i++)
            {
                backgroundSprites[i] = LoadSprite(TextureDir + BackgroundTextures[i]);
                if (backgroundSprites[i] == null) return;
            }
            Sprite startSprite = LoadSprite(TextureDir + StartTexture);
            Sprite exitSprite = LoadSprite(TextureDir + ExitTexture);
            if (startSprite == null || exitSprite == null) return;

            var bgm = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmPath);
            if (bgm == null)
            {
                Debug.LogError($"[TitleSceneBuilder] BGM が見つかりません: {BgmPath}");
                return;
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 以前に生成したものを削除（Start 先の設定は退避して引き継ぐ）
            SerializedObject previousMenu = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == ControllerName && root.TryGetComponent(out TitleMenu oldMenu))
                {
                    previousMenu = new SerializedObject(oldMenu);
                }
            }
            Object previousStartScene = previousMenu?.FindProperty("startScene")?.objectReferenceValue;
            string previousStartSceneName = previousMenu?.FindProperty("startSceneName")?.stringValue ?? "";

            foreach (var root in scene.GetRootGameObjects())
            {
                if (Array.IndexOf(GeneratedRootNames, root.name) >= 0)
                {
                    Object.DestroyImmediate(root);
                }
            }

            // EventSystem（新 Input System 用）
            var eventSystemGo = new GameObject(EventSystemName, typeof(EventSystem));
            var inputModule = ObjectFactory.AddComponent<InputSystemUIInputModule>(eventSystemGo);
            if (inputModule.actionsAsset == null)
            {
                Debug.LogWarning("[TitleSceneBuilder] InputSystemUIInputModule に既定のアクションが設定されませんでした。Inspector で確認してください。");
            }

            // Canvas
            var canvasGo = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = UILayer;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 背景（画面比率が違っても歪まず全面を覆う）
            var backgroundRect = CreateUIObject("Background", canvasGo.transform);
            backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
            backgroundRect.sizeDelta = ReferenceResolution;
            var backgroundImage = backgroundRect.gameObject.AddComponent<Image>();
            backgroundImage.sprite = backgroundSprites[0];
            backgroundImage.raycastTarget = false;
            var fitter = backgroundRect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = backgroundSprites[0].rect.width / backgroundSprites[0].rect.height;

            // ボタン群
            var buttonsRect = CreateUIObject("Buttons", canvasGo.transform);
            Stretch(buttonsRect);
            var startButton = CreateTextButton("StartButton", buttonsRect, startSprite, TextureDir + StartTexture, StartButtonPosition);
            var exitButton = CreateTextButton("ExitButton", buttonsRect, exitSprite, TextureDir + ExitTexture, ExitButtonPosition);
            buttonsRect.gameObject.SetActive(false); // TitleSequence が演出後に表示する

            // コントローラー
            var controllerGo = new GameObject(ControllerName);
            var audioSource = controllerGo.AddComponent<AudioSource>();
            audioSource.clip = bgm;
            audioSource.playOnAwake = false;
            audioSource.loop = true;

            var sequence = controllerGo.AddComponent<TitleSequence>();
            var sequenceSo = new SerializedObject(sequence);
            sequenceSo.FindProperty("background").objectReferenceValue = backgroundImage;
            var framesProp = sequenceSo.FindProperty("frames");
            framesProp.arraySize = backgroundSprites.Length;
            for (int i = 0; i < backgroundSprites.Length; i++)
            {
                var element = framesProp.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("sprite").objectReferenceValue = backgroundSprites[i];
                element.FindPropertyRelative("duration").floatValue = BackgroundDurations[i];
            }
            sequenceSo.FindProperty("bgmFrameIndex").intValue = BgmFrameIndex;
            sequenceSo.FindProperty("bgmSource").objectReferenceValue = audioSource;
            sequenceSo.FindProperty("buttonsRoot").objectReferenceValue = buttonsRect.gameObject;
            sequenceSo.ApplyModifiedPropertiesWithoutUndo();

            var menu = controllerGo.AddComponent<TitleMenu>();
            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("startButton").objectReferenceValue = startButton;
            menuSo.FindProperty("exitButton").objectReferenceValue = exitButton;
            menuSo.FindProperty("startScene").objectReferenceValue = previousStartScene;
            menuSo.FindProperty("startSceneName").stringValue = previousStartSceneName;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = controllerGo;
            Debug.Log("[TitleSceneBuilder] SCN_Title を構築しました。TitleController の TitleMenu で Start 先のシーンを設定してください。");
        }

        /// <summary>
        /// 透明な当たり判定（文字の範囲のみ）を親に、PNG 全体を表示する画像を子に持つボタンを作る。
        /// </summary>
        private static Button CreateTextButton(string name, Transform parent, Sprite sprite, string texturePath, Vector2 position)
        {
            // インポート時の縮小（Max Size）に左右されないよう、元 PNG のピクセルサイズを基準にする
            if (!TryGetOpaqueBounds(texturePath, out Vector2 textureSize, out RectInt opaque))
            {
                textureSize = new Vector2(sprite.texture.width, sprite.texture.height);
                opaque = new RectInt(0, 0, sprite.texture.width, sprite.texture.height);
            }

            var buttonRect = CreateUIObject(name, parent);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, 0f); // 右下基準
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = position;
            buttonRect.sizeDelta = new Vector2(opaque.width, opaque.height) * ButtonGraphicScale + HitAreaPadding;

            var hitImage = buttonRect.gameObject.AddComponent<Image>();
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            hitImage.raycastTarget = true;

            var graphicRect = CreateUIObject("Graphic", buttonRect);
            graphicRect.anchorMin = graphicRect.anchorMax = new Vector2(0.5f, 0.5f);
            // 文字の中心をピボットにして親の中心へ合わせる（拡大も文字の中心から行われる）
            graphicRect.pivot = new Vector2(opaque.center.x / textureSize.x, opaque.center.y / textureSize.y);
            graphicRect.anchoredPosition = Vector2.zero;
            graphicRect.sizeDelta = textureSize * ButtonGraphicScale;
            var graphicImage = graphicRect.gameObject.AddComponent<Image>();
            graphicImage.sprite = sprite;
            graphicImage.raycastTarget = false;

            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphicImage;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = Color.white;
            button.colors = colors;

            var hover = buttonRect.gameObject.AddComponent<ButtonHoverScale>();
            var hoverSo = new SerializedObject(hover);
            hoverSo.FindProperty("target").objectReferenceValue = graphicRect;
            hoverSo.ApplyModifiedPropertiesWithoutUndo();

            return button;
        }

        /// <summary>元 PNG のサイズと、不透明部分の範囲（左下原点のピクセル座標）を求める。</summary>
        private static bool TryGetOpaqueBounds(string texturePath, out Vector2 size, out RectInt bounds)
        {
            size = Vector2.zero;
            bounds = default;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(texturePath))) return false;

                Color32[] pixels = tex.GetPixels32();
                int w = tex.width, h = tex.height;
                size = new Vector2(w, h);
                int minX = w, minY = h, maxX = -1, maxY = -1;
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        if (pixels[row + x].a < 25) continue;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
                bounds = maxX < 0
                    ? new RectInt(0, 0, w, h)
                    : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                return true;
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            if (sprite == null) Debug.LogError($"[TitleSceneBuilder] Sprite を読み込めません: {path}");
            return sprite;
        }

        private static RectTransform CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
