using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void ShowDetailModal(string iconKey, string title, List<string> lines)
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "ModalMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "DetailPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.22f);
            panel.anchorMax = new Vector2(0.92f, 0.78f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "Header");
            SetLayout(header, -1f, 72f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, iconKey, 58f);
            var titleText = AddText(header, title, 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(titleText.rectTransform, -1f, 68f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            foreach (var line in lines)
            {
                AddText(panel, line, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            }
        }

        private void ShowSimpleModal(string title, string body)
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "SimpleModalMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "SimpleModalPanel", PanelColor);
            panel.anchorMin = new Vector2(0.07f, 0.18f);
            panel.anchorMax = new Vector2(0.93f, 0.82f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 20, 20);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(panel, "Header");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            var titleText = AddText(header, title, 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(titleText.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            var bodyText = AddText(panel, body, 25, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            SetLayout(bodyText.rectTransform, -1f, -1f, 1f, 1f);
        }

        private void HideDetailModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(false);
        }

    }
}

