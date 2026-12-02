using Ors.Core.Audio;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica las senales de audio sintetizadas: que sean finitas, audibles,
/// que el bucle no chasquee, que los golpes decaigan y que el tono tenga la
/// frecuencia pedida.
///
/// El oido no se puede probar en una suite; la senal si.
/// </summary>
public class SoundBankTests
{
    private const int Rate = 22_050;

    private static void AssertFiniteAndBounded(float[] samples)
    {
        Assert.NotEmpty(samples);

        foreach (float sample in samples)
        {
            Assert.True(float.IsFinite(sample), $"muestra no finita: {sample}");
            Assert.InRange(sample, -1.0f, 1.0f);
        }
    }

    private static double Rms(float[] samples, int from, int to)
    {
        double sum = 0;
        for (int i = from; i < to; i++)
        {
            sum += samples[i] * (double)samples[i];
        }

        return System.Math.Sqrt(sum / System.Math.Max(1, to - from));
    }

    [Fact]
    public void TodosLosSonidos_SonFinitosYAcotados()
    {
        AssertFiniteAndBounded(SoundBank.EngineLoop(Rate));
        AssertFiniteAndBounded(SoundBank.Thump(Rate));
        AssertFiniteAndBounded(SoundBank.Explosion(Rate));
        AssertFiniteAndBounded(SoundBank.Beep(Rate));
        AssertFiniteAndBounded(SoundBank.Clunk(Rate));
    }

    [Fact]
    public void ElLoopDelMotor_EsAudible()
    {
        float[] loop = SoundBank.EngineLoop(Rate, seconds: 1.0);

        double rms = Rms(loop, 0, loop.Length);

        Assert.True(rms > 0.02, $"el motor suena demasiado bajo: rms {rms:0.0000}");
    }

    [Fact]
    public void ElLoopDelMotor_NoChasqueaAlEmpalmar()
    {
        float[] loop = SoundBank.EngineLoop(Rate, seconds: 1.0);

        float jump = System.Math.Abs(loop[0] - loop[^1]);

        // Un salto grande entre el final y el principio se oye como un clic.
        Assert.True(jump < 0.08f, $"salto de empalme {jump:0.0000}");
    }

    [Fact]
    public void ElLoopDelMotor_EsDeterminista()
    {
        float[] a = SoundBank.EngineLoop(Rate, seed: 1234);
        float[] b = SoundBank.EngineLoop(Rate, seed: 1234);
        float[] c = SoundBank.EngineLoop(Rate, seed: 4321);

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void ElGolpe_DecaeHaciaElFinal()
    {
        float[] thump = SoundBank.Thump(Rate);
        int quarter = thump.Length / 4;

        double start = Rms(thump, 0, quarter);
        double end = Rms(thump, thump.Length - quarter, thump.Length);

        Assert.True(start > end * 5, $"inicio {start:0.000} fin {end:0.0000}");
    }

    [Fact]
    public void LaExplosion_DecaePeroDura()
    {
        float[] boom = SoundBank.Explosion(Rate);
        int quarter = boom.Length / 4;

        double start = Rms(boom, 0, quarter);
        double end = Rms(boom, boom.Length - quarter, boom.Length);

        Assert.True(start > end * 3, $"inicio {start:0.000} fin {end:0.0000}");
        Assert.True(boom.Length > Rate, "deberia durar mas de un segundo");
    }

    [Fact]
    public void ElBeep_TieneLaFrecuenciaPedida()
    {
        const double frequency = 440.0;
        float[] beep = SoundBank.Beep(Rate, frequency, seconds: 0.2);

        int crossings = 0;
        for (int i = 1; i < beep.Length; i++)
        {
            if (beep[i - 1] < 0 && beep[i] >= 0 || beep[i - 1] >= 0 && beep[i] < 0)
            {
                crossings++;
            }
        }

        // Dos cruces por periodo.
        double measured = crossings / 2.0 / 0.2;
        Assert.InRange(measured, frequency * 0.9, frequency * 1.1);
    }

    [Fact]
    public void ElBeep_NoChasqueaAlEmpezarNiAlTerminar()
    {
        float[] beep = SoundBank.Beep(Rate, 880, seconds: 0.18);

        Assert.True(System.Math.Abs(beep[0]) < 0.15f, $"inicio {beep[0]:0.000}");
        Assert.True(System.Math.Abs(beep[^1]) < 0.15f, $"fin {beep[^1]:0.000}");
    }

    [Fact]
    public void ElClunk_EsCortoYDecae()
    {
        float[] clunk = SoundBank.Clunk(Rate);

        Assert.True(clunk.Length < Rate / 2, "deberia durar menos de medio segundo");
        Assert.True(Rms(clunk, 0, clunk.Length / 8) > Rms(clunk, clunk.Length * 7 / 8, clunk.Length) * 5);
    }

    [Fact]
    public void ParametrosInvalidos_SeRechazan()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundBank.Thump(sampleRate: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundBank.Thump(seconds: 0));
    }
}
