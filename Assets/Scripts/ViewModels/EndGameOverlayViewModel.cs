using System;

public class EndGameOverlayViewModel : IViewModel
{
    #region Observable Properties
    public ObservableProperty<string> SubtitleTextString {get; private set;} = new();
    public ObservableProperty<bool> ShowOverlayView {get; private set;} = new();
    #endregion

    #region Properties
    public Action PlayAgainCallback {get; set;}
    #endregion
    
    #region Public Functions
    public EndGameOverlayViewModel(string subtitleTextString, bool showView = true, Action playAgainCallback = null)
    {
        PlayAgainCallback = playAgainCallback;

        SetSubtitleText(subtitleTextString);
        SetShowOverlayView(showView);
    }
    
    public void SetSubtitleText(string subtitleString)
    {
        SubtitleTextString.SetAsMutable(subtitleString);
    }

    public void SetShowOverlayView(bool showView)
    {
        ShowOverlayView.SetAsMutable(showView);
    }
    #endregion
}