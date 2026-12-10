// scripts/managers/AudioManager.cs
using Godot;
using System.Collections.Generic;

public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    [Export] public AudioStream JumpSound { get; set; }
    [Export] public AudioStream ClickSound { get; set; }
    [Export] public AudioStream VictorySound { get; set; }
    [Export] public AudioStream ChangeColorSound { get; set; }
    [Export] public AudioStream DeathSound { get; set; }

    private List<AudioStreamPlayer> _players = new();

    public override void _Ready()
    {
        Instance = this;
        SetupPlayerPool(5);
    }

    private void SetupPlayerPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var player = new AudioStreamPlayer();
            player.Finished += () => ReturnPlayerToPool(player);
            AddChild(player);
            _players.Add(player);
        }
    }

    private void ReturnPlayerToPool(AudioStreamPlayer player)
    {
    }

    public void PlaySound(AudioStream stream, float volume = 1.0f, float pitch = 1.0f)
    {
        foreach (var player in _players)
        {
            if (!player.Playing)
            {
                player.Stream = stream;
                player.VolumeDb = Mathf.LinearToDb(volume);
                player.PitchScale = pitch;
                player.Play();
                return;
            }
        }

        var newPlayer = new AudioStreamPlayer();
        newPlayer.Stream = stream;
        newPlayer.VolumeDb = Mathf.LinearToDb(volume);
        newPlayer.PitchScale = pitch;
        newPlayer.Finished += () => { newPlayer.QueueFree(); _players.Remove(newPlayer); };
        AddChild(newPlayer);
        newPlayer.Play();
        _players.Add(newPlayer);
    }

    public void PlayJump() => PlaySound(JumpSound);
    public void PlayClick() => PlaySound(ClickSound);
	public void PlayVictory() => PlaySound(VictorySound);
    public void PlayChangeColor() => PlaySound(ChangeColorSound);
    public void PlayDeath() => PlaySound(DeathSound);
}