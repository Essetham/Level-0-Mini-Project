using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace L0Demo.V14
{
    /// <summary>Forwards TMP link clicks in the story caption to vocabulary glosses.</summary>
    public class L0V14CaptionLinkHandler : MonoBehaviour, IPointerClickHandler
    {
        public TMP_Text text;
        public Action<string> onWordClick;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (text == null) return;
            Camera camera = null;
            var canvas = text.canvas;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                camera = eventData.pressEventCamera;
            int linkIndex = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, camera);
            if (linkIndex < 0 || linkIndex >= text.textInfo.linkCount) return;
            string id = text.textInfo.linkInfo[linkIndex].GetLinkID();
            if (!string.IsNullOrEmpty(id)) onWordClick?.Invoke(id);
        }
    }
}
