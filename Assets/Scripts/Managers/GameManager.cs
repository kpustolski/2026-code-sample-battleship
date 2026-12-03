using System.Collections.Generic;
using System;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;

/// <summary>
/// Manages the setup and logic for the game.
/// Note: This is a client-side only project.
/// If this game had a server-side, a good chunk of this
/// logic would be on the backend instead.
/// </summary>
public partial class GameManager : MonoBehaviour, IGameManager
{
    #region Unity References
    [Header("Options")]
    [SerializeField]
    private Id<GameMode> _selectedGameMode = GameModeIds.Default;

    [Header("Asset References")]
    [SerializeField]
    private Transform _gameViewParentTransform;
    [SerializeField]
    private Transform _overlayViewParentTransform;
    [SerializeField]
    private TitleOverlayView _titleOverlayView;
    [SerializeField]
    private EndGameOverlayView _endGameOverlayView;

    [Header("Prefabs")]
    [SerializeField]
    private GameView _gameViewPrefab;

    [Header("Scriptable Objects")]
    [SerializeField]
    private List<GameModeRenderDef> _gameModeRenderDefs = new List<GameModeRenderDef>();
    #endregion

    #region Variables
    /// <summary>
    /// Stores the location of each ship.
    /// </summary>
    private Dictionary<Id<Ship>, List<Point>> _shipLocations = new();
    /// <summary>
    /// Stores the health of each ship.
    /// </summary>
    private Dictionary<Id<Ship>, int> _shipHealthList = new();
    /// <summary>
    /// Stores the starting ShipDto objects that will
    /// be passed into the GameViewModel instance.
    /// </summary>
    private List<ShipDto> _startingShipDtoList = new();
    private List<Point> _pointMap = new();
    private List<ShipDef> _currentShipDefList = new();
    private GameView _currentGameView;
    private int _totalAttemptsLeft;
    #endregion

    #region Properties
    public List<Point> PointMap => _pointMap;
    public List<ShipDto> StartingShipDtoList => _startingShipDtoList;
    #endregion

    #region Debug
    private Keyboard _debugKeyboard;
    private GameModeDef _currentGameModeDef;
    private GameModeRenderDef _currentGameModeRenderDef;
    #endregion

    #region Unity Overrides
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        // The game mode is currently assigns through the GameManager component
        // in the inspector. There is only one mode, 'Default', for now.
        // However, the system is built to be scalable and be able to handle more than one.
        _currentGameModeDef = GameModeDefList.GetDefById(_selectedGameMode);
        _currentGameModeRenderDef = GetGameModeRenderDef(_selectedGameMode);

        CreatePointMap(_currentGameModeDef);
        SetupOverlayViews();
        ResetGameView();

        //!Debug
        _debugKeyboard = Keyboard.current;
    }

    // Update is called once per frame
    void Update()
    {
        //! Debug
        if (_debugKeyboard == null)
            return;

        // Debug cheat for development. Press space bar
        // during a game to reset it.
        if (_debugKeyboard.spaceKey.wasPressedThisFrame)
        {
            ResetGameView();
        }
    }
    #endregion

    #region Public Functions
    /// <summary>
    /// Checks to see if the passed in point is where a ship is located
    /// and handles logic for what occurs if a ship is 'hit'.
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    public bool CheckForShipHit(Point point)
    {
        bool didHitShip = false;
        // Decrease the number of attempts left.
        _totalAttemptsLeft = Mathf.Max(0, _totalAttemptsLeft - 1);
        _currentGameView.ViewModel.SetTotalAttemptsLeft(_totalAttemptsLeft);

        // See if there is a ship at the point passed in.
        // [Key: Ship Id, Value: List<Point>]
        var shipLocation = GetShipLocationByPoint(point);

        // A ship has been hit!
        if (shipLocation.Key != default && _shipHealthList.ContainsKey(shipLocation.Key))
        {
            _shipHealthList[shipLocation.Key] = Mathf.Max(0, _shipHealthList[shipLocation.Key] - 1);

            ShipDef shipDef = _currentShipDefList.FirstOrDefault(def => def.Id == shipLocation.Key);
            string shipName = "[Missing]";
            if (shipDef == null)
            {
                this.LogWarning($"Unable to find ShipDef with id {shipLocation.Key}");
            }

            shipName = shipDef.Name;
            ShipDto shipDto = new ShipDto(shipId: shipLocation.Key, shipName ,health: _shipHealthList[shipLocation.Key]);
            _currentGameView.ViewModel.UpdateShipDto(shipDto);

            didHitShip = true;
        }

        // Check for win condition.
        // TODO: Create delay before end screen appears.
        bool allShipsSunk = _shipHealthList.All(ship => ship.Value == 0);
        if (allShipsSunk)
        {
            ShowEndGameOverlayView(Constants.YouWinString);
        }

        if (!allShipsSunk && _totalAttemptsLeft <= 0)
        {
            ShowEndGameOverlayView(Constants.YouLoseString);
        }
        
        return didHitShip;
    }

    /// <summary>
    /// Resets the game view for a new game session.
    /// </summary>
    public void ResetGameView()
    {
        // Reset Game Locations.
        // Use the same game mode def as before.
        _shipLocations.Clear();
        _shipHealthList.Clear();
        _startingShipDtoList.Clear();
        
        CreateGameView(_currentGameModeDef);
    }
    #endregion

    #region Show Helpers
    /// <summary>
    /// Sets up the state of the end game overlay view.
    /// </summary>
    private void ShowEndGameOverlayView(string subtitleTextString)
    {
        if (_endGameOverlayView == null || _endGameOverlayView.ViewModel == null)
        {
            return;
        }

        _endGameOverlayView.ViewModel.SetSubtitleText(subtitleTextString);
        _endGameOverlayView.ViewModel.PlayAgainCallback = ResetGameView;
        _endGameOverlayView.ViewModel.SetShowOverlayView(true);

        // Enable the 'continue button' incase the player wants to view their results.
        _currentGameView.ViewModel.SetIsContinueButtonActive(true);
    }
    #endregion

    #region Creation Helpers
    /// <summary>
    /// Handles setting up the game view for a game session.
    /// </summary>
    private void CreateGameView(GameModeDef def)
    {
        if (def == null)
        {
            this.LogError("Game Mode def is null.");
            return;
        }
        
        _currentShipDefList = ShipDefList.GetAllShipsInGroupById(def.ShipGroup);

        SetShipLocations(_currentShipDefList);
        SetShipHealth(_currentShipDefList);
        SetShipDtoList(_currentShipDefList);
   
        if (_currentGameView == null)
        {
            // I want to only need to have to create the game view model once instead
            // of making it each time.
            GameViewModel viewModel = new GameViewModel(
                gameManager: this, 
                continueButtonCallback: () =>
                {
                    _endGameOverlayView.ViewModel.SetShowOverlayView(true);
                });

            _currentGameView = Instantiate(_gameViewPrefab, _gameViewParentTransform);
            _currentGameView.SetViewModel(viewModel);
        }

        // If the game view already exists, then we need to reset the gameViewModel.
        _currentGameView.ViewModel.Reset(def.Id);

        // Set the number of attempts the player has to win the game.
        _totalAttemptsLeft = def.TotalAttempts;
        _currentGameView.ViewModel.SetTotalAttemptsLeft(_totalAttemptsLeft);

        // Make occupied points a property.
        var occupiedPoints = GetOccupiedPoints();
        _currentGameView.ViewModel.SetOccupiedPointList(occupiedPoints);
        
        // Set up the starting ShipDto list in the Game View Model.
        // the Game View Model will hold a copy of this list
        // that will then be modified as the game progresses.
        _currentGameView.ViewModel.SetShipDtoList(StartingShipDtoList);
    }

    /// <summary>
    /// Creates a map of Points (x,y) based on the number of
    /// rows and columns specified in the GameModeDef.
    /// </summary>
    private void CreatePointMap(GameModeDef def)
    {
        if (def == null)
        {
            this.LogError("Game Mode def is null.");
            return;
        }

        int totalRows = def.TotalRows;
        int totalColumns = def.TotalColumns;

        if (totalRows != totalColumns)
        {
            this.LogError("The number of rows must equal the number of columns!");
            return;
        }

        for (int i = 0; i < totalRows; i++)
        {
            for (int j = 0; j < totalColumns; j++)
            {
                Point point = new Point(i,j);
                _pointMap.Add(point);
            }
        }
    }
    #endregion

    #region Set Helpers
    /// <summary>
    /// Helper for setting up the Title and EndGame views
    /// that live in the object hierarchy.
    /// </summary>
    private void SetupOverlayViews()
    {
        if (_titleOverlayView != null)
        {
            TitleOverlayViewModel titleViewModel = new TitleOverlayViewModel();
            _titleOverlayView.SetViewModel(titleViewModel);
        }

        if (_endGameOverlayView != null)
        {
            EndGameOverlayViewModel endGameViewModel = new EndGameOverlayViewModel(
                subtitleTextString: "",
                showView: false,
                playAgainCallback: () =>
                {
                    ResetGameView();
                }
            );
            
            _endGameOverlayView.SetViewModel(endGameViewModel);
        }
    }

    /// <summary>
    /// Handles setting up the ship locations within the PointMap.
    /// </summary>
    private void SetShipLocations(List<ShipDef> shipDefs)
    {
        if (_pointMap.Count == 0)
        {
            this.LogError("_pointMap.Count is 0. Unable to set ship locations.");
            return;
        }

        System.Random random = new();
        // Make a copy of the point map to modify.
        List<Point> emptyPoints = new List<Point>(_pointMap);
        bool isLocationFound;
        List<Point> unCheckedPoints = new();

        try
        {
            foreach (var ship in shipDefs)
            {
                ResetLocalVariables();

                while (!isLocationFound)
                {
                    // If we've run out of Points to check,
                    // then we are unable to place the ship.
                    if (unCheckedPoints.Count == 0)
                    {
                        isLocationFound = true;
                        throw new Exception($"Unable to find location for ship with id {ship.Id}");
                    }

                    // Since unCheckedPoints is a copy of the emptyPoints list,
                    // we can assume the sourcePoint is already empty.
                    Point sourcePoint = GetSourcePoint(unCheckedPoints);

                    var isValidHorizontal = IsValidHorizontalLocation(sourcePoint, ship.Size);
                    var isValidVertical = IsValidVerticalLocation(sourcePoint, ship.Size);

                    // If neither horizontal or vertical options are valid, continue searching.
                    if (!isValidHorizontal.isValid && !isValidVertical.isValid)
                    {
                        continue;
                    }

                    // If only the horizontal points are valid, assign the ship
                    // to the horizontal points.
                    if (isValidHorizontal.isValid && !isValidVertical.isValid)
                    {
                        _shipLocations.Add(ship.Id, isValidHorizontal.points);
                        isLocationFound = true;
                    }
                    // If only the vertical option is valid, assign the ship
                    // to the vertical points.
                    else if (!isValidHorizontal.isValid && isValidVertical.isValid)
                    {
                        _shipLocations.Add(ship.Id, isValidVertical.points);
                        isLocationFound = true;
                    }
                    // If both options are valid, choose a random one.
                    else if (isValidHorizontal.isValid && isValidVertical.isValid)
                    {
                        int randomInt = random.Next(0, 1);
                        List<Point> points = (randomInt == 0) ? isValidHorizontal.points : isValidVertical.points;
                        
                        _shipLocations.Add(ship.Id, points);
                        isLocationFound = true;
                    }

                    // Remove the Points assigned to the ship from the "emptyPoints" list
                    // since they are now being used by a ship.
                    foreach (Point p in _shipLocations[ship.Id])
                    {
                        emptyPoints.Remove(p);
                    }
                }
            }
        
        }
        catch(Exception e)
        {
            this.LogError($"Exception: {e}");
        }


        // Internal Functions
        (bool isValid, List<Point> points) IsValidHorizontalLocation(Point sourcePoint, int shipSize)
        {
            List<Point> points = new();
            for (int i = 0; i < shipSize; i++)
            {
                // Check if the points to the right of the source point are empty.
                var rightPoint = emptyPoints.FirstOrDefault(p => p.X == sourcePoint.X + i && p.Y == sourcePoint.Y);
                if (!rightPoint.Equals(default))
                {
                    points.Add(rightPoint);
                }
            }
            
            bool isSuccessful = points.Count == shipSize;
            return (isSuccessful, points);
        }

        (bool isValid, List<Point> points) IsValidVerticalLocation(Point sourcePoint, int shipSize)
        {
            List<Point> points = new();
            for (int i = 0; i < shipSize; i++)
            {
                // Check if the points to the bottom of the source point are empty.
                var bottomPoint = emptyPoints.FirstOrDefault(p => p.X == sourcePoint.X && p.Y == sourcePoint.Y + i);
                if (!bottomPoint.Equals(default))
                {
                    points.Add(bottomPoint);
                }
            }
            
            bool isSuccessful = points.Count == shipSize;
            return (isSuccessful, points);
        }

        Point GetSourcePoint(List<Point> unCheckedPoints)
        {
            // Get a random index from the points list we have not checked yet.
            int randomIndex = random.Next(unCheckedPoints.Count);
            // Grab the Point from the list.
            Point sourcePoint = unCheckedPoints[randomIndex];
            // Remove the chosen point from the list since it's
            // going to be checked later in the callstack.
            unCheckedPoints.Remove(sourcePoint);

            return sourcePoint;
        }

        void ResetLocalVariables()
        {
            isLocationFound = false;
            unCheckedPoints.Clear();
            unCheckedPoints.AddRange(emptyPoints);
        }
    }

    /// <summary>
    /// Sets up the Ship Health List to keep track of each ship's health.
    /// A ship's starting health value is equal to it's size.
    /// </summary>
    private void SetShipHealth(List<ShipDef> shipDefs)
    {
        if (shipDefs == null || shipDefs.Count == 0)
        {
            this.LogError("Unable to set ship health when there are no ships.");
            return;
        }

        foreach (ShipDef def in shipDefs)
        {
            _shipHealthList.Add(def.Id, def.Size);
        }
    }

    /// <summary>
    /// Sets up the initial list of ship 'data transfer objects' (Dto)
    /// that will be used to set up the Ship Health Views in Game View.
    /// This was made to be seperate from the '_shipHealthList',
    /// which is a dictionary whose values change over the course of the game.
    /// </summary>
    private void SetShipDtoList(List<ShipDef> shipDefs)
    {
        List<ShipDto> shipList = new List<ShipDto>();
        foreach (var ship in _shipHealthList)
        {
            ShipDef def = shipDefs.FirstOrDefault(s => s.Id == ship.Key);
            if (def == null)
            {
                this.LogError($"Unable to find ShipDef with ship Id: {ship.Key}.");
                continue;
            }

            ShipDto shipDto = new ShipDto(ship.Key, def.Name, ship.Value);
            _startingShipDtoList.Add(shipDto);
        }
    }
    #endregion

    #region Get Helpers
    /// <summary>
    /// Helper for getting a ship's render def via a passed in Point.
    /// </summary>
    public ShipRenderDef GetShipRenderDefByPoint(Point point)
    {
        // Get the ship location
        var shipLocation = GetShipLocationByPoint(point);

        // shipLocation.Key is the ship id. 
        return _currentGameModeRenderDef.GetShipRenderDefById(shipLocation.Key);
    }

    /// <summary>
    /// Helper for getting a ship's render def via a passed in Id<Ship>.
    /// </summary>
    public ShipRenderDef GetShipRenderDefById(Id<Ship> shipId)
    {
        return _currentGameModeRenderDef.GetShipRenderDefById(shipId);
    }

    /// <summary>
    /// Helper for getting all occupied Points on the Point Map.
    /// </summary>
    private List<Point> GetOccupiedPoints()
    {
        List<Point> points = new();

        foreach (var ship in _shipLocations)
        {
            points.AddRange(ship.Value);
        }

        return points;
    }

    /// <summary>
    /// Helper for grabbing a game mode's render def via a passed in Id<GameMode>.
    /// </summary>
    private GameModeRenderDef GetGameModeRenderDef(Id<GameMode> modeId)
    {
        if (_gameModeRenderDefs == null || _gameModeRenderDefs.Count == 0)
        {
            this.LogError($"Unable to get GameModeRenderDef! Make sure the GameModeRenderDef list in GameManager isn't empty!");
            return null;
        }

        // If 'None' is passed in, grab whatever use the first element in the list
        // as a fallback.
        if (modeId == GameModeIds.None)
        {
            this.LogWarning($"Game mode id passed in is 'None'. Defaulting to first element in the _gameModeRenderDefs list.");
            return _gameModeRenderDefs[0];
        }

        GameModeRenderDef renderDef = _gameModeRenderDefs.FirstOrDefault(mode => mode.GameModeId == modeId);

        if (renderDef == null)
        {
            this.LogWarning($"Unable to find GameModeRenderDef with id {modeId}. Defaulting to first element in the _gameModeRenderDefs list.");
            return _gameModeRenderDefs[0];
        }

        return renderDef;
    }

    /// <summary>
    /// Helper for getting a ship's location via a Point passed in.
    /// </summary>
    /// <returns>(key: Id<Ship>, value: List<Point>)</returns>
    private KeyValuePair<Id<Ship>, List<Point>> GetShipLocationByPoint(Point point)
    {
        var shipLocation = _shipLocations.FirstOrDefault((shipLoc =>
        {
            Point p = shipLoc.Value.FirstOrDefault(p => p == point);
            return p != default;
        }));
        
        return shipLocation;
    }
    #endregion
}
