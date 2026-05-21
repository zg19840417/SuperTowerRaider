using UnityEngine;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void ConfigureOverlayLayers()
        {
            ConfigureOverlayLayer(rewardFlightLayer, false, false);
            ConfigureOverlayLayer(modalLayer, false, false);
            ConfigureOverlayLayer(narrativeLayer, false, false);
            ConfigureOverlayLayer(tutorialLayer, true, true);
            ConfigureOverlayLayer(loginLayer, true, true);
            RefreshOverlayLayerOrder();
        }

        private CanvasGroup ConfigureOverlayLayer(RectTransform layer, bool interactable, bool blocksRaycasts)
        {
            if (layer == null)
            {
                return null;
            }

            var group = layer.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = layer.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = 1f;
            group.interactable = interactable;
            group.blocksRaycasts = blocksRaycasts;
            return group;
        }

        private void OpenModalLayer()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            ActivateModalLayer();
        }

        private void ActivateModalLayer()
        {
            if (modalLayer == null)
            {
                return;
            }

            modalLayer.gameObject.SetActive(true);
            ConfigureOverlayLayer(modalLayer, true, true);
            RefreshOverlayLayerOrder();
        }

        private void CloseModalLayer()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(false);
            ConfigureOverlayLayer(modalLayer, false, false);
            RefreshOverlayLayerOrder();
        }

        private void SetRewardFlightLayerVisible(bool visible)
        {
            if (rewardFlightLayer == null)
            {
                return;
            }

            rewardFlightLayer.gameObject.SetActive(visible);
            ConfigureOverlayLayer(rewardFlightLayer, false, false);
            RefreshOverlayLayerOrder();
        }

        private void RefreshOverlayLayerOrder()
        {
            rewardFlightLayer?.SetAsLastSibling();
            modalLayer?.SetAsLastSibling();
            narrativeLayer?.SetAsLastSibling();
            tutorialLayer?.SetAsLastSibling();
            loginLayer?.SetAsLastSibling();
        }
    }
}
