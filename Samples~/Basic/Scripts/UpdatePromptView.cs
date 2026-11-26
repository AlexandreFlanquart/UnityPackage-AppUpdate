using MyUnityPackage.AppUpdate;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyUnityPackage.AppUpdate.Samples
{
    /// <summary>
    /// Example update prompt wired to <see cref="AppUpdateChecker"/> events: blocking prompt when the update is
    /// required, dismissible prompt when optional, retry prompt when a blocking check fails, flexible download
    /// progress and the restart button. Copy and restyle it for your game.
    /// </summary>
    public sealed class UpdatePromptView : MonoBehaviour
    {
        private const string RequiredMessage = "A new version is required to keep playing.";
        private const string OptionalMessage = "A new version is available.";
        private const string CheckFailedMessage = "Could not check for updates. An internet connection is required.";
        private const string DownloadedMessage = "The update is ready. Restart to install it.";

        [Tooltip("The checker whose events drive this prompt.")]
        [SerializeField] private AppUpdateChecker checker;

        [Tooltip("Panel shown and hidden by the prompt.")]
        [SerializeField] private GameObject panel;

        [SerializeField] private TextMeshProUGUI messageText;

        [Tooltip("Update, or Retry after a failed blocking check.")]
        [SerializeField] private Button updateButton;

        [SerializeField] private TextMeshProUGUI updateButtonLabel;

        [Tooltip("Hidden when the update is required.")]
        [SerializeField] private Button laterButton;

        [Tooltip("Flexible update download progress.")]
        [SerializeField] private Slider progressSlider;

        [Tooltip("Installs a downloaded flexible update.")]
        [SerializeField] private Button restartButton;

        private bool _retryMode;

        private void Awake()
        {
            panel.SetActive(false);
            updateButton.onClick.AddListener(OnUpdateClicked);
            laterButton.onClick.AddListener(Hide);
            restartButton.onClick.AddListener(checker.CompleteFlexibleUpdate);
        }

        private void OnEnable()
        {
            checker.UpdateRequired += OnUpdateRequired;
            checker.UpdateAvailable += OnUpdateAvailable;
            checker.CheckFailed += OnCheckFailed;
            checker.DownloadProgress += OnDownloadProgress;
            checker.DownloadCompleted += OnDownloadCompleted;
            checker.UpdateCanceled += OnUpdateCanceled;
        }

        private void OnDisable()
        {
            checker.UpdateRequired -= OnUpdateRequired;
            checker.UpdateAvailable -= OnUpdateAvailable;
            checker.CheckFailed -= OnCheckFailed;
            checker.DownloadProgress -= OnDownloadProgress;
            checker.DownloadCompleted -= OnDownloadCompleted;
            checker.UpdateCanceled -= OnUpdateCanceled;
        }

        private void OnUpdateRequired() => ShowUpdate(true);

        private void OnUpdateAvailable() => ShowUpdate(false);

        private void OnCheckFailed(bool blocking)
        {
            // A non-blocking failure is silent: the player keeps playing.
            if (!blocking) return;

            _retryMode = true;
            Show(CheckFailedMessage, "Retry", false);
        }

        private void OnDownloadProgress(float progress)
        {
            progressSlider.gameObject.SetActive(true);
            progressSlider.value = progress;
            updateButton.interactable = false;
        }

        private void OnDownloadCompleted()
        {
            _retryMode = false;
            Show(DownloadedMessage, null, false);
            progressSlider.gameObject.SetActive(false);
            restartButton.gameObject.SetActive(true);
        }

        private void OnUpdateCanceled()
        {
            // The store dialog was dismissed: a required update must not be skippable.
            if (checker.Requirement == UpdateRequirement.Required)
                ShowUpdate(true);
            else
                Hide();
        }

        private void ShowUpdate(bool required)
        {
            _retryMode = false;
            Show(required ? RequiredMessage : OptionalMessage, "Update", !required);
        }

        private void Show(string message, string updateLabel, bool allowLater)
        {
            messageText.text = message;
            updateButton.gameObject.SetActive(updateLabel != null);
            updateButton.interactable = true;
            if (updateLabel != null)
                updateButtonLabel.text = updateLabel;
            laterButton.gameObject.SetActive(allowLater);
            progressSlider.gameObject.SetActive(false);
            restartButton.gameObject.SetActive(false);
            panel.SetActive(true);
        }

        private void Hide()
        {
            panel.SetActive(false);
        }

        private async void OnUpdateClicked()
        {
            if (_retryMode)
            {
                Hide();
                await checker.CheckAsync();
                return;
            }

            checker.StartUpdate();
        }
    }
}
