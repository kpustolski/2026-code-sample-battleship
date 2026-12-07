using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TileView : MonoBehaviour, IViewModelReceiver<TileViewModel>
{
    #region Unity References
    [Header("Asset References")]
    [SerializeField]
    private CanvasGroup _coverCanvasGroupComponent;
    [SerializeField]
    private Image _shipBackgroundComponent;
    [SerializeField]
    private Image _shipImageComponent;
    [SerializeField]
    private Button _buttonComponent;
    #endregion

    #region Private Variables
    private TileViewModel _tileViewModel;
    #endregion

    #region Public Variables
    public TileViewModel ViewModel => _tileViewModel;
    #endregion

    #region Unity Overrides
    private void OnEnable()
    {
        if (_buttonComponent != null)
        {
            _buttonComponent.onClick.AddListener(OnTileClicked);   
        }
    }

    private void OnDisable()
    {
        if (_buttonComponent != null)
        {
            _buttonComponent.onClick.RemoveListener(OnTileClicked);   
        }
    }
    #endregion

    #region IViewModelReceiver Functions
    public void SetViewModel(TileViewModel viewModel)
    {
        UnSubscribeToViewModel(_tileViewModel);
        _tileViewModel = viewModel;
        SubscribeToViewModel(_tileViewModel);
    }
    #endregion

    #region Subscription Functions
    private void SubscribeToViewModel(TileViewModel viewModel)
    {
        if (viewModel == null)
        {
            return;   
        }

        viewModel.DebugColor.Subscribe(OnColorChange);
        viewModel.Sprite.Subscribe(OnShipSpriteChange);
        viewModel.IsButtonInteractable.Subscribe(OnIsButtonInteractableChange);
        viewModel.CoverCanvasGroupAlpha.Subscribe(OnCoverCanvasGroupAlphaChange);
    }

    private void UnSubscribeToViewModel(TileViewModel viewModel)
    {
        if (viewModel == null)
        {
            return;   
        }

        viewModel.DebugColor.Unsubscribe(OnColorChange);
        viewModel.Sprite.Unsubscribe(OnShipSpriteChange);
        viewModel.IsButtonInteractable.Unsubscribe(OnIsButtonInteractableChange);
        viewModel.CoverCanvasGroupAlpha.Unsubscribe(OnCoverCanvasGroupAlphaChange);
    }
    #endregion

    #region Subscription Callbacks
    // TODO: Determine whether to keep this or not.
    private void OnColorChange(Color _, Color newValue)
    {
        if (_shipBackgroundComponent == null)
            return;
        
        _shipBackgroundComponent.color = newValue;
    }

    private void OnShipSpriteChange(Sprite _, Sprite newValue)
    {
        _shipImageComponent.sprite = newValue;
    }

    private void OnIsButtonInteractableChange(bool _, bool newValue)
    {
        if (_buttonComponent == null)
        {
            return;
        }

        _buttonComponent.interactable = newValue;
    }

    private void OnCoverCanvasGroupAlphaChange(float _, float newValue)
    {
        if (_coverCanvasGroupComponent == null)
        {
            return;
        }

        _coverCanvasGroupComponent.alpha = newValue;
    }

    private void OnTileClicked()
    {
        // Uncover the tile
        _tileViewModel.SetCoverImageAlpha(0.0f);
        // Make sure the button is disabled so the player cannot select it again.
        _tileViewModel.SetIsButtonInteractable(false);
        // Check to see if a ship was hit.
        bool shipHit = _tileViewModel.CheckForShipHit();

        if (shipHit)
        {
            // TODO: Do something fancy.
        }
    }
    #endregion
}