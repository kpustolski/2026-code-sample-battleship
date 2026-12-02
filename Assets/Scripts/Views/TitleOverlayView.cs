using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TitleOverlayView : MonoBehaviour, IOverlayView, IViewModelReceiver<TitleOverlayViewModel>
{
    #region Unity References
    [Header("Asset References")]
    [SerializeField]
    private Button _playButton;
    #endregion

    #region Properties
    public TitleOverlayViewModel ViewModel {get; private set;}
    #endregion

    #region IViewModelReceiver Functions
    public void SetViewModel(TitleOverlayViewModel viewModel)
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
    private void SubscribeToViewModel(TitleOverlayViewModel viewModel)
    {
        if (viewModel == null)
        {
            return;
        }

        viewModel.ShowOverlayView.Subscribe(OnShowOverlayViewChange);
    }

    private void UnsubscribeToViewModel(TitleOverlayViewModel viewModel)
    {
        if (viewModel == null)
        {
            return;
        }

        viewModel.ShowOverlayView.Unsubscribe(OnShowOverlayViewChange);
    }

    private void SubscribeToButtonCallbacks()
    {
        if (_playButton != null)
        {
            _playButton.onClick.AddListener(OnPlayButtonClicked);   
        }
    }

    private void UnsubscribeToButtonCallbacks()
    {
        if (_playButton != null)
        {
            _playButton.onClick.RemoveListener(OnPlayButtonClicked);
        }
    }
    #endregion

    #region Subscription Callbacks
    private void OnShowOverlayViewChange(bool _, bool newValue)
    {
        if (gameObject == null)
        {
            return;
        }

        gameObject.SetActive(newValue);
    }

    private void OnPlayButtonClicked()
    {
        if (ViewModel == null)
        {
            return;
        }

        ViewModel.SetShowOverlayView(false);
    }
    #endregion
}