using Godot;

/// <summary>
/// Menu principal du jeu.
/// Permet de démarrer une nouvelle partie ou de quitter.
/// </summary>
[GlobalClass]
public partial class MainMenu : Control
{
    [Signal]
    public delegate void StartGameEventHandler();

    [Signal]
    public delegate void QuitGameEventHandler();

    private static readonly Color Yellow = new Color("#FFD800");
    private static readonly Color White = new Color("#FFFFFF");
    private static readonly Color DarkGray = new Color("#2A2A2A");
    private static readonly Color Gray = new Color("#6a6a6a");
    private static readonly Color Black = new Color("#000000");

    private Button _startButton;
    private Button _quitButton;

    public override void _Ready()
    {
        _startButton = GetNodeOrNull<Button>("StartButton");
        _quitButton = GetNodeOrNull<Button>("QuitButton");

        StyleTitle();
        StyleButtons();

        if (_startButton != null)
        {
            _startButton.Pressed += OnStartButtonPressed;
        }

        if (_quitButton != null)
        {
            _quitButton.Pressed += OnQuitButtonPressed;
        }

        // Manette / clavier : sans focus, la navigation (stick, croix, A) ne fait rien.
        _startButton?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void StyleTitle()
    {
        var missionLabel = GetNodeOrNull<Label>("MissionLabel");
        if (missionLabel != null)
        {
            missionLabel.Text = "MISSION";
            missionLabel.AddThemeColorOverride("font_color", White);
            missionLabel.AddThemeFontSizeOverride("font_size", 32);
        }

        var titleLabel = GetNodeOrNull<Label>("TitleLabel");
        if (titleLabel != null)
        {
            titleLabel.Text = "PAINT DROP";
            titleLabel.AddThemeColorOverride("font_color", Yellow);
            titleLabel.AddThemeFontSizeOverride("font_size", 72);
        }
    }

    private void StyleButtons()
    {
        if (_startButton != null) StyleButton(_startButton);
        if (_quitButton != null) StyleButton(_quitButton);
    }

    private void StyleButton(Button button)
    {
        var style = new StyleBoxFlat
        {
            BgColor = DarkGray,
            CornerRadiusTopLeft = 12,
            CornerRadiusTopRight = 12,
            CornerRadiusBottomLeft = 12,
            CornerRadiusBottomRight = 12,
            ContentMarginLeft = 48,
            ContentMarginRight = 48,
            ContentMarginTop = 16,
            ContentMarginBottom = 16,
            BorderColor = new Color("#888888"),
        };

        var styleHover = new StyleBoxFlat
        {
            BgColor = Yellow,
            CornerRadiusTopLeft = 12,
            CornerRadiusTopRight = 12,
            CornerRadiusBottomLeft = 12,
            CornerRadiusBottomRight = 12,
            ContentMarginLeft = 48,
            ContentMarginRight = 48,
            ContentMarginTop = 16,
            ContentMarginBottom = 16,
            ShadowColor = new Color(0, 0, 0, 0.4f),
            ShadowSize = 6,
        };

        button.AddThemeStyleboxOverride("normal", style);
        button.AddThemeStyleboxOverride("hover", styleHover);
        button.AddThemeStyleboxOverride("pressed", style);
        button.AddThemeStyleboxOverride("focus", styleHover);
        button.AddThemeColorOverride("font_color", White);                 // normal
        button.AddThemeColorOverride("font_hover_color", Black);           // hover
        button.AddThemeColorOverride("font_focus_color", Black);           // focus
        button.AddThemeColorOverride("font_pressed_color", White);         // pressed
        button.AddThemeColorOverride("font_hover_pressed_color", Black);    // hover + pressed
        button.AddThemeColorOverride("font_disabled_color", Gray);
        button.AddThemeFontSizeOverride("font_size", 24);
    }

    private void OnStartButtonPressed()
    {
        //GetTree().ChangeSceneToFile("res://levels/sandbox.tscn");
        LevelManager.Instance.StartGame();
    }

    private void OnQuitButtonPressed()
    {
        EmitSignal(SignalName.QuitGame);
        // Quitter le jeu directement
        GetTree().Quit();
    }
}