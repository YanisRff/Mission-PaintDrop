// ui/LevelCompleteScreen.cs
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Tableau de fin de niveau : glisse depuis la gauche, se peint au centre
/// (passage de l'image "avant" à l'image "après"), puis repart vers la droite.
/// Scène : CanvasLayer (ce script) > Sprite2D "Painting" avec un ShaderMaterial
/// utilisant painting_reveal.gdshader.
/// </summary>
public partial class LevelCompleteScreen : CanvasLayer
{
    [Export] public Sprite2D Painting { get; set; }

    [ExportGroup("Durées (secondes)")]
    [Export] public float SlideInDuration { get; set; } = 0.7f;
    [Export] public float PaintDuration { get; set; } = 1.8f;
    [Export] public float HoldDuration { get; set; } = 0.6f;
    [Export] public float SlideOutDuration { get; set; } = 0.6f;

    // Dans Godot, "Ease In" = départ lent / arrivée rapide, "Ease Out" = départ rapide / arrivée lente.
    // Par défaut : le tableau ralentit en arrivant (Out) et accélère en repartant (In).
    // Inverse les deux si tu veux l'effet inverse.
    [ExportGroup("Courbes")]
    [Export] public Tween.TransitionType SlideInTransition { get; set; } = Tween.TransitionType.Cubic;
    [Export] public Tween.EaseType SlideInEase { get; set; } = Tween.EaseType.Out;
    [Export] public Tween.TransitionType SlideOutTransition { get; set; } = Tween.TransitionType.Cubic;
    [Export] public Tween.EaseType SlideOutEase { get; set; } = Tween.EaseType.In;

    [ExportGroup("Position")]
    // Décalage vertical du centre du tableau (px)
    [Export] public float VerticalOffset { get; set; } = 0f;

    public override void _Ready()
    {
        Layer = 50;                          // au-dessus du jeu et de l'interface
        ProcessMode = ProcessModeEnum.Always; // continue même si le jeu est en pause
        Visible = false;
    }

    /// <summary>Joue toute l'animation. Se termine quand le tableau est sorti de l'écran.</summary>
    public async Task Play(Texture2D before, Texture2D after)
    {
        Painting ??= GetNodeOrNull<Sprite2D>("Painting");
        if (Painting == null || before == null)
        {
            GD.PrintErr("[LevelCompleteScreen] Sprite2D 'Painting' ou texture 'avant' manquant.");
            return;
        }

        Painting.Texture = before;

        var material = Painting.Material as ShaderMaterial;
        if (material != null)
        {
            material.SetShaderParameter("finished_texture", after);
            material.SetShaderParameter("progress", 0f);
        }
        else
        {
            GD.PrintErr("[LevelCompleteScreen] Pas de ShaderMaterial sur 'Painting' : changement d'image sans effet de pinceau.");
        }

        // Positions de départ / milieu / arrivée (la caméra est fixe : coordonnées écran)
        Vector2 view = GetViewport().GetVisibleRect().Size;
        float halfWidth = before.GetSize().X * Mathf.Abs(Painting.Scale.X) / 2f;
        float y = view.Y / 2f + VerticalOffset;
        float centerX = view.X / 2f;

        Painting.Position = new Vector2(-halfWidth, y);
        Visible = true;

        var tween = CreateTween();
        tween.SetPauseMode(Tween.TweenPauseMode.Process);

        // 1. Arrivée depuis la gauche
        tween.TweenProperty(Painting, "position:x", centerX, SlideInDuration)
            .SetTrans(SlideInTransition).SetEase(SlideInEase);

        // 2. Le tableau se peint
        if (material != null)
        {
            tween.TweenProperty(Painting, "material:shader_parameter/progress", 1f, PaintDuration)
                .SetTrans(Tween.TransitionType.Linear);
        }
        else
        {
            tween.TweenInterval(PaintDuration);
            tween.TweenCallback(Callable.From(() => Painting.Texture = after));
        }

        // 3. Pause sur le tableau fini
        tween.TweenInterval(HoldDuration);

        // 4. Sortie vers la droite
        tween.TweenProperty(Painting, "position:x", view.X + halfWidth, SlideOutDuration)
            .SetTrans(SlideOutTransition).SetEase(SlideOutEase);

        await ToSignal(tween, Tween.SignalName.Finished);

        Visible = false;
    }
}
