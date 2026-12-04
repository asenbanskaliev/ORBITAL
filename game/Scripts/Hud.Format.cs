using Ors.Core.Challenges;
using Ors.Core.Orbital;

namespace Ors.Game;

/// <summary>
/// Renglones de telemetria que el vuelo no decide: reciben las cifras que el
/// nucleo ya calcula (altura, radios de la orbita, deltas de la maniobra, el
/// historial de la mision) y devuelven el texto tal como lo ve el jugador.
///
/// Antes vivian sueltos dentro de <see cref="Hud.TelemetryText"/> y de
/// <c>FormatDistance</c>, asi que ninguna escena podia afirmarlos: para
/// comprobar "Altura 100.00 km" habia que copiar la regla de m/km/Mm dentro de
/// la prueba, justo lo que el resto del autotest evita. Ahora la regla tiene un
/// solo autor aca y la escena contrasta el renglon medido contra esta misma
/// pieza con las cifras del vuelo.
///
/// Solo formatea: no lee del simulador ni decide nada. Las palabras salen de la
/// tabla (`hud.telemetry.*`, `hud.pause.*` y los avisos de `hud.notice.*`) y las
/// cifras y las unidades viven en esa misma frase, para que la traduccion no
/// mueva un numero ni una unidad. El texto va
/// sin acentos, con tres espacios como separador de celdas (el mismo que usan
/// las demas lineas del HUD) y con las unidades del proyecto: metros, toneladas,
/// m/s, segundos, horas y grados.
/// </summary>
public partial class Hud
{
    /// <summary>
    /// Renglon de altura. Es el primero del HUD y la cifra que el jugador mira
    /// en cada ascenso.
    /// </summary>
    public static string AltitudeLine(double meters)
        => TelemetryLine("hud.telemetry.altitude", Distance(meters));

    /// <summary>
    /// Renglon de la orbita actual: apoapsis y periapsis sobre la superficie del
    /// cuerpo, sacandole el radio al radio orbital. Sin orbita (apoyada, en
    /// vuelo atmosferico) la linea lo dice en vez de mostrar dos ceros.
    /// "apoapsis" y "periapsis" se escriben igual en los dos idiomas, asi que su
    /// clave conserva el mismo texto.
    /// </summary>
    public static string OrbitLine(ConicOrbit? orbit, double bodyRadius)
        => orbit is null
            ? Localized("hud.telemetry.orbit.none")
            : TelemetryLine(
                "hud.telemetry.orbit",
                Distance(orbit.Apoapsis - bodyRadius),
                Distance(orbit.Periapsis - bodyRadius));

    /// <summary>
    /// Renglon de la maniobra planificada: cuanto falta para el nodo, el reparto
    /// prograde/radial con su signo, el total y la quema que pide. La quema es
    /// infinita cuando la nave no tiene motor encendido, y ese caso se nombra en
    /// vez de imprimir "Infinity".
    /// </summary>
    public static string NodeLine(
        double untilSeconds,
        double progradeDeltaV,
        double radialDeltaV,
        double totalDeltaV,
        double burnSeconds)
    {
        string burn = double.IsInfinity(burnSeconds)
            ? Localized("hud.telemetry.node.noEngine")
            : $"{burnSeconds:0.0} s";

        return "\n" + TelemetryLine(
            "hud.telemetry.node",
            untilSeconds,
            progradeDeltaV,
            radialDeltaV,
            totalDeltaV,
            burn);
    }

    /// <summary>
    /// Celda de la ventana de salida de una transferencia: la espera hasta la
    /// proxima geometria, o el aviso de que no se encontro ninguna dentro del
    /// horizonte de busqueda del planificador.
    /// </summary>
    public static string WindowText(bool hasWindow, double waitHours)
        => hasWindow
            ? TelemetryLine("hud.telemetry.window", waitHours)
            : Localized("hud.telemetry.window.none");

    /// <summary>
    /// Renglon del destino elegido con el plan ya calculado: delta-v total y su
    /// reparto entre salida y llegada, duracion del viaje y ventana de salida.
    /// Las cifras las produce <see cref="TransferPlanner"/>; aca solo se
    /// escriben.
    /// </summary>
    public static string TransferLine(
        string targetName,
        double totalDeltaV,
        double departureDeltaV,
        double arrivalDeltaV,
        double transferHours,
        string window)
        => "\n" + TelemetryLine(
            "hud.telemetry.target",
            targetName,
            totalDeltaV,
            departureDeltaV,
            arrivalDeltaV,
            transferHours,
            window);

    /// <summary>
    /// Clave de la tabla para el motivo con el que <see cref="TransferPlanner"/>
    /// anula el plan. Mismo reparto que en el motivo de la torre: el nucleo
    /// entrega el dato (<see cref="TransferBlock"/>) y la frase la pone la tabla.
    /// </summary>
    private static string TransferBlockKey(TransferBlock block) => block switch
    {
        TransferBlock.ShipNotInOrbit => "hud.telemetry.noPlan.shipNotInOrbit",
        TransferBlock.TargetWithoutOrbit => "hud.telemetry.noPlan.targetWithoutOrbit",
        TransferBlock.UnknownCentralMass => "hud.telemetry.noPlan.unknownCentralMass",
        TransferBlock.UnmeasurableShipOrbit => "hud.telemetry.noPlan.unmeasurableShipOrbit",
        TransferBlock.OpenTargetOrbit => "hud.telemetry.noPlan.openTargetOrbit",
        TransferBlock.SameOrbit => "hud.telemetry.noPlan.sameOrbit",
        _ => string.Empty,
    };

    /// <summary>Motivo del planificador en el idioma activo.</summary>
    private static string TransferBlockText(TransferBlock block)
        => Localized(TransferBlockKey(block));

    /// <summary>
    /// Renglon del destino cuando el planificador no da plan. El motivo es un
    /// dato del nucleo (<see cref="TransferBlock"/>) y la frase sale de la tabla:
    /// aca solo se elige la clave, y sin motivo no se inventa una causa.
    /// </summary>
    public static string NoPlanLine(string targetName, TransferBlock? block)
        => block is null
            ? "\n" + TelemetryLine("hud.telemetry.target.noPlan", targetName)
            : "\n" + TelemetryLine(
                "hud.telemetry.target.noPlanReason",
                targetName,
                TransferBlockText(block.Value));

    /// <summary>
    /// Resumen de la mision a partir del historial de vuelo, no del instante
    /// actual: altura y velocidad maximas, calor maximo y combustible del
    /// principio al final.
    /// </summary>
    public static string MissionLine(
        double peakAltitude,
        double peakSpeed,
        double peakTemperature,
        double initialFuel,
        double finalFuel)
        => "\n" + TelemetryLine(
            "hud.telemetry.mission",
            Distance(peakAltitude),
            peakSpeed,
            peakTemperature,
            initialFuel,
            finalFuel);

    /// <summary>
    /// Renglon del tripulante que esta afuera: lo que le queda de mochila y
    /// hacia donde mira. El angulo llega en grados porque el HUD ya lo convirtio
    /// con <see cref="Ors.Core.Numerics.MathUtil.Rad2Deg"/>. "EVA" es la sigla y
    /// se escribe igual en los dos idiomas.
    /// </summary>
    public static string EvaLine(
        string name,
        double propellant,
        double maxPropellant,
        double angleDegrees)
        => "\n" + TelemetryLine(
            "hud.telemetry.eva",
            name,
            propellant,
            maxPropellant,
            angleDegrees);

    /// <summary>
    /// Linea de la tripulacion: cuantos van a bordo y, si hay uno afuera, su
    /// nombre y el oxigeno que le queda. Antes la armaba el vuelo a mano, asi que
    /// con la interfaz en ingles seguia diciendo "Tripulacion 1/1 a bordo"
    /// (item 543).
    /// </summary>
    public static string CrewLine(int inside, int total, string? outsideName, double outsideOxygen)
    {
        string line = TelemetryLine("hud.telemetry.crew", inside, total);

        return outsideName is null
            ? line
            : line + TelemetryLine("hud.telemetry.crew.outside", outsideName, outsideOxygen);
    }

    /// <summary>Nombre de un tripulante nuevo, en el idioma activo.</summary>
    public static string CrewName(int index) => TelemetryLine("hud.telemetry.crew.name", index);

    /// <summary>
    /// Linea del desafio en curso: lo nombra y dice el paso pendiente, o si ya se
    /// cumplio o fallo. El nombre y el paso vienen del catalogo y ya estan en el
    /// idioma activo (item 555): la frase que los arma sale de la tabla y el dato
    /// tambien.
    /// </summary>
    public static string ChallengeLine(Challenge challenge)
    {
        System.ArgumentNullException.ThrowIfNull(challenge);

        string state = challenge.Completed
            ? Localized("hud.telemetry.challenge.done")
            : challenge.Failed
                ? Localized("hud.telemetry.challenge.failed")
                : challenge.NextStep?.Description ?? string.Empty;

        return TelemetryLine("hud.telemetry.challenge", challenge.Name, state);
    }

    /// <summary>
    /// Linea del tutorial de vuelo: el paso que toca y su ayuda. El titulo y la
    /// ayuda los entrega <see cref="Ors.Core.Tutorials.FlightTutorial"/> ya en el
    /// idioma activo (item 555).
    /// </summary>
    public static string TutorialLine(int step, int total, string title, string hint)
        => TelemetryLine("hud.telemetry.tutorial", step, total, title, hint);

    /// <summary>
    /// Aviso del paso del tutorial que se acaba de cumplir. El titulo del paso es
    /// un dato del tutorial; el "listo" es la frase de la tabla.
    /// </summary>
    public static string StepDoneNotice(string title)
        => TelemetryLine("hud.notice.stepDone", title);

    /// <summary>Aviso del silencio de audio, encendido o apagado.</summary>
    public static string AudioMessage(bool muted)
        => Localized(muted ? "hud.notice.audioOff" : "hud.notice.audioOn");

    /// <summary>Aviso del cambio de vista: sistema o vuelo.</summary>
    public static string ViewMessage(bool systemView)
        => Localized(systemView ? "hud.notice.systemView" : "hud.notice.flightView");

    /// <summary>
    /// Aviso del aterrizaje que cobra: el premio y el saldo que queda. Es la
    /// unica via de ingreso de la carrera y el vuelo lo manda por el mismo
    /// camino que los otros avisos (<see cref="Hud.ShowMessage"/>), asi que la
    /// frase vive en la tabla como ellos y no escrita al lado del llamador
    /// (item 723, fila X27 de C23-B).
    /// </summary>
    public static string LandedPaidNotice(double reward, double funds)
        => TelemetryLine("hud.notice.landingPaid", reward, funds);

    /// <summary>
    /// Linea de estado de la pausa: la altura y la velocidad del instante y la
    /// orbita, o el aviso de que no hay orbita. Es la misma cifra que la
    /// telemetria, con la redaccion corta que ya tenia la pausa, y la cima de la
    /// orbita se corta a metros enteros como antes.
    /// </summary>
    public static string PauseStatusLine(
        double altitude,
        double speed,
        ConicOrbit? orbit,
        double bodyRadius)
        => TelemetryLine(
            "hud.pause.status",
            Distance(altitude),
            speed,
            orbit is null
                ? Localized("hud.telemetry.orbit.none")
                : TelemetryLine(
                    "hud.pause.status.orbit",
                    (int)(orbit.Apoapsis - bodyRadius)));

    /// <summary>
    /// Distancia con la unidad que le corresponde al tamano: metros con un
    /// decimal por debajo del kilometro, kilometros con dos hasta el megametro y
    /// megametros con tres de ahi en adelante. Es la unica copia de la regla: la
    /// usan la altura, la orbita y el resumen de la mision.
    /// </summary>
    public static string Distance(double meters)
    {
        double absolute = System.Math.Abs(meters);
        if (absolute >= 1_000_000)
        {
            return $"{meters / 1_000_000:0.000} Mm";
        }

        if (absolute >= 1_000)
        {
            return $"{meters / 1_000:0.00} km";
        }

        return $"{meters:0.0} m";
    }
}
