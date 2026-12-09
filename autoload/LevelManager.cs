using Godot;

/// <summary>
/// Gère le chargement, le déchargement et l'enchaînement des niveaux.
/// Écoute les événements de victoire et affiche la fenêtre de victoire avec le bouton pour le niveau suivant.
/// </summary>
[GlobalClass]
public partial class LevelManager : Node
{
	public static LevelManager Instance { get; private set; }

	[Signal]
	public delegate void LevelLoadedEventHandler(LevelData levelData);

	[Signal]
	public delegate void LevelChangedEventHandler(LevelData from, LevelData to);

	[Export]
	public LevelData FirstLevel { get; set; }

	[Export]
	public PackedScene MainMenuScene { get; set; }

	[Export]
	public PackedScene VictoryWindowScene { get; set; }

	[Export]
	public PackedScene PauseMenuScene { get; set; }

	private Control _pauseMenu;
	private float _levelStartTime;

	public LevelData CurrentLevel { get; private set; }
	public Node CurrentLevelInstance { get; private set; }

	private bool _isPaused = false;
	private float _pausedTimeElapsed = 0.0f;

	private Control _victoryWindow;


	/// <summary>
	/// Indique si le jeu est actuellement en pause.
	/// </summary>
	public bool IsPaused => _isPaused;

	public override void _EnterTree()
	{
		if (Instance == null)
		{
			Instance = this;
		}
		else if (Instance != this)
		{
			QueueFree();
		}
	}

	public override void _Ready()
	{
		EventBus.Instance.LevelCompleted += OnLevelCompleted;
		
		if (VictoryWindowScene == null)
		{
			string[] possiblePaths = {
				"res://ui/victory/VictoryWindow.tscn",
				"res://ui/victory/VictoryWindow.tres"
			};
			
			foreach (string path in possiblePaths)
			{
				VictoryWindowScene = ResourceLoader.Load<PackedScene>(path);
				if (VictoryWindowScene != null)
				{
					GD.Print($"[LevelManager] Auto-loaded VictoryWindow scene from: {path}");
					break;
				}
			}
			
			if (VictoryWindowScene == null)
			{
				GD.PrintErr("[LevelManager] Could not auto-load VictoryWindow scene. Please assign it in the LevelManager inspector.");
			}
		}
		else
		{
			GD.Print("[LevelManager] VictoryWindowScene is already configured");
		}
		_levelStartTime = 0;

		var root = GetTree().Root;
		root.SetProcessInput(true);
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if (keyEvent.Keycode == Key.Escape)
			{
				if (_pauseMenu == null)
				{
					PauseGame();
				}
				else
				{
					ResumeGame();
				}
			}
		}
	}

	/// <summary>
	/// Charge le premier niveau au démarrage.
	/// Appelé depuis le menu principal ou au démarrage du jeu.
	/// </summary>
	public void StartGame()
	{
		GD.Print($"[LevelManager] Game Start");
		LoadLevel(FirstLevel);
	}

	/// <summary>
	/// Charge le niveau spécifié.
	/// </summary>
	public void LoadLevel(LevelData levelData)
	{
		if (levelData == null)
		{
			GD.Print("[LevelManager] No level to load!");
			return;
		}

		LevelData previousLevel = CurrentLevel;
		CurrentLevel = levelData;

		GD.Print($"[LevelManager] Level set: {levelData.LevelName}");
		
		UnloadCurrentLevel();
		
		PackedScene levelScene = levelData.GetLevelScene();
		if (levelScene != null)
		{
			CurrentLevelInstance = levelScene.Instantiate();
			GetTree().Root.AddChild(CurrentLevelInstance);
			GD.Print($"[LevelManager] Loaded scene: {levelScene.ResourceName}");
		}
		else
		{
			GD.PrintErr($"[LevelManager] Failed to load scene for {levelData.LevelName} (path: {levelData.LevelScenePath})");
		}
		
		EmitSignal(SignalName.LevelLoaded, levelData);
		
		if (previousLevel != null)
		{
			EmitSignal(SignalName.LevelChanged, previousLevel, levelData);
		}
	}

	/// <summary>
	/// Décharge le niveau actuel.
	/// </summary>
	private void UnloadCurrentLevel()
	{
		if (CurrentLevelInstance != null)
		{
			Node nodeToFree = CurrentLevelInstance;
			CurrentLevelInstance = null;
			nodeToFree.QueueFree();
		}
	}

	/// <summary>
	/// Charge le niveau suivant dans la chaîne.
	/// Appelé quand le joueur clique sur "Next Level" dans la fenêtre de victoire.
	/// </summary>
	public void LoadNextLevel()
	{
		GD.Print("[LevelManager] LoadNextLevel() called!");
		HideVictoryWindow();
		
		if (CurrentLevel?.NextLevel != null)
		{
			GD.Print($"[LevelManager] Next level: {CurrentLevel.NextLevel.LevelName}");
			LoadLevel(CurrentLevel.NextLevel);
		}
		else
		{
			GD.Print("[LevelManager] No next level! This was the last level.");
			ReturnToMainMenu();
		}
	}

	/// <summary>
	/// Appelé quand un niveau est terminé (les 2 joueurs ont atteint le but).
	/// Affiche la fenêtre de victoire.
	/// </summary>
	private void OnLevelCompleted(Resource levelDataResource, float completionTime)
	{

		if (levelDataResource is not LevelData completedLevel)
		{
			GD.PrintErr("[LevelManager] LevelCompleted received non-LevelData resource");
			return;
		}

		GD.Print($"[LevelManager] Level completed: {completedLevel.LevelName} in {completionTime:F2}s");
		ShowVictoryWindow(completedLevel, completionTime);
	}

	/// <summary>
	/// Affiche la fenêtre de victoire avec le bouton "Next Level".
	/// </summary>
	private void ShowVictoryWindow(LevelData completedLevel, float completionTime)
	{
		if (_victoryWindow != null)
		{
			_victoryWindow.QueueFree();
			_victoryWindow = null;
		}

		if (VictoryWindowScene == null)
		{
			GD.PrintErr("[LevelManager] VictoryWindowScene is not set! Check that res://ui/victory/VictoryWindow.tscn exists and is properly configured.");
			LoadNextLevel();
			return;
		}

		_victoryWindow = (Control)VictoryWindowScene.Instantiate();
		
		_victoryWindow.Set("LevelName", completedLevel.LevelName);
		_victoryWindow.Set("ParTime", completedLevel.ParTime);
		
		if (_victoryWindow is VictoryWindow victoryWindow)
		{
			victoryWindow.SetCompletionTime(completionTime);
		}
		else
		{
			_victoryWindow.Set("CompletionTime", completionTime);
		}
		
		Button nextLevelButton = _victoryWindow.GetNodeOrNull<Button>("NextLevelButton");
		GD.Print($"[LevelManager] NextLevelButton found: {nextLevelButton != null}");
		if (nextLevelButton != null)
		{
			GD.Print("[LevelManager] Connecting NextLevelButton");
			nextLevelButton.Pressed += OnNextLevelButtonPressed;
		}

		Button restartButton = _victoryWindow.GetNodeOrNull<Button>("RestartButton");
		GD.Print($"[LevelManager] RestartButton found: {restartButton != null}");
		if (restartButton != null)
		{
			GD.Print("[LevelManager] Connecting RestartButton");
			restartButton.Pressed += OnRestartButtonPressed;
		}

		Button mainMenuButton = _victoryWindow.GetNodeOrNull<Button>("MainMenuButton");
		if (mainMenuButton != null)
		{
			GD.Print("[LevelManager] Connecting MainMenuButton");
			mainMenuButton.Pressed += () => {
				GD.Print("[LevelManager] MainMenuButton clicked!");
				ReturnToMainMenu();
			};
		}

		GetTree().Root.AddChild(_victoryWindow);
		_victoryWindow.Visible = true;
	}

	/// <summary>
	/// Gestionnaire du clic sur le bouton Next Level.
	/// </summary>
	private void OnNextLevelButtonPressed()
	{
		GD.Print("[LevelManager] OnNextLevelButtonPressed called!");
		LoadNextLevel();
	}

	/// <summary>
	/// Gestionnaire du clic sur le bouton Restart Level.
	/// </summary>
	private void OnRestartButtonPressed()
	{
		GD.Print("[LevelManager] OnRestartButtonPressed called!");
		RestartCurrentLevel();
	}

	/// <summary>
	/// Cache la fenêtre de victoire.
	/// </summary>
	private void HideVictoryWindow()
	{
		if (_victoryWindow != null)
		{
			_victoryWindow.QueueFree();
			_victoryWindow = null;
		}
	}

	/// <summary>
	/// Recommence le niveau actuel.
	/// </summary>
	public void RestartCurrentLevel()
{
    GD.Print("[LevelManager] RestartCurrentLevel() called!");
    HideVictoryWindow();
    CallDeferred(MethodName.RestartCurrentLevelDeferred);
}

private void RestartCurrentLevelDeferred()
{
    GD.Print("[LevelManager] Restarting level (deferred)");
    LoadLevel(CurrentLevel);
}

	/// <summary>
	/// Retourne au menu principal.
	/// </summary>
	public void ReturnToMainMenu()
	{
		GD.Print("[LevelManager] Returning to main menu");
		HideVictoryWindow();
		UnloadCurrentLevel();

		if (MainMenuScene != null)
		{
			GetTree().ChangeSceneToPacked(MainMenuScene);
		}
		else
		{
			GetTree().ChangeSceneToFile("res://ui/main_menu/MainMenu.tscn");
			GD.PrintErr("[LevelManager] MainMenuScene is not set!");
		}
	}

	/// <summary>
	/// Définit le temps de début du niveau (appelé depuis BaseLevel).
	/// </summary>
	public void SetLevelStartTime(float startTime)
	{
		_levelStartTime = startTime;
	}

	/// <summary>
	/// Obtient le temps écoulé depuis le début du niveau.
	/// </summary>
	public float GetElapsedTime()
	{
		if (_levelStartTime > 0)
		{
			return (Time.GetTicksMsec() - _levelStartTime) / 1000.0f;
		}
		return 0.0f;
	}

	/// <summary>
	/// Met le jeu en pause et affiche le menu pause.
	/// </summary>
	public void PauseGame()
	{
		if (_pauseMenu != null || _isPaused)
		{
			return;
		}

		_isPaused = true;
		_pausedTimeElapsed = GetElapsedTime();

		GD.Print("[LevelManager] Pausing game");

		if (PauseMenuScene != null)
		{
			var canvas = new CanvasLayer();
			canvas.Name = "PauseOverlay";
			canvas.Layer = 1000;
			GetTree().Root.AddChild(canvas);

			_pauseMenu = (Control)PauseMenuScene.Instantiate();
			_pauseMenu.MouseFilter = Control.MouseFilterEnum.Stop;
			canvas.AddChild(_pauseMenu);
			_pauseMenu.GrabFocus();

			if (_pauseMenu is PauseMenu pauseMenu)
			{
				pauseMenu.ElapsedTime = _pausedTimeElapsed;
				pauseMenu.UpdateTimeDisplay();
			}

			if (_pauseMenu is PauseMenu pauseMenuCtrl)
			{
				pauseMenuCtrl.ResumeRequested += OnResumeRequested;
				pauseMenuCtrl.ResetRequested += OnResetRequested;
				pauseMenuCtrl.MainMenuRequested += OnMainMenuRequested;
			}
		}
		else
		{
			GD.PrintErr("[LevelManager] PauseMenuScene is not set!");
		}
	}

	/// <summary>
	/// Reprend le jeu et cache le menu pause.
	/// </summary>
	public void ResumeGame()
	{
		if (_pauseMenu != null)
		{
			GD.Print("[LevelManager] Resuming game");
			_pauseMenu.GetParent()?.QueueFree();
			_pauseMenu = null;
			_levelStartTime = Time.GetTicksMsec() - (_pausedTimeElapsed * 1000);
			_isPaused = false;
		}
	}

	/// <summary>
	/// Gestionnaire du signal ResumeRequested.
	/// </summary>
	private void OnResumeRequested()
	{
		ResumeGame();
	}

	/// <summary>
	/// Gestionnaire du signal ResetRequested.
	/// </summary>
	private void OnResetRequested()
	{
		ResumeGame();
		RestartCurrentLevel();
	}

	/// <summary>
	/// Gestionnaire du signal MainMenuRequested.
	/// </summary>
	private void OnMainMenuRequested()
	{
		ResumeGame();
		ReturnToMainMenu();
	}
}
