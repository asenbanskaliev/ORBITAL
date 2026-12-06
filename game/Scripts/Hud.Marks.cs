using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.World;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Hud : CanvasLayer
{
    /// <summary>
    /// Marca que se agrega a la linea de modo mientras el piloto de ascenso
    /// sigue volando. Sale de la fase real del piloto y no de una bandera
    /// copiada: en la fase final (<see cref="AscentGuidance.OrbitReached"/>) el
    /// nucleo ya entrego la insercion y la marca desaparece. La frase vive en la
    /// tabla (`hud.marks.autopilot`), sin acentos, como el resto del HUD.
    /// </summary>
    internal static string AutopilotMark(AscentGuidance? guidance)
        => guidance is null || guidance.OrbitReached ? string.Empty : Localized("hud.marks.autopilot");

    /// <summary>
    /// Marca permanente de anclaje, companera de <see cref="AutopilotMark"/> en
    /// la linea de modo. Una nave anclada queda sujeta al suelo como base
    /// planetaria y el nucleo lo publica en <see cref="Vessel.IsAnchored"/>, pero
    /// hasta ahora ninguna linea del HUD lo nombraba: anclar no cambiaba nada
    /// visible. No recalcula nada, solo lee la bandera. La frase vive en la tabla
    /// (`hud.marks.anchor`), sin acentos, como el resto del HUD.
    /// </summary>
    internal static string AnchorMark(Vessel vessel)
        => vessel.IsAnchored ? Localized("hud.marks.anchor") : string.Empty;

    /// <summary>
    /// Umbral de integridad por debajo del cual el HUD avisa que una pieza esta
    /// danada, de 0 a 1.
    ///
    /// Es una perilla de presentacion, no de fisica. La base repara cualquier
    /// pieza con integridad menor que 1 (<see cref="BaseRules.HasDamagedParts"/>),
    /// pero avisar por un rasguno de decimas de punto convertiria la marca en
    /// ruido permanente. 0,9 marca una decima parte perdida o mas: dano que el
    /// jugador puede decidir reparar y que, redondeado, se lee siempre por
    /// debajo del 100 %. La reparacion sigue atendiendo todo lo que este por
    /// debajo de 1, que es un conjunto mas amplio.
    /// </summary>
    private const double DamageWarnThreshold = 0.9;

    /// <summary>
    /// Marca condicional de dano para la linea de modo, companera de
    /// <see cref="AutopilotMark"/> y <see cref="AnchorMark"/>. Aparece solo si
    /// alguna pieza unida quedo por debajo de <see cref="DamageWarnThreshold"/>
    /// y nombra la mas danada con la integridad que le queda, para que el
    /// jugador sepa cual reparar y cuanto le falta. Con varias piezas danadas
    /// gana la mas danada; el Id desempata como en la reparacion de la base,
    /// para que el texto no dependa del orden en que se armo la nave.
    ///
    /// Solo lee <see cref="PartInstance.Integrity"/>: no recalcula dano ni
    /// fisica. El nombre sale del DisplayName de la pieza con las tildes
    /// quitadas, porque el HUD se escribe sin acentos, y el nombre NO se
    /// traduce: es un dato del catalogo, no texto de interfaz. La frase con su
    /// cifra y su porcentaje vive en la tabla (`hud.marks.damage`).
    /// </summary>
    internal static string DamageMark(Vessel vessel)
    {
        PartInstance? worst = vessel.Parts
            .Where(part => part.Attached && part.Integrity < DamageWarnThreshold)
            .OrderBy(part => part.Integrity)
            .ThenBy(part => part.Id)
            .FirstOrDefault();

        if (worst is null)
        {
            return string.Empty;
        }

        int percent = (int)System.Math.Round(worst.Integrity * 100.0);
        return string.Format(Localized("hud.marks.damage"), AccentFree(PartDisplayNames.InCurrentLanguage(worst.Definition, compact: true)), percent);
    }

    /// <summary>
    /// Copia del texto sin marcas diacriticas: el HUD se escribe sin acentos y
    /// los nombres de las piezas si los llevan ("Capsula pequena"). Solo cambia
    /// la escritura, no el dato.
    ///
    /// Es <c>internal</c> porque la prueba de carrera rehace la misma linea
    /// desde el catalogo: si el dato lleva tilde y el HUD lo publica sin ella,
    /// la comparacion falla por un motivo que no es el que se mide. Una sola
    /// regla, dos lectores (items 555 y 556).
    /// </summary>
    internal static string AccentFree(string text)
    {
        string decomposed = text.Normalize(System.Text.NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);

        foreach (char letter in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(letter)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                builder.Append(letter);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Distancia entre puertos, en metros, hasta la que el HUD publica la senal
    /// de acople.
    ///
    /// Es una perilla de presentacion, no de fisica: la regla de atraque exige
    /// 2 m (<see cref="DockingRules.MaxDistance"/>), y con esa misma distancia
    /// como umbral de aviso el jugador solo se enteraria cuando ya esta encima,
    /// justo cuando el texto "falta 1,2 m" mas sirve. 50 m cubre los ultimos
    /// segundos de una aproximacion normal sin nombrar a cada nave que pasa en
    /// la misma orbita.
    /// </summary>
    private const double DockingNoticeRange = 50.0;

    /// <summary>
    /// Linea de acople: cual de las tres condiciones falla y cuanto falta, o el
    /// visto bueno cuando se cumplen las tres. Lleva salto de linea adelante
    /// porque es condicional, como la de descenso.
    ///
    /// No recalcula nada: los valores llegan de <see cref="DockingRules.Evaluate"/>,
    /// la misma medicion que decide el atraque en el vuelo. Si fallaran dos
    /// condiciones a la vez gana la distancia, que es la que el jugador tiene
    /// que corregir primero para acercarse; despues la velocidad y despues el
    /// angulo, el orden en que se resuelve una aproximacion. La frase entera,
    /// con su cifra y su unidad, vive en la tabla (`hud.marks.dock.*`).
    /// </summary>
    private static string DockingLine(DockingCheck check)
    {
        if (!check.HasPorts)
        {
            return string.Empty;
        }

        if (!check.DistanceOk)
        {
            return string.Format(
                Localized("hud.marks.dock.far"),
                check.Distance - DockingRules.MaxDistance);
        }

        if (!check.SpeedOk)
        {
            return string.Format(
                Localized("hud.marks.dock.fast"),
                check.RelativeSpeed - DockingRules.MaxRelativeSpeed);
        }

        if (!check.AngleOk)
        {
            return string.Format(
                Localized("hud.marks.dock.turn"),
                check.AngleError * MathUtil.Rad2Deg);
        }

        return Localized("hud.marks.dock.range");
    }

    /// <summary>
    /// Aviso del acople ya consumado, el que queda debajo de la telemetria
    /// cuando la linea "Acople:" se va.
    ///
    /// La linea se apaga en el mismo paso en que la otra nave sale de la flota
    /// (<see cref="VesselFleet.Remove"/>), asi que sin este texto el jugador ve
    /// desaparecer la senal y una nave sin saber si acoplo o si perdio algo. El
    /// nombre y la masa llegan ya medidos: la masa es la resultante que la
    /// fusion dejo en el anfitrion (<see cref="VesselMerge.TryMerge"/>) y es la
    /// misma que publica la linea de combustible, asi que el HUD no recalcula
    /// nada. La frase, con la masa y su unidad, vive en la tabla
    /// (`hud.marks.docked`), sin acentos como el resto del HUD.
    /// </summary>
    internal static string DockedNotice(string guestName, double totalMass)
        => string.Format(Localized("hud.marks.docked"), guestName, totalMass);

    /// <summary>
    /// Senal de acople del vuelo actual, o vacia cuando no aplica. Aparece solo
    /// si esta nave tiene un puerto unido y hay otra nave en el mismo cuerpo con
    /// sus puertos a menos de <see cref="DockingNoticeRange"/>; con varias
    /// vecinas gana la del puerto mas cercano. Sin puerto en la vecina tampoco
    /// hay linea: el atraque es imposible y avisar seria ruido.
    ///
    /// No calcula fisica: cada par se mide con <see cref="DockingRules.Evaluate"/>.
    /// </summary>
    internal string DockingText()
    {
        if (Fleet is null || Fleet.Count == 0)
        {
            return string.Empty;
        }

        DockingCheck? nearest = null;

        foreach (FlightSimulator other in Fleet)
        {
            if (ReferenceEquals(other, Sim) || other.CurrentBody != Sim.CurrentBody)
            {
                continue;
            }

            if (other.Mode == FlightMode.Destroyed)
            {
                continue;
            }

            DockingCheck check = DockingRules.Evaluate(Vessel, Sim.RigidBody, other.Vessel, other.RigidBody);

            if (!check.HasPorts || check.Distance > DockingNoticeRange)
            {
                continue;
            }

            if (nearest is null || check.Distance < nearest.Value.Distance)
            {
                nearest = check;
            }
        }

        return nearest is null ? string.Empty : DockingLine(nearest.Value);
    }

    /// <summary>
    /// Linea de descenso contra la velocidad terminal del modelo de arrastre,
    /// precedida y seguida de su salto de linea. Devuelve cadena vacia cuando no
    /// hay aire suficiente: en el vacio no existe velocidad terminal y la linea
    /// no tendria nada que informar. Tampoco aparece con la nave apoyada, en el
    /// agua ni destruida, donde no hay descenso que medir.
    ///
    /// No calcula fisica: la terminal sale de <see cref="DragModel.TerminalVelocity"/>
    /// con la densidad, el area frontal, el paracaidas desplegado y el factor
    /// efectivo que publica el vuelo
    /// (<see cref="FlightSimulator.EffectiveParachuteMultiplier"/>, el del cuerpo
    /// por el de la dificultad). El HUD solo formatea el resultado, y la gravedad
    /// la pide a la misma puerta que el paso de rodadura
    /// (<see cref="FlightSimulator.ContactGravityMagnitudeAt"/>) en vez de leerla
    /// del cuerpo por su cuenta.
    /// </summary>
    private string DescentText()
    {
        if (Sim.Mode is FlightMode.Landed or FlightMode.Splashed or FlightMode.Destroyed)
        {
            return string.Empty;
        }

        double density = Sim.AirDensity;
        if (!(density > ParachuteRules.MinDensity))
        {
            // En Luna y otros cuerpos sin aire no existe velocidad terminal.
            // Ofrecemos una sola línea de frenado ideal cerca del terreno.
            if (Sim.Mode != FlightMode.Physics || Sim.VerticalSpeed >= 0
                || Sim.Altitude > 10_000 || Sim.Altitude <= 0)
                return string.Empty;
            double? distance = FlightEnvelope.IdealBrakingDistance(Sim);
            return distance is double meters
                ? string.Format(Localized("hud.marks.braking.ideal"), meters)
                : Localized("hud.marks.braking.unavailable");
        }

        double gravity = Sim.ContactGravityMagnitudeAt(Sim.RigidBody.Position);

        // El vuelo es el unico dueño del factor efectivo: multiplicar aca el
        // factor del cuerpo por el del ajuste era una segunda copia del producto
        // y, cuando la formula del vuelo cambiaba, las dos copias seguian
        // coincidiendo en el valor viejo. Se lee lo que el vuelo aplica en cada
        // paso de arrastre y el HUD solo formatea.
        double parachuteMultiplier = Sim.EffectiveParachuteMultiplier;

        double terminal = DragModel.TerminalVelocity(
            Vessel.TotalMass,
            gravity,
            density,
            Vessel.DragArea,
            ParachuteRules.EffectiveDeployedArea(Sim),
            parachuteMultiplier);

        if (!double.IsFinite(terminal) || terminal <= 0)
        {
            return string.Empty;
        }

        // La velocidad actual es la de descenso: positiva hacia abajo. El signo
        // del VerticalSpeed es el opuesto porque el nucleo lo mide positivo al
        // ascender.
        double descent = System.Math.Max(-Sim.VerticalSpeed, 0.0);
        string state = Sim.VerticalSpeed > 0
            ? Localized("hud.marks.descent.ascending")
            : DescentState(descent, terminal);

        // Cada numero lleva su unidad y el segundo se nombra. Dos numeros con
        // una sola unidad dejaban al jugador adivinando cual era la caida de
        // ahora y cual la terminal, y el manual tenia que explicarlo. La frase
        // entera vive en la tabla (`hud.marks.descent`), con sus dos cifras, sus
        // unidades y el hueco del estado.
        //
        // Lleva salto de linea adelante y atras: la linea es condicional, y sin
        // el de cierre se pegaba a la de orbita que viene detras ("frenando-
        // apoapsis 4,52 km").
        return string.Format(Localized("hud.marks.descent"), descent, terminal, state);
    }

    /// <summary>
    /// Estado de la linea de descenso comparando la velocidad actual con la
    /// terminal. El margen del 5 % es el que separa "casi terminal" de los otros
    /// dos estados: sin el, el ruido numerico haria parpadear el texto entre
    /// "frenando" y "superando la terminal" al llegar al equilibrio. Cada estado
    /// es una frase de la tabla (`hud.marks.descent.*`).
    /// </summary>
    private static string DescentState(double descent, double terminal)
    {
        double margin = terminal * 0.05;
        if (descent > terminal + margin)
        {
            return Localized("hud.marks.descent.above");
        }

        if (descent >= terminal - margin)
        {
            return Localized("hud.marks.descent.near");
        }

        return Localized("hud.marks.descent.braking");
    }

    /// <summary>
    /// Fase del piloto de maniobra en palabras del HUD. El enum se llama en
    /// ingles porque es codigo (<see cref="BurnPhase"/>), pero el jugador no
    /// tiene por que leer "Waiting" ni "Align": aca cada valor pide su clave a
    /// esta tabla (`hud.phase.burn.*`) y la frase entera sale de la tabla, igual
    /// que la telemetria desde el 424. Antes de esa mudanza media frase quedaba
    /// en castellano y con el idioma en ingles se leia "Pilot en espera".
    ///
    /// El ultimo caso devuelve la clave de "desconocido" en vez de imprimir el
    /// nombre del enum: si aparece una fase nueva, el HUD la muestra como
    /// desconocida y la prueba del HUD lo delata, en vez de filtrar un
    /// identificador interno.
    /// </summary>
    internal static string BurnPhaseKey(BurnPhase phase) => phase switch
    {
        BurnPhase.Waiting => "hud.phase.burn.waiting",
        BurnPhase.Align => "hud.phase.burn.align",
        BurnPhase.Burn => "hud.phase.burn.burn",
        BurnPhase.Done => "hud.phase.burn.done",
        BurnPhase.Aborted => "hud.phase.burn.aborted",
        _ => "hud.phase.burn.unknown",
    };

    internal static string BurnPhaseText(BurnPhase phase) => Localized(BurnPhaseKey(phase));

    /// <summary>
    /// Fase de la transferencia automatica en palabras del HUD, por el mismo
    /// motivo que <see cref="BurnPhaseText"/>: <see cref="TransferPhase"/> es un
    /// nombre de codigo, no texto de pantalla, y la clave de cada fase vive en
    /// la tabla (`hud.phase.transfer.*`).
    /// </summary>
    internal static string TransferPhaseKey(TransferPhase phase) => phase switch
    {
        TransferPhase.WaitWindow => "hud.phase.transfer.waitWindow",
        TransferPhase.Departure => "hud.phase.transfer.departure",
        TransferPhase.Coast => "hud.phase.transfer.coast",
        TransferPhase.Targeting => "hud.phase.transfer.targeting",
        TransferPhase.Capture => "hud.phase.transfer.capture",
        TransferPhase.Done => "hud.phase.transfer.done",
        TransferPhase.Aborted => "hud.phase.transfer.aborted",
        _ => "hud.phase.transfer.unknown",
    };

    internal static string TransferPhaseText(TransferPhase phase) => Localized(TransferPhaseKey(phase));
}
