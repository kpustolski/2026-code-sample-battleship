using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndGameOverlayView : MonoBehaviour, IOverlayView, IViewModelReceiver<EndGameOverlayViewModel>
{
    #region Unity References
    [Header("Asset References")]
    [SerializeField]
    private TextMeshProUGUI _subtitleText;
    [SerializeField]
    private Button _playAgainButton;
    [SerializeField]
    private Button _seeResultsButton;
    #endregion

    #region Properties
    public EndGameOverlayViewModel ViewModel {get; private set;}
    #endregion

    #region IViewModelReceiver Functions
    public void SetViewModel(EndGameOverlayViewModel viewModel)
    {
        UnsubscribeToViewModel(ViewModel);
        ViewModel = viewModel;
        SubscribeToViewModel(ViewModel);

        // First unsubscribe button callbacks to avoid any
        // duplicate assignments to the OnClick listener.
        // Then subscribe once more.
        UnsubscribeToButtonCallbacks();
        SubscribeToButtonCallbacks();
    }
    #endregion

    #region Subscription Functions
    private void SubscribeToViewModel(EndGameOverlayViewModel viewModel)
    {
        if (viewModel == null)
        {
            return;
        }

        viewModel.ShowOverlayView.Subscribe(OnShowOverlayViewChange);
        viewModel.SubtitleTextString.Subscribe(OnSubtitleTextStringChange);
    }

    private void UnsubscribeToViewModel(EndGameOverlayViewModel viewModel)
    {
        if (viewModel == null)
        {
            return;
        }

        viewModel.ShowOverlayView.Unsubscribe(OnShowOverlayViewChange);
        viewModel.SubtitleTextString.Unsubscribe(OnSubtitleTextStringChange);
    }

    private void SubscribeToButtonCallbacks()
    {
        if (_playAgainButton != null)
        {
            _playAgainButton.onClick.AddListener(OnPlayAgainButtonClicked);   
        }

        if (_seeResultsButton != null)
        {
            _seeResultsButton.onClick.AddListener(OnSeeResultsButtonClicked);
        }
    }

    private void UnsubscribeToButtonCallbacks()
    {
        if (_playAgainButton != null)
        {
            _playAgainButton.onClick.RemoveListener(OnPlayAgainButtonClicked);
        }

        if (_seeResultsButton != null)
        {
            _seeResultsButton.onClick.RemoveListener(OnSeeResultsButtonClicked);
        }
    }
    #endregion

    #region Subscription Callbacks

    private void OnSubtitleTextStringChange(string _, string newValue)
    {
        _subtitleText.text = newValue;
    }

    private void OnShowOverlayViewChange(bool _, bool newValue)
    {
        if (gameObject == null)
        {
            return;
        }

        gameObject.SetActive(newValue);
    }

    private void OnPlayAgainButtonClicked()
    {
        if (ViewModel == null)
        {
            return;
        }

        ViewModel.SetShowOverlayView(false);
        ViewModel.PlayAgainCallback?.Invoke();
    }
    private void OnSeeResultsButtonClicked()
    {
        if (ViewModel == null)
        {
            return;
        }

        ViewModel.SetShowOverlayView(false);
    }
    #endregion
}