using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Casillas de sandbox de una partida: los trucos de vuelo que el jugador
/// enciende desde el menu de pausa.
///
/// Es un dato de la partida y no del jugador. La referencia guarda las casillas en
/// <c>WorldSettings.cheats</c>, junto a <c>mode</c> y <c>difficulty</c>, y las
/// copia a la pantalla al entrar al mundo; en ORS el mismo lugar es
/// <see cref="World.WorldSettings.Sandbox"/>. Ponerlas en
/// <see cref="Settings.GameSettings"/>, que es un archivo unico para todos los
/// mundos, haria que una partida de carrera heredara el combustible infinito que
/// se dejo encendido en otra.
///
/// Son cinco y no ocho. De las ocho casillas que la referencia declara en su
/// registro de estado, tres no tienen efecto que copiar: <c>noBurnMarks</c>
/// apaga marcas de quemado que ORS no dibuja, <c>infiniteBuildArea</c> abre un
/// limite que el editor de ORS no tiene y <c>partClipping</c> abre el
/// solapamiento de piezas, que toca la masa, el area frontal y la cobertura y
/// todavia no esta medido. La novena casilla de la pantalla de la referencia
/// (<c>infiniteOxygen</c>) no esta cableada a nada en su propio binario, asi que
/// implementarla aca seria una divergencia y no una paridad.
///
/// Cada casilla se aplica en un solo punto del vuelo: <see cref="InfiniteFuel"/>
/// en el drenaje de combustible de la nave, <see cref="NoGravity"/> en el unico
/// lector de gravedad del simulador, <see cref="NoAtmosphericDrag"/> en la
/// aplicacion de la fuerza de arrastre, <see cref="UnbreakableParts"/> en el
/// contacto con el terreno y <see cref="NoHeatDamage"/> en la consulta de la
/// pieza sobrecalentada. Ninguna cambia una formula: son guardas delante del
/// calculo que ya existe.
/// </summary>
/// <param name="InfiniteFuel">
/// Los tanques no se vacian: el motor enciende y empuja con el tanque lleno o
/// vacio. La referencia lo logra en <c>Flow.FlowNegative</c>, que no resta el
/// recurso; ORS lo hace en el drenaje de combustible, que es por donde pasan los
/// motores y el RCS.
/// </param>
/// <param name="NoGravity">
/// La gravedad vale cero salvo que la nave este en orbita, igual que
/// <c>Physics.FixedUpdate</c> de la referencia: una orbita cerrada cuyo periapsis no
/// vuelve a entrar en la atmosfera sigue cayendo hacia el cuerpo. Sin esa
/// excepcion, encender la casilla en orbita lanzaria la nave en linea recta.
/// </param>
/// <param name="NoAtmosphericDrag">
/// No se aplica la fuerza de arrastre. El calentamiento sigue su camino, porque
/// la referencia evalua la temperatura aparte
/// (<c>FixedUpdate_Reentry_And_Heating</c>).
/// </param>
/// <param name="UnbreakableParts">
/// El contacto con el terreno o el agua no rompe nada: no baja la integridad, no
/// se desprenden piezas y el golpe no destruye la nave. La etiqueta de la referencia
/// es «No Collision Damage».
/// </param>
/// <param name="NoHeatDamage">
/// La temperatura sube y se disipa igual, pero la pieza no se desprende por
/// sobrecalentamiento. La referencia no enfria la pieza: solo excluye la rotura.
/// </param>
public readonly record struct SandboxOptions(
    bool InfiniteFuel = false,
    bool NoGravity = false,
    bool NoAtmosphericDrag = false,
    bool UnbreakableParts = false,
    bool NoHeatDamage = false)
{
    /// <summary>
    /// Ninguna casilla encendida: el vuelo de siempre. Es el valor por defecto
    /// de una partida nueva y el de una partida guardada que no trae el bloque,
    /// asi que ninguna partida vieja cambia de comportamiento.
    /// </summary>
    public static SandboxOptions None { get; } = default;

    /// <summary>
    /// Indica si hay al menos una casilla encendida.
    ///
    /// Es lo que decide si el indicador del HUD se muestra (la referencia oculta
    /// el panel de trucos cuando no hay ninguno) y si el bloque viaja al
    /// archivo: una partida sin trucos escribe el mismo archivo que antes de
    /// que existieran.
    /// </summary>
    public bool Any => InfiniteFuel || NoGravity || NoAtmosphericDrag || UnbreakableParts || NoHeatDamage;

    /// <summary>
    /// Escribe las casillas en el vuelo indicado. El simulador es el dueno del
    /// valor y lo comparte con su nave, porque el drenaje de combustible esta en
    /// la nave y tiene que ver el mismo estado que el resto del vuelo.
    /// </summary>
    public void ApplyTo(FlightSimulator simulator)
    {
        System.ArgumentNullException.ThrowIfNull(simulator);

        simulator.Sandbox = this;
    }

    /// <summary>
    /// Rellena los tanques de combustible de la nave, que es lo que hace el
    /// boton de la referencia (<c>SandboxSettings.Refill</c>): recorre los modulos y
    /// suma la capacidad menos lo que queda.
    ///
    /// Devuelve cuantos tanques recibieron combustible. Un tanque ya lleno no
    /// cuenta: el aviso de la pantalla dice cuantos se rellenaron, no cuantos se
    /// miraron.
    /// </summary>
    public static int Refill(Vessel vessel)
    {
        System.ArgumentNullException.ThrowIfNull(vessel);

        int filled = 0;

        foreach (PartInstance part in vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            double capacity = part.Definition.ResourceCapacity(ResourceId.Fuel);

            if (capacity <= 0.0 || part.Amount(ResourceId.Fuel) >= capacity)
            {
                continue;
            }

            part.SetAmount(ResourceId.Fuel, capacity);
            filled++;
        }

        // La masa cargada cambio: el centro de masa y la inercia del paso
        // siguiente tienen que salir del estado nuevo.
        if (filled > 0)
        {
            vessel.RecalculateMassProperties();
        }

        return filled;
    }
}
