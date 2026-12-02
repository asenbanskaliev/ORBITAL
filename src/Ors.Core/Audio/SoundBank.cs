namespace Ors.Core.Audio;

/// <summary>
/// Generador de efectos de sonido por sintesis.
///
/// No hay un solo archivo de audio: todo se calcula. Eso evita cualquier duda
/// sobre material de terceros y ademas permite verificar las senales en las
/// pruebas, cosa que con un wav no se puede hacer.
///
/// Las senales son mono, en punto flotante normalizado a [-1, 1]. La capa de
/// presentacion las convierte a PCM de 16 bits.
/// </summary>
public static class SoundBank
{
    /// <summary>Frecuencia de muestreo por defecto. Suficiente para estos sonidos.</summary>
    public const int DefaultSampleRate = 22_050;

    /// <summary>
    /// Bucle del motor: ruido filtrado, grave y continuo.
    ///
    /// El filtro se aplica de forma circular -dos pasadas sobre el mismo buffer-
    /// para que el estado al final sea igual al del principio y el bucle no
    /// haga clic al empalmar.
    /// </summary>
    public static float[] EngineLoop(
        int sampleRate = DefaultSampleRate,
        double seconds = 1.0,
        int seed = 0x51F5,
        float level = 0.5f)
    {
        int count = SampleCount(sampleRate, seconds);
        var samples = new float[count];

        var random = new Lcg(seed);
        for (int i = 0; i < count; i++)
        {
            samples[i] = random.NextFloat(-1f, 1f);
        }

        // Paso bajo de un polo, aplicado en dos pasadas: la primera calienta el
        // estado, la segunda escribe el resultado.
        const double smoothing = 0.035;
        double state = 0.0;

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < count; i++)
            {
                state += smoothing * (samples[i] - state);
                if (pass == 1)
                {
                    samples[i] = (float)state;
                }
            }
        }

        Normalize(samples, level);
        return samples;
    }

    /// <summary>Golpe seco: seno grave que cae rapido. Aterrizaje o separacion.</summary>
    public static float[] Thump(int sampleRate = DefaultSampleRate, double seconds = 0.35, float level = 0.8f)
    {
        int count = SampleCount(sampleRate, seconds);
        var samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            double t = i / (double)sampleRate;
            double envelope = System.Math.Exp(-t * 14.0);

            // La frecuencia baja mientras suena: da sensacion de impacto.
            double frequency = 90.0 - 40.0 * (t / seconds);
            samples[i] = (float)(System.Math.Sin(System.Math.Tau * frequency * t) * envelope);
        }

        Normalize(samples, level);
        return samples;
    }

    /// <summary>Explosion: ruido con caida exponencial y filtrado. Destruccion.</summary>
    public static float[] Explosion(
        int sampleRate = DefaultSampleRate,
        double seconds = 1.6,
        int seed = 0xB00B,
        float level = 0.9f)
    {
        int count = SampleCount(sampleRate, seconds);
        var samples = new float[count];

        var random = new Lcg(seed);
        double state = 0.0;

        for (int i = 0; i < count; i++)
        {
            double t = i / (double)sampleRate;
            double envelope = System.Math.Exp(-t * 3.2);

            state += 0.25 * (random.NextFloat(-1f, 1f) - state);
            samples[i] = (float)(state * envelope);
        }

        Normalize(samples, level);
        return samples;
    }

    /// <summary>Tono corto para alarmas.</summary>
    public static float[] Beep(
        int sampleRate = DefaultSampleRate,
        double frequency = 880.0,
        double seconds = 0.18,
        float level = 0.35f)
    {
        int count = SampleCount(sampleRate, seconds);
        var samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            double t = i / (double)sampleRate;
            double position = t / seconds;

            // Ataque y caida suaves para que no chasquee.
            double envelope = System.Math.Min(1.0, position * 20.0) * System.Math.Min(1.0, (1.0 - position) * 10.0);
            samples[i] = (float)(System.Math.Sin(System.Math.Tau * frequency * t) * envelope);
        }

        Normalize(samples, level);
        return samples;
    }

    /// <summary>Golpe metalico corto. Separacion de etapa.</summary>
    public static float[] Clunk(
        int sampleRate = DefaultSampleRate,
        double seconds = 0.25,
        int seed = 0xC1A2,
        float level = 0.6f)
    {
        int count = SampleCount(sampleRate, seconds);
        var samples = new float[count];

        var random = new Lcg(seed);
        double state = 0.0;

        for (int i = 0; i < count; i++)
        {
            double t = i / (double)sampleRate;
            double envelope = System.Math.Exp(-t * 22.0);

            state += 0.6 * (random.NextFloat(-1f, 1f) - state);
            double body = System.Math.Sin(System.Math.Tau * 160.0 * t);
            samples[i] = (float)((state * 0.6 + body * 0.4) * envelope);
        }

        Normalize(samples, level);
        return samples;
    }

    private static int SampleCount(int sampleRate, double seconds)
    {
        if (sampleRate <= 0 || seconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "Hace falta un sample rate y una duracion positivos.");
        }

        return System.Math.Max(1, (int)(sampleRate * seconds));
    }

    /// <summary>Escala la senal para que su pico quede en el nivel pedido.</summary>
    private static void Normalize(float[] samples, float level)
    {
        float peak = 0;
        foreach (float sample in samples)
        {
            float absolute = System.Math.Abs(sample);
            if (absolute > peak)
            {
                peak = absolute;
            }
        }

        if (peak <= 1e-6f)
        {
            return;
        }

        float gain = level / peak;
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] *= gain;
        }
    }

    /// <summary>
    /// Generador congruencial lineal: barato, determinista y suficiente para
    /// ruido. No se usa para nada criptografico.
    /// </summary>
    private struct Lcg
    {
        private uint _state;

        public Lcg(int seed)
        {
            _state = (uint)(seed == 0 ? 1 : seed);
        }

        public float NextFloat(float min, float max)
        {
            _state = _state * 1664525u + 1013904223u;
            return min + (max - min) * ((_state >> 8) / (float)(1 << 24));
        }
    }
}
