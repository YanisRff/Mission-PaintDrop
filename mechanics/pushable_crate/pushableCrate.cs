using Godot;

[Tool]
public partial class pushableCrate : RigidBody2D
{
	private const float SizeStep = 10f;
	private const float CornerRadius = 6f;
	private const float BorderWidth = 4f;

	private PaintColor _paint;
	private Vector2 _size = new(60, 60);
	private float _pushDirection; // -1, 0 ou 1 : renseigné par PusherComponent, consommé au pas physique

	// Couleur de la caisse : elle décide ce qu'elle traverse (via ColorComponent)
	[Export]
	public PaintColor Paint
	{
		get => _paint;
		set
		{
			if (_paint == value) return;

			if (_paint != null) _paint.Changed -= Refresh;
			_paint = value;
			if (_paint != null) _paint.Changed += Refresh;

			Refresh();
		}
	}

	// Taille de la caisse en pixels, par pas de 10
	[Export(PropertyHint.Range, "10,400,10,suffix:px")]
	public Vector2 Size
	{
		get => _size;
		set
		{
			var snapped = value.Snapped(new Vector2(SizeStep, SizeStep));
			_size = new Vector2(Mathf.Max(SizeStep, snapped.X), Mathf.Max(SizeStep, snapped.Y));
			Refresh();
		}
	}

	// Vitesse maximale que le joueur peut donner à la caisse en la poussant
	[Export(PropertyHint.Range, "10,600,10,suffix:px/s")]
	public float MaxPushSpeed { get; set; } = 120f;

	// Rapidité avec laquelle la caisse atteint cette vitesse
	[Export(PropertyHint.Range, "100,5000,100,suffix:px/s²")]
	public float PushAcceleration { get; set; } = 1500f;

	public override void _EnterTree()
	{
		if (_paint != null)
		{
			_paint.Changed -= Refresh;
			_paint.Changed += Refresh;
		}

		if (Engine.IsEditorHint()) return;

		// Donne la couleur au composant avant son _Ready() (évite un avertissement "sans PaintColor")
		var component = GetNodeOrNull<ColorComponent>("ColorComponent");
		if (component != null) component.Color = _paint;
	}

	public override void _ExitTree()
	{
		if (_paint != null) _paint.Changed -= Refresh;
	}

	public override void _Ready()
	{
		AddToGroup("Interactor"); // les caisses peuvent actionner les boutons

		Refresh();

		// Dans l'éditeur : visuel uniquement, on ne touche pas aux réglages physiques
		if (Engine.IsEditorHint()) return;

		LockRotation = false; // une caisse ne bascule pas
		PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.3f, Bounce = 0f };

		// Changement de couleur venu de l'extérieur (futur changeur de couleur, etc.)
		var component = GetNodeOrNull<ColorComponent>("ColorComponent");
		if (component != null) component.ColorChanged += OnComponentColorChanged;
	}

	// Appelé par PusherComponent quand un joueur pousse la caisse (-1 = gauche, 1 = droite)
	public void Push(float direction)
	{
		_pushDirection = direction;
		Sleeping = false; // un corps endormi n'appelle pas _IntegrateForces
	}

	public override void _IntegrateForces(PhysicsDirectBodyState2D state)
	{
		if (_pushDirection == 0f) return;

		var velocity = state.LinearVelocity;
		velocity.X = Mathf.MoveToward(velocity.X, _pushDirection * MaxPushSpeed, PushAcceleration * state.Step);
		state.LinearVelocity = velocity;

		_pushDirection = 0f; // à renouveler à chaque pas tant que le joueur pousse
	}

	public override void _Draw()
	{
		var color = _paint?.DisplayColor ?? Colors.White;

		var style = new StyleBoxFlat
		{
			BgColor = color,
			BorderColor = color.Darkened(0.35f),
			AntiAliasing = true
		};
		style.SetBorderWidthAll(Mathf.RoundToInt(BorderWidth));
		style.SetCornerRadiusAll(Mathf.RoundToInt(CornerRadius));

		// Centré sur l'origine du nœud
		DrawStyleBox(style, new Rect2(-_size / 2f, _size));
	}

	private void OnComponentColorChanged(PaintColor newColor) => Paint = newColor;

	private void Refresh()
	{
		// Pendant le chargement de la scène, _Ready() s'en charge
		if (!IsNodeReady()) return;

		QueueRedraw();

		var collision = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		if (collision?.Shape is RectangleShape2D rect)
			rect.Size = _size;

		// Dans l'éditeur : pas de configuration des layers/masks
		if (Engine.IsEditorHint()) return;

		var component = GetNodeOrNull<ColorComponent>("ColorComponent");
		if (component != null) component.Color = _paint;

		// Une caisse endormie ne verrait pas qu'elle peut maintenant traverser (ou non) ce qui est dessous
		Sleeping = false;
	}

	// Téléporte la caisse (utilisé quand un mur devient solide autour d'elle)
	public void Eject(Vector2 offset)
	{
		var transform = GlobalTransform;
		transform.Origin += offset;

		// Passe par le serveur physique : le changement est pris en compte avant le prochain pas
		PhysicsServer2D.BodySetState(GetRid(), PhysicsServer2D.BodyState.Transform, transform);
		PhysicsServer2D.BodySetState(GetRid(), PhysicsServer2D.BodyState.LinearVelocity, Vector2.Zero);
		Sleeping = false;
	}
}