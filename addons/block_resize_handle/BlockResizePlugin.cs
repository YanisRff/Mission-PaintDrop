#if TOOLS
using Godot;

[Tool]
public partial class BlockResizePlugin : EditorPlugin
{
	private const float SizeStep = 10f;
	private const float HandleSize = 9f; // taille des poignées à l'écran, en pixels
	private const float HitRadius = 9f;  // zone de clic autour d'une poignée, en pixels

	private static readonly Color OutlineColor = new(1f, 1f, 1f, 0.8f);
	private static readonly Color HandleColor = Colors.White;
	private static readonly Color HandleHoverColor = new(1f, 0.85f, 0.2f);
	private static readonly Color HandleBorderColor = new(0.1f, 0.1f, 0.1f);

	// Direction de chaque poignée dans le repère du bloc (-1, 0 ou 1 sur chaque axe).
	// Les coins sont en premier : sur un très petit bloc, ils sont prioritaires.
	private static readonly Vector2[] HandleDirections =
	{
		new(-1, -1), new(1, -1), new(-1, 1), new(1, 1),
		new(0, -1), new(-1, 0), new(1, 0), new(0, 1)
	};

	private BaseBlock _block;
	private int _hover = -1;
	private int _dragIndex = -1;

	// État au début du glissement : tous les calculs partent de là, pas de l'état courant
	private Transform2D _startInverse; // overlay -> repère local du bloc
	private Transform2D _startLocal;   // transformation locale du bloc (relative à son parent)
	private Vector2 _startSize;
	private Vector2 _startPosition;

	public override bool _Handles(GodotObject @object) => @object is BaseBlock;

	public override void _Edit(GodotObject @object)
	{
		_block = @object as BaseBlock;
		_hover = -1;
		_dragIndex = -1;
		UpdateOverlays();
	}

	public override void _ForwardCanvasDrawOverViewport(Control overlay)
	{
		if (!IsBlockValid()) return;

		var xf = BlockToScreen();
		var half = _block.Size / 2f;

		// Contour du bloc (rectangle englobant, même pour les bouts arrondis)
		overlay.DrawPolyline(new[]
		{
			xf * new Vector2(-half.X, -half.Y),
			xf * new Vector2(half.X, -half.Y),
			xf * new Vector2(half.X, half.Y),
			xf * new Vector2(-half.X, half.Y),
			xf * new Vector2(-half.X, -half.Y)
		}, OutlineColor, 1.5f, true);

		for (int i = 0; i < HandleDirections.Length; i++)
		{
			var center = xf * (HandleDirections[i] * half);
			var rect = new Rect2(center - Vector2.One * HandleSize / 2f, Vector2.One * HandleSize);
			bool active = i == _hover || i == _dragIndex;

			overlay.DrawRect(rect, active ? HandleHoverColor : HandleColor);
			overlay.DrawRect(rect, HandleBorderColor, false, 1f);
		}
	}

	public override bool _ForwardCanvasGuiInput(InputEvent @event)
	{
		if (!IsBlockValid()) return false;

		switch (@event)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
				if (button.Pressed)
				{
					int hit = HitTest(button.Position);
					if (hit < 0) return false; // pas sur une poignée : l'éditeur gère normalement

					BeginDrag(hit);
					return true;
				}

				if (_dragIndex >= 0)
				{
					EndDrag(commit: true);
					return true;
				}
				return false;

			case InputEventMouseMotion motion:
				if (_dragIndex >= 0)
				{
					Drag(motion.Position);
					return true;
				}

				// Simple survol : on met la poignée en surbrillance sans bloquer l'éditeur
				int hover = HitTest(motion.Position);
				if (hover != _hover)
				{
					_hover = hover;
					UpdateOverlays();
				}
				return false;

			case InputEventKey { Pressed: true, Keycode: Key.Escape } when _dragIndex >= 0:
				EndDrag(commit: false);
				return true;
		}

		return false;
	}

	private bool IsBlockValid() => _block != null && GodotObject.IsInstanceValid(_block) && _block.IsInsideTree();

	// Transformation repère local du bloc -> coordonnées de l'overlay (tient compte du zoom et du pan de l'éditeur)
	private Transform2D BlockToScreen() => _block.GetViewportTransform() * _block.GetGlobalTransform();

	private int HitTest(Vector2 mouse)
	{
		var xf = BlockToScreen();
		var half = _block.Size / 2f;

		for (int i = 0; i < HandleDirections.Length; i++)
		{
			if ((xf * (HandleDirections[i] * half)).DistanceTo(mouse) <= HitRadius)
				return i;
		}
		return -1;
	}

	private void BeginDrag(int index)
	{
		_dragIndex = index;
		_startInverse = BlockToScreen().AffineInverse();
		_startLocal = _block.Transform;
		_startSize = _block.Size;
		_startPosition = _block.Position;
	}

	private void Drag(Vector2 mouse)
	{
		var dir = HandleDirections[_dragIndex];
		var mouseLocal = _startInverse * mouse; // position de la souris dans le repère du bloc au départ
		var half = _startSize / 2f;

		var newSize = _startSize;
		var centerOffset = Vector2.Zero; // décalage du nouveau centre, dans le repère du bloc au départ

		// Pour chaque axe concerné : le côté opposé reste fixe, le côté tiré suit la souris
		if (dir.X != 0f)
		{
			float anchor = -dir.X * half.X;
			float w = Mathf.Max(SizeStep, Mathf.Snapped(dir.X * (mouseLocal.X - anchor), SizeStep));
			newSize.X = w;
			centerOffset.X = anchor + dir.X * w / 2f;
		}

		if (dir.Y != 0f)
		{
			float anchor = -dir.Y * half.Y;
			float h = Mathf.Max(SizeStep, Mathf.Snapped(dir.Y * (mouseLocal.Y - anchor), SizeStep));
			newSize.Y = h;
			centerOffset.Y = anchor + dir.Y * h / 2f;
		}

		// L'origine du bloc est son centre : on déplace le nœud pour garder le côté opposé en place
		_block.Size = newSize;
		_block.Position = _startLocal * centerOffset;
		UpdateOverlays();
	}

	private void EndDrag(bool commit)
	{
		var finalSize = _block.Size;
		var finalPosition = _block.Position;
		_dragIndex = -1;

		if (!commit || (finalSize == _startSize && finalPosition == _startPosition))
		{
			// Annulation (ou aucun changement) : on remet l'état de départ
			_block.Size = _startSize;
			_block.Position = _startPosition;
			UpdateOverlays();
			return;
		}

		// Un seul pas d'annulation pour tout le glissement
		var undoRedo = GetUndoRedo();
		undoRedo.CreateAction("Redimensionner le bloc", UndoRedo.MergeMode.Disable, _block);
		undoRedo.AddDoProperty(_block, BaseBlock.PropertyName.Size, finalSize);
		undoRedo.AddDoProperty(_block, Node2D.PropertyName.Position, finalPosition);
		undoRedo.AddUndoProperty(_block, BaseBlock.PropertyName.Size, _startSize);
		undoRedo.AddUndoProperty(_block, Node2D.PropertyName.Position, _startPosition);
		undoRedo.CommitAction();

		UpdateOverlays();
	}
}
#endif