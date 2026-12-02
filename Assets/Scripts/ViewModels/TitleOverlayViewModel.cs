using System;

public class TitleOverlayViewModel : IViewModel
{
    #region Observable Properties
    public ObservableProperty<bool> ShowOverlayView = new();
    #endregion
    
    #region Public Functions
    public TitleOverlayViewModel(bool showView = true)
    {
        SetShowOverlayView(showView);
    }

    public void SetShowOverlayView(bool showView)
    {
        ShowOverlayView.SetAsMutable(showView);
    }
    #endregion
}