using EscapeUNIFRANZ.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.UI
{
    /// <summary>Presents the two routes offered after the introductory cinematic.</summary>
    [DisallowMultipleComponent]
    public sealed class StartRouteView : MonoBehaviour
    {
        [SerializeField] private Button campaignButton;
        [SerializeField] private Button tutorialButton;

        private GameFlowController controller;

        public Button DefaultButton => tutorialButton.interactable ? tutorialButton : campaignButton;

        public void Show(GameFlowController flow)
        {
            controller = flow;
            tutorialButton.interactable = flow.CanStartTutorial;
            gameObject.SetActive(true);
        }

        private void Awake()
        {
            campaignButton.onClick.AddListener(StartCampaign);
            tutorialButton.onClick.AddListener(StartTutorial);
        }

        private void OnDestroy()
        {
            campaignButton.onClick.RemoveListener(StartCampaign);
            tutorialButton.onClick.RemoveListener(StartTutorial);
        }

        private void StartCampaign() => controller.StartCampaign();
        private void StartTutorial() => controller.StartTutorial();
    }
}
