namespace Ors.Core.Telemetry;

/// <summary>
/// Tipos de suceso de vuelo que la bitacora registra.
///
/// Son los que el simulador puede medir de verdad: contacto con la superficie,
/// destruccion por impacto, orbita estable alcanzada, entrada en la atmosfera y
/// acople consumado. La referencia dla obra de referencia declara once tipos
/// (aterrizaje, acople, orbita, cambio de esfera, choque, atmosfera, altura,
/// reingreso, salida de capsula, bandera y roca recogida); los dos ultimos no
/// existen en ORS y no se inventan. Los demas quedan para las unidades que
/// agreguen la mecanica que los produce.
///
/// El nombre del miembro es el que usa el HUD para pedir su frase a la tabla
/// (`hud.log.event.<nombre>`), asi que renombrarlo cambia la clave. Lo vigila
/// <c>TelemetryEventTests</c>.
/// </summary>
public enum FlightEventKind
{
    /// <summary>La nave toco el terreno o el agua y quedo apoyada o flotando.</summary>
    Landed,

    /// <summary>La nave se destruyo al golpear el terreno o el agua.</summary>
    Crashed,

    /// <summary>La nave quedo en una orbita cerrada por encima de la atmosfera.</summary>
    Orbit,

    /// <summary>La nave entro en la atmosfera del cuerpo actual viniendo de afuera.</summary>
    Reentry,

    /// <summary>Dos naves se acoplaron y la invitada paso a formar parte del anfitrion.</summary>
    Docked,
}

/// <summary>
/// Un suceso de vuelo con su instante de mision y el dato que lo acompana.
///
/// <see cref="Detail"/> solo lleva dato el acople (el nombre de la nave que se
/// fusiono); el resto va vacio y la frase que ve el jugador sale de la tabla.
/// Es un dato, no una frase: el HUD no lo traduce y solo le quita los acentos.
/// </summary>
public readonly record struct FlightEvent(double Time, FlightEventKind Kind, string Detail);
