// scripts/managers/AudioManager.cs
using Godot;
using System.Collections.Generic;

public partial class AudioManager : Node
{
    // Singleton pour un accès global facile
    public static AudioManager Instance { get; private set; }

    // --- Sons exportés (à assigner dans l'éditeur) ---
    [Export] public AudioStream JumpSound { get; set; }
    [Export] public AudioStream ClickSound { get; set; }
    [Export] public AudioStream VictorySound { get; set; }
    [Export] public AudioStream ChangeColorSound { get; set; }
    [Export] public AudioStream DeathSound { get; set; }
    // Ajoutez d'autres sons ici...

    // Pool d'AudioStreamPlayer pour éviter les conflits
    private List<AudioStreamPlayer> _players = new();

    public override void _Ready()
    {
        Instance = this;
        SetupPlayerPool(5); // 5 joueurs audio en parallèle max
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
        // Optionnel : réinitialiser le player si besoin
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

        // Si tous les players sont occupés, créer un nouveau
        var newPlayer = new AudioStreamPlayer();
        newPlayer.Stream = stream;
        newPlayer.VolumeDb = Mathf.LinearToDb(volume);
        newPlayer.PitchScale = pitch;
        newPlayer.Finished += () => { newPlayer.QueueFree(); _players.Remove(newPlayer); };
        AddChild(newPlayer);
        newPlayer.Play();
        _players.Add(newPlayer);
    }

    // --- Méthodes pratiques pour chaque son ---
    public void PlayJump() => PlaySound(JumpSound);
    public void PlayClick() => PlaySound(ClickSound);
	public void PlayVictory() => PlaySound(VictorySound);
    public void PlayChangeColor() => PlaySound(ChangeColorSound);
    public void PlayDeath() => PlaySound(DeathSound);
}