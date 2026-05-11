using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed class CardPortraitCoverFitter : MonoBehaviour
    {
        public Image Image;
        public bool TopAligned = true;
        public bool BottomAligned;
        public bool FitInside = true;
        public bool LogVisibleAreaSize;
        public string DebugLabel;
        public int RecommendedSourceWidth = 1024;

        private RectTransform rect;
        private RectTransform parentRect;
        private Vector2 loggedParentSize;
        private Vector2 loggedSpriteSize;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            parentRect = transform.parent as RectTransform;
            if (Image == null)
            {
                Image = GetComponent<Image>();
            }
        }

        private void LateUpdate()
        {
            if (Image == null || Image.sprite == null)
            {
                return;
            }

            if (rect == null)
            {
                rect = GetComponent<RectTransform>();
            }

            if (parentRect == null)
            {
                parentRect = transform.parent as RectTransform;
            }

            if (rect == null || parentRect == null)
            {
                return;
            }

            var parentSize = parentRect.rect.size;
            var spriteSize = Image.sprite.rect.size;
            if (parentSize.x <= 0f || parentSize.y <= 0f || spriteSize.x <= 0f || spriteSize.y <= 0f)
            {
                return;
            }

            LogSizeIfNeeded(parentSize, spriteSize);

            if (FitInside)
            {
                FitContain(parentSize, spriteSize);
            }
            else
            {
                FitCover(parentSize, spriteSize);
            }
        }

        private void FitContain(Vector2 parentSize, Vector2 spriteSize)
        {
            var parentRatio = parentSize.x / parentSize.y;
            var spriteRatio = spriteSize.x / spriteSize.y;
            if (spriteRatio > parentRatio)
            {
                var height = parentSize.x / spriteRatio;
                SetVerticalSize(height);
                return;
            }

            var width = parentSize.y * spriteRatio;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(width * -0.5f, 0f);
            rect.offsetMax = new Vector2(width * 0.5f, 0f);
        }

        private void FitCover(Vector2 parentSize, Vector2 spriteSize)
        {
            var parentRatio = parentSize.x / parentSize.y;
            var spriteRatio = spriteSize.x / spriteSize.y;
            if (spriteRatio > parentRatio)
            {
                var width = parentSize.y * spriteRatio;
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.offsetMin = new Vector2(width * -0.5f, 0f);
                rect.offsetMax = new Vector2(width * 0.5f, 0f);
                return;
            }

            var height = parentSize.x / spriteRatio;
            SetVerticalSize(height);
        }

        private void SetVerticalSize(float height)
        {
            if (BottomAligned)
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = new Vector2(0f, height);
                return;
            }

            rect.anchorMin = TopAligned ? new Vector2(0f, 1f) : new Vector2(0f, 0.5f);
            rect.anchorMax = TopAligned ? new Vector2(1f, 1f) : new Vector2(1f, 0.5f);
            rect.offsetMin = TopAligned ? new Vector2(0f, -height) : new Vector2(0f, height * -0.5f);
            rect.offsetMax = TopAligned ? Vector2.zero : new Vector2(0f, height * 0.5f);
        }

        private void LogSizeIfNeeded(Vector2 parentSize, Vector2 spriteSize)
        {
            if (!LogVisibleAreaSize)
            {
                return;
            }

            if (Approximately(loggedParentSize, parentSize) && Approximately(loggedSpriteSize, spriteSize))
            {
                return;
            }

            loggedParentSize = parentSize;
            loggedSpriteSize = spriteSize;

            var sourceWidth = Mathf.Max(1, RecommendedSourceWidth);
            var sourceHeight = Mathf.RoundToInt(sourceWidth * parentSize.y / parentSize.x);
            var label = string.IsNullOrWhiteSpace(DebugLabel) ? name : DebugLabel;
            Debug.Log(
                "[CardPortraitCoverFitter] "
                + label
                + " portraitMask.rect.size="
                + parentSize.x.ToString("0.##")
                + "x"
                + parentSize.y.ToString("0.##")
                + " sprite="
                + spriteSize.x.ToString("0.##")
                + "x"
                + spriteSize.y.ToString("0.##")
                + " recommend="
                + sourceWidth
                + "x"
                + sourceHeight
                + " mode="
                + (FitInside ? "FitInside" : "Cover")
                + " align="
                + (BottomAligned ? "Bottom" : TopAligned ? "Top" : "Center"));
        }

        private static bool Approximately(Vector2 left, Vector2 right)
        {
            return Mathf.Abs(left.x - right.x) < 0.01f && Mathf.Abs(left.y - right.y) < 0.01f;
        }
    }
}
