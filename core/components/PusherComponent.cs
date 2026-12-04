using Godot;
using System;

[GlobalClass]
public partial class PusherComponent : Node
{
	// Un contact ne pousse que s'il est assez horizontal (pas quand on se tient sur la caisse)
	[Export(PropertyHint.Range, "0.1,1,0.05")]
	public float MinNormalX { get; set; } = 0.7f;

	private CharacterBody2D _body;

	public override void _Ready()
	{
		_body = GetParent() as CharacterBody2D;
		if (_body == null)
		{
			GD.PushError($"{nameof(PusherComponent)} doit être enfant d'un CharacterBody2D ({GetPath()})");
			SetPhysicsProcess(false);
			return;
		}

		// Après le parent et ses autres enfants : les collisions de MoveAndSlide() sont à jour
		ProcessPhysicsPriority = 100;
	}

	public override void _PhysicsProcess(double delta)
	{
		for (int i = 0; i < _body.GetSlideCollisionCount(); i++)
		{
			var collision = _body.GetSlideCollision(i);
			if (collision.GetCollider() is not pushableCrate crate) continue;

			var normal = collision.GetNormal();
			if (Mathf.Abs(normal.X) < MinNormalX) continue;

			// La normale pointe de la caisse vers le joueur : on pousse dans le sens opposé
			crate.Push(-Mathf.Sign(normal.X));
		}
	}
}
