using System.Collections.Generic;
using Godot;
using Ors.Core.Audio;
using Ors.Core.Physics;

namespace Ors.Game;

/// <summary>
/// Reproduce los sonidos del juego.
///
/// No carga ni un archivo de audio: cada sonido se sintetiza en <see cref="SoundBank"/>
/// al arrancar y se convierte a PCM de 16 bits en memoria. El motor es un bucle
/// cuyo volumen y tono siguen al acelerador; los golpes y alarmas son efectos
/// de una sola vez, repartidos en un pool para que puedan solaparse.
/// </summary>
public partial class AudioSystem : Node
{
    private const float SilentDb = -60.0f;

    private AudioStreamPlayer _engine = null!;
    private readonly List<AudioStreamPlayer> _oneShots = new();

    private AudioStreamWav _engineLoop = null!;
    private AudioStreamWav _thump = null!;
    private AudioStreamWav _explosion = null!;
    private AudioStreamWav _clunk = null!;
    private AudioStreamWav _beep = null!;

    private int _nextOneShot;
    private double _alarmTimer;

    public override void _Ready()
    {
        // En headless no hay dispositivo de audio: el motor corre con el driver
        // Dummy. Sintetizar los cinco streams ahi no se escucha y sus objetos
        // nativos sobreviven al cierre, asi que la escena de vuelo corrida sin
        // ventana terminaba informando una fuga de AudioStreamWAV y
        // AudioStreamPlaybackWAV que el verificador cuenta como fallo. Sin audio
        // no hay nada que reproducir ni que soltar.
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        _thump = ToStream(SoundBank.Thump(), loop: false);
        _explosion = ToStream(SoundBank.Explosion(), loop: false);
        _clunk = ToStream(SoundBank.Clunk(), loop: false);
        _beep = ToStream(SoundBank.Beep(frequency: 740), loop: false);

        _engineLoop = ToStream(SoundBank.EngineLoop(), loop: true);
        _engine = new AudioStreamPlayer
        {
            Stream = _engineLoop,
            VolumeDb = SilentDb,
        };

        AddChild(_engine);
        _engine.Play();

        for (int i = 0; i < 4; i++)
        {
            var player = new AudioStreamPlayer();
            AddChild(player);
            _oneShots.Add(player);
        }
    }

    public override void _ExitTree()
    {
        if (_engine is null)
            return;

        // Cerrar durante un bucle activo no debe dejar su reproducción viva
        // en el servidor de audio. Los cinco PCM los posee exclusivamente este nodo.
        StopAndDetach(_engine);
        foreach (var player in _oneShots)
            StopAndDetach(player);
        _oneShots.Clear();
        _engine = null!;

        _engineLoop.Dispose();
        _thump.Dispose();
        _explosion.Dispose();
        _clunk.Dispose();
        _beep.Dispose();
    }

    private static void StopAndDetach(AudioStreamPlayer player)
    {
        player.Stop();
        player.Stream = null;
    }

    /// <summary>Sigue el estado del vuelo: motor y alarma termica.</summary>
    public void Tick(double delta, FlightSimulator sim)
    {
        if (_engine is null)
        {
            return;
        }

        float level = EngineLevel(sim);

        _engine.VolumeDb = level <= 0.001f
            ? SilentDb
            : Mathf.LinearToDb(level) - 4.0f;

        _engine.PitchScale = 0.9f + 0.5f * level;

        // Alarma: un pitido cada medio segundo mientras se esta por encima del
        // 80% de la tolerancia termica mas baja de la nave.
        double peak = sim.PeakTemperature;
        double tolerance = MinTolerance(sim);

        if (peak > tolerance * 0.8 && tolerance > 0)
        {
            _alarmTimer -= delta;
            if (_alarmTimer <= 0)
            {
                Play(_beep, pitch: 1.0f);
                _alarmTimer = 0.55;
            }
        }
        else
        {
            _alarmTimer = 0;
        }
    }

    /// <summary>Separacion de etapa.</summary>
    public void PlayStage() => Play(_clunk, pitch: 1.0f);

    /// <summary>Contacto suave con el suelo.</summary>
    public void PlayLanding() => Play(_thump, pitch: 1.0f);

    /// <summary>Destruccion de la nave.</summary>
    public void PlayCrash() => Play(_explosion, pitch: 1.0f);

    private static float EngineLevel(FlightSimulator sim)
    {
        if (sim.Mode != FlightMode.Physics || !sim.Vessel.HasFuelInActiveStage)
        {
            return 0.0f;
        }

        return (float)MathUtilClamp(sim.Throttle);
    }

    private static double MathUtilClamp(double value) => value < 0 ? 0 : value > 1 ? 1 : value;

    private static double MinTolerance(FlightSimulator sim)
    {
        double minimum = double.PositiveInfinity;

        foreach (var part in sim.Vessel.Parts)
        {
            if (part.Attached && part.Definition.HeatTolerance < minimum)
            {
                minimum = part.Definition.HeatTolerance;
            }
        }

        return double.IsPositiveInfinity(minimum) ? 0 : minimum;
    }

    private void Play(AudioStreamWav stream, float pitch)
    {
        if (_engine is null || _oneShots.Count == 0)
        {
            return;
        }

        AudioStreamPlayer player = _oneShots[_nextOneShot];
        _nextOneShot = (_nextOneShot + 1) % _oneShots.Count;

        player.Stream = stream;
        player.PitchScale = pitch;
        player.Play();
    }

    /// <summary>Convierte muestras mono a un stream PCM de 16 bits.</summary>
    private static AudioStreamWav ToStream(float[] samples, bool loop)
    {
        var bytes = new byte[samples.Length * 2];

        for (int i = 0; i < samples.Length; i++)
        {
            int value = (int)System.Math.Round(samples[i] * short.MaxValue);
            short clamped = (short)System.Math.Clamp(value, short.MinValue, short.MaxValue);

            bytes[i * 2] = (byte)(clamped & 0xFF);
            bytes[i * 2 + 1] = (byte)((clamped >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SoundBank.DefaultSampleRate,
            Stereo = false,
            Data = bytes,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopEnd = loop ? samples.Length : 0,
        };
    }
}
