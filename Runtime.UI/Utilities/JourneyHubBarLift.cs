using System;
using Sonat.UI;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// Draws the hub's section bar above a full-screen journey window while it is open, so the map keeps the game's own
    /// navigation (as the design shows it) instead of covering it. The bar gets a canvas sorted at
    /// <paramref name="sortingOrder"/>, between the window and the popups opened over it, which still dim the bar.
    /// Disposing puts the bar back as it was.
    /// </summary>
    internal sealed class JourneyHubBarLift : IDisposable
    {
        private readonly SectionBar m_Bar;
        private readonly Canvas m_Canvas;
        private readonly GraphicRaycaster m_Raycaster;
        private readonly bool m_AddedCanvas;
        private readonly bool m_AddedRaycaster;
        private readonly bool m_OverrideSorting;
        private readonly int m_SortingOrder;
        private readonly Action<SectionId> m_OnClicked;

        private JourneyHubBarLift(SectionBar bar, int sortingOrder, Action<SectionId> onClicked)
        {
            m_Bar = bar;
            var go = bar.gameObject;
            m_Canvas = go.GetComponent<Canvas>();
            m_AddedCanvas = m_Canvas == null;
            if (m_AddedCanvas) m_Canvas = go.AddComponent<Canvas>();
            m_OverrideSorting = m_Canvas.overrideSorting;
            m_SortingOrder = m_Canvas.sortingOrder;
            m_Canvas.overrideSorting = true;
            m_Canvas.sortingOrder = sortingOrder;

            m_Raycaster = go.GetComponent<GraphicRaycaster>();
            m_AddedRaycaster = m_Raycaster == null;
            if (m_AddedRaycaster) m_Raycaster = go.AddComponent<GraphicRaycaster>();

            m_OnClicked = onClicked;
            if (m_OnClicked != null) m_Bar.Clicked += m_OnClicked;
        }

        /// <summary>Lifts the active section bar, or null when the scene has none.</summary>
        public static JourneyHubBarLift Raise(int sortingOrder, Action<SectionId> onClicked = null)
        {
            var bar = Object.FindFirstObjectByType<SectionBar>();
            return bar != null && bar.isActiveAndEnabled ? new JourneyHubBarLift(bar, sortingOrder, onClicked) : null;
        }

        public void Dispose()
        {
            if (m_Bar == null) return;
            if (m_OnClicked != null) m_Bar.Clicked -= m_OnClicked;
            // Immediately and raycaster first: the raycaster requires the canvas.
            if (m_AddedRaycaster && m_Raycaster != null) Object.DestroyImmediate(m_Raycaster);
            if (m_Canvas == null) return;
            if (m_AddedCanvas)
            {
                Object.DestroyImmediate(m_Canvas);
                return;
            }

            m_Canvas.overrideSorting = m_OverrideSorting;
            m_Canvas.sortingOrder = m_SortingOrder;
        }
    }
}
