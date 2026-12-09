using Godot;

public partial class MusiqueAmbiance : AudioStreamPlayer
{
	public override void _Ready()
	{
		Stream = GD.Load<AudioStream>("res://assets/audio/music/background.ogg");
		VolumeDb = -10f;
		Play();
	}
}
