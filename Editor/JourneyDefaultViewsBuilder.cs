#if SONAT_ADDRESSABLES
using System.Collections.Generic;
using Sonat.Journey.UI;
using Sonat.UI;
using Sonat.User.Inventory;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sonat.Journey.Editor
{
    /// <summary>
    /// Package authoring: rebuilds the plain default views (no game art) in <c>Runtime.UI/Assets/Prefabs</c> and registers
    /// them in the package group at their contract addresses. Laid out in a 1440 × 3120 canvas, as the design.
    /// Games re-skin them with prefab variants instead of editing these.
    /// </summary>
    public static class JourneyDefaultViewsBuilder
    {
        public const string PrefabFolder = JourneyAddressablesSetup.PackageRoot + "/Prefabs";
        private const float HeaderHeight = 320f;
        private static readonly Color Ink = new Color32(0x53, 0x2C, 0x83, 0xFF);
        private static readonly Color Purple = new Color32(0x70, 0x41, 0xA4, 0xFF);
        private static readonly Color Lilac = new Color32(0xDD, 0xCC, 0xF2, 0xFF);
        private static readonly Color Paper = new Color32(0xF6, 0xE6, 0xC4, 0xFF);
        private static readonly Color Sky = new Color32(0x5B, 0xA4, 0xD9, 0xFF);
        private static readonly Color Gold = new Color32(0xFF, 0xD9, 0x6A, 0xFF);

        [MenuItem("Sonat/Journey/Rebuild Default Views (package authoring)")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(JourneyAddressablesSetup.PackageRoot))
                AssetDatabase.CreateFolder("Packages/com.sonat.journey/Runtime.UI", "Assets");
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder(JourneyAddressablesSetup.PackageRoot, "Prefabs");

            var entries = new List<(string guid, string address)>
            {
                Save(BuildMap(), "JourneyMapPopup", typeof(IJourneyMapPopup)),
                Save(BuildUnlocked(), "JourneyEpisodeUnlockedPopup", typeof(IJourneyEpisodeUnlockedPopup)),
                Save(BuildRewards(), "JourneyRewardsPopup", typeof(IJourneyRewardsPopup)),
                Save(BuildNewJourney(), "JourneyNewJourneyPopup", typeof(IJourneyNewJourneyPopup)),
            };
            JourneyAddressablesSetup.WritePackageGroup(entries);
            Debug.Log("[Sonat.Journey] Default views rebuilt.");
        }

        private static (string, string) Save(GameObject root, string name, System.Type contract)
        {
            var path = $"{PrefabFolder}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return (AssetDatabase.AssetPathToGUID(path), VariantAddress.Format(contract, null));
        }

        private static GameObject BuildMap()
        {
            var root = Root("JourneyMapPopup");
            var canvas = root.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1500;
            root.AddComponent<GraphicRaycaster>();
            var view = root.AddComponent<JourneyMapPopup>();

            Stretch(Img(root.transform, "Background", Paper).rectTransform);

            var scroll = Node(root.transform, "Scroll");
            Stretch(scroll, Vector2.zero, new Vector2(0f, -HeaderHeight));
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            var viewport = Img(scroll, "Viewport", Color.clear).rectTransform;
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Node(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 128, 480);
            layout.spacing = 160f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            var card = Card(content, "Card", 1f);

            var header = Img(root.transform, "Header", Sky).rectTransform;
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, HeaderHeight);
            var title = Text(header, "Title", "Journey", 110f, Color.white, new Vector2(0f, -60f), new Vector2(900f, 160f));
            var close = Img(header, "Close", new Color32(0xE8, 0x4A, 0x4A, 0xFF)).rectTransform;
            close.anchorMin = close.anchorMax = new Vector2(1f, 0.5f);
            close.anchoredPosition = new Vector2(-110f, -60f);
            close.sizeDelta = new Vector2(130f, 130f);
            var closeButton = close.gameObject.AddComponent<Button>();
            Text(close, "X", "X", 80f, Color.white, Vector2.zero, close.sizeDelta);

            Wire(view, ("m_Title", title), ("m_Close", closeButton), ("m_Scroll", scrollRect), ("m_Content", content),
                ("m_CardTemplate", card), ("m_Canvas", canvas));
            card.gameObject.SetActive(false);
            return root;
        }

        private static GameObject BuildUnlocked()
        {
            var root = Root("JourneyEpisodeUnlockedPopup");
            var view = root.AddComponent<JourneyEpisodeUnlockedPopup>();
            var (tap, title, hint) = Announcement(root.transform, 416f);
            var card = Card(root.transform, "Card", 1000f / 1088f);
            card.Rect.anchoredPosition = new Vector2(0f, 1560f - 1494f);
            Wire(view, ("m_TapArea", tap), ("m_Title", title), ("m_Hint", hint), ("m_Card", card));
            return root;
        }

        private static GameObject BuildRewards()
        {
            var root = Root("JourneyRewardsPopup");
            var view = root.AddComponent<JourneyRewardsPopup>();
            var (tap, title, hint) = Announcement(root.transform, 416f);
            var rewards = Node(root.transform, "Rewards", new Vector2(0f, 1560f - 1528f), new Vector2(1200f, 600f));
            var grid = Node(rewards, "Grid", Vector2.zero, rewards.sizeDelta);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(360f, 420f);
            gridLayout.spacing = new Vector2(40f, 40f);
            gridLayout.childAlignment = TextAnchor.MiddleCenter;
            var gridView = rewards.gameObject.AddComponent<ResourceAmountGridView>();
            Wire(gridView, ("layoutGroup", gridLayout));
            Wire(view, ("m_TapArea", tap), ("m_Title", title), ("m_Hint", hint), ("m_Rewards", gridView));
            return root;
        }

        private static GameObject BuildNewJourney()
        {
            var root = Root("JourneyNewJourneyPopup");
            var view = root.AddComponent<JourneyNewJourneyPopup>();
            var title = Text(root.transform, "Title", "Forest Retreat", 150f, Gold, Top(440f, 384f), new Vector2(1312f, 384f));
            var subtitle = Text(root.transform, "Subtitle", "New Journey unlocked!", 64f, Color.white, Top(676f, 112f),
                new Vector2(1120f, 112f));
            Img(root.transform, "Hero", Lilac, Top(1052f, 1000f), new Vector2(1000f, 1000f));

            var track = Img(root.transform, "Slide", Purple, Top(2384f, 224f), new Vector2(880f, 224f)).rectTransform;
            var slide = track.gameObject.AddComponent<JourneySlideToConfirm>();
            var handle = Img(track, "Handle", new Color32(0x7A, 0xD3, 0x3E, 0xFF)).rectTransform;
            handle.anchorMin = handle.anchorMax = new Vector2(0f, 0.5f);
            handle.sizeDelta = new Vector2(176f, 176f);
            handle.anchoredPosition = new Vector2(24f + 88f, 0f);
            var label = Text(track, "Label", "Slide to Explore", 64f, Color.white, new Vector2(88f, 0f), new Vector2(620f, 120f));
            Wire(slide, ("m_Track", track), ("m_Handle", handle), ("m_Label", label));
            Wire(view, ("m_Title", title), ("m_Subtitle", subtitle), ("m_Slide", slide));
            return root;
        }

        /// <summary>Dim, full-screen tap area, title at <paramref name="titleTop"/> and the hint at the design's 2540.</summary>
        private static (Button, TMP_Text, TMP_Text) Announcement(Transform root, float titleTop)
        {
            var tap = Img(root, "TapArea", Color.clear);
            Stretch(tap.rectTransform);
            var button = tap.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var title = Text(root, "Title", "Title", 150f, Gold, Top(titleTop, 384f), new Vector2(1312f, 384f));
            var hint = Text(root, "Hint", "Tap to continue", 80f, Color.white, Top(2540f, 160f), new Vector2(1120f, 160f));
            return (button, title, hint);
        }

        /// <summary>The design's card at 1088 × 985: frame, photo window, tint and padlock when locked, name and levels.</summary>
        private static JourneyEpisodeCardView Card(Transform parent, string name, float scale)
        {
            var frame = Img(parent, name, Purple, Vector2.zero, new Vector2(1088f, 985f)).rectTransform;
            frame.localScale = Vector3.one * scale;
            var view = frame.gameObject.AddComponent<JourneyEpisodeCardView>();
            Img(frame, "Face", Lilac, new Vector2(0f, 0f), new Vector2(1056f, 953f));
            var window = Node(frame, "PhotoWindow", new Vector2(0f, 120f), new Vector2(996f, 672f));
            window.gameObject.AddComponent<RectMask2D>();
            var photo = Img(window, "Photo", Color.white);
            Stretch(photo.rectTransform);
            var fitter = photo.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 996f / 672f;
            var tint = Img(window, "LockedTint", new Color(Purple.r, Purple.g, Purple.b, 0.55f));
            Stretch(tint.rectTransform);
            var padlock = Img(window, "Padlock", new Color32(0x9A, 0x9A, 0xA8, 0xFF), Vector2.zero, new Vector2(166f, 190f));
            var title = Text(frame, "Title", "Episode", 66f, Ink, new Vector2(0f, -300f), new Vector2(960f, 90f));
            var levels = Text(frame, "Levels", "Level 1–20", 48f, Ink, new Vector2(0f, -380f), new Vector2(960f, 64f));
            Wire(view, ("m_Photo", photo), ("m_Title", title), ("m_Levels", levels));
            WireArray(view, "m_Locked", tint.gameObject, padlock.gameObject);
            return view;
        }

        private static GameObject Root(string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)root.transform;
            Stretch(rect);
            return root;
        }

        /// <summary>Centre-anchored position of a box whose top edge is <paramref name="top"/> from the design's top.</summary>
        private static Vector2 Top(float top, float height) => new Vector2(0f, 1560f - top - height / 2f);

        private static RectTransform Node(Transform parent, string name, Vector2 position = default, Vector2 size = default)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Img(Transform parent, string name, Color color, Vector2 position = default, Vector2 size = default)
        {
            var image = Node(parent, name, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            Vector2 position, Vector2 box)
        {
            var label = Node(parent, name, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.5f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.zero);

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void Wire(Object target, params (string field, Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var property = serialized.FindProperty(field);
                if (property == null) Debug.LogError($"[Sonat.Journey] {target.GetType().Name} has no field {field}.");
                else property.objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
