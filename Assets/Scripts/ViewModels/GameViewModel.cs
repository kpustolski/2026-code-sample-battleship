
using System;
using System.Collections.Generic;
using System.Linq;

public class GameViewModel : IViewModel
{
    #region Observable Properties
    public ObservableList<Point> OccupiedPointList {get; private set;} = new();
    public ObservableList<ShipDto> ShipDtoList {get; private set;} = new();
    public ObservableProperty<int> TotalAttemptsLeft {get; private set;} = new();
    public ObservableProperty<bool> IsContinueButtonActive {get; private set;} = new();
    #endregion

    #region Properties
    public Id<GameMode> GameModeId => _gameModeId;
    public List<Point> PointMap => _gameManager.PointMap;
    public List<ShipDto> StartingShipDtoList => _gameManager.StartingShipDtoList;
    public Action ContinueButtonCallback {get; private set;}
    #endregion

    #region Observable Properties
    private IGameManager _gameManager;
    private Id<GameMode> _gameModeId;
    #endregion

    #region Public Functions
    public GameViewModel(IGameManager gameManager, bool isContinueButtonActive = false, Action continueButtonCallback = null)
    {
        _gameManager = gameManager;

        ContinueButtonCallback = continueButtonCallback;
        SetIsContinueButtonActive(isContinueButtonActive);
    }

    public ShipRenderDef GetShipRenderDefByPoint(Point point)
    {
        return _gameManager.GetShipRenderDefByPoint(point);
    }

    public ShipRenderDef GetShipRenderDefById(Id<Ship> shipId)
    {
        return _gameManager.GetShipRenderDefById(shipId);
    }

    /// <summary>
    /// Creates a TileViewModel.
    /// This helper is here so it's easier to pass in the game manager dependency
    /// into new TileViewModels.
    /// </summary>
    public TileViewModel CreateTileViewModel(Point point)
    {
        TileViewModel newViewModel = new TileViewModel(point, _gameManager);
        return newViewModel;
    }

    /// <summary>
    /// Creates a ShipHealthViewModel.
    /// This helper can be placed in GameView.cs, but I wanted to keep the view model
    /// helpers together for organizaitonal purposes.
    /// </summary>
    public ShipHealthViewModel CreateShipHealthViewModel(Id<Ship> shipId, string shipName, int startingHealth, ShipRenderDef renderDef)
    {
        ShipHealthViewModel newViewModel = new ShipHealthViewModel(shipId, shipName, startingHealth, renderDef);
        return newViewModel;
    }

    public void SetOccupiedPointList(List<Point> occupiedPointList)
    {
        OccupiedPointList.SetAsMutable(occupiedPointList);
    }

    public void SetShipDtoList(List<ShipDto> shipDtoList)
    {
        ShipDtoList.SetAsMutable(shipDtoList);
    }

    public void UpdateShipDto(ShipDto shipDto)
    {
        var ship = ShipDtoList.Value.FirstOrDefault(health => health.ShipId == shipDto.ShipId);
        if (ship != null)
        {
            ShipDtoList.ReplaceElement(shipDto);
        }
        else
        {
            this.LogWarning($"ShipHealthList does not contain ship id {shipDto.ShipId}");
        }
    }

    public void SetTotalAttemptsLeft(int attemptsLeft)
    {
        TotalAttemptsLeft.SetAsMutable(attemptsLeft);
    }

    public void SetIsContinueButtonActive(bool isActive)
    {
        IsContinueButtonActive.SetAsMutable(isActive);
    }

    public void Reset(Id<GameMode> gameModeId)
    {
        _gameModeId = gameModeId;
        SetIsContinueButtonActive(false);
    }
    #endregion
}