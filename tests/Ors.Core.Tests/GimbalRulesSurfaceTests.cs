using System.Reflection;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Superficie del interruptor del cardán visto desde afuera del núcleo.
///
/// El único dato que la presentación necesita es el resultado de
/// <see cref="GimbalRules.Toggle"/>: cuántos motores aceptaron la conmutación y
/// en qué estado quedaron. La lista de motores es cómo la regla llega a ese
/// resultado, no un dato que otro frente consuma, así que no forma parte de la
/// superficie pública.
/// </summary>
public class GimbalRulesSurfaceTests
{
    /// <summary>
    /// El criterio de "motor con cardán" tiene un solo dueño: la regla. Si la
    /// lista vuelve a ser pública, la presentación puede recorrerla y rehacer la
    /// cuenta por su lado, que es el defecto que este caso impide reponer.
    /// </summary>
    [Fact]
    public void Motors_NoFormaParteDeLaSuperficiePublica()
    {
        const BindingFlags superficie = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
        string[] nombres = typeof(GimbalRules)
            .GetMethods(superficie)
            .Select(metodo => metodo.Name)
            .ToArray();

        Assert.DoesNotContain("Motors", nombres);
        Assert.Contains("Toggle", nombres);
    }
}
