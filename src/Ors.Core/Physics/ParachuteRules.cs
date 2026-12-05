using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>
/// Resultado de verificar si la nave puede desplegar sus paracaídas.
/// </summary>
/// <param name="CanDeploy">Indica si se cumplen todas las condiciones.</param>
/// <param name="Reason">Motivo del rechazo; cadena vacía cuando se puede desplegar.</param>
public readonly record struct ParachuteCheck(bool CanDeploy, string Reason);

/// <summary>
/// Fase de un paracaídas ya desplegado.
///
/// El paracaídas no se abre entero de golpe: primero queda a media apertura y
/// sólo cerca del suelo termina de abrirse. Las dos fases se distinguen porque
/// aportan distinta área de arrastre, no porque haya una animación.
/// </summary>
public enum ParachutePhase
{
    /// <summary>Media apertura: se despliega lejos del suelo y frena poco.</summary>
    Partial,

    /// <summary>Apertura total: el área completa de la pieza.</summary>
    Full,
}

/// <summary>
/// Reglas de despliegue y apertura de paracaídas.
///
/// Abrir el paracaídas no siempre tiene sentido: en el vacío el tejido no frena
/// nada, a demasiada velocidad se rompe, con la nave destruida o en el suelo no
/// hay nada que desplegar y a velocidad casi nula el paracaídas no llega a
/// inflarse. Una vez desplegado tampoco se abre entero: queda a media apertura
/// hasta que la nave baja lo suficiente. Estas condiciones viven fuera de la
/// nave porque dependen del vuelo (cuerpo, atmósfera, velocidad, altura) y no de
/// la pieza.
///
/// El modelo replica el dla obra de referencia
/// (<c>modulo de paracaidas</c>), donde el estado 1 es media
/// apertura, el 2 es apertura total y el paso de 1 a 2 ocurre por debajo del
/// 20 % de la altura máxima de despliegue, multiplicada por el factor de la
/// atmósfera del cuerpo.
/// </summary>
public static class ParachuteRules
{
    /// <summary>
    /// Densidad mínima del aire para que el paracaídas tenga efecto, en las
    /// unidades de densidad del juego. Por debajo el aire es prácticamente
    /// vacío y el despliegue no aporta nada.
    /// </summary>
    public const double MinDensity = 1e-5;

    /// <summary>
    /// Velocidad máxima relativa al aire para desplegar, en m/s. Por encima de
    /// este valor la presión dinámica rompe el tejido.
    ///
    /// Cita: <c>maxDeployVelocity = 250</c> en las filas 487 y 488 de
    ///
    /// paracaídas. La calibración anterior de 400 m/s no tenía origen en el
    /// la referencia.
    /// </summary>
    public const double MaxDeploySpeed = 250.0;

    /// <summary>
    /// Velocidad mínima relativa al aire para desplegar, en m/s. Con menos
    /// velocidad el aire no infla el tejido y el paracaídas no se abre.
    ///
    /// Cita: <c>modulo de paracaidas.cs:61</c>, <c>Location.velocity.magnitude &lt; 3.0</c>.
    /// </summary>
    public const double MinDeploySpeed = 3.0;

    /// <summary>
    /// Altura máxima de despliegue de referencia, en metros.
    ///
    /// La referencia guarda este valor por pieza; el catálogo actual todavía no
    /// tiene el dato, así que todas las piezas comparten el valor de la referencia
    /// del paracaídas principal. Las funciones que reciben la altura como
    /// parámetro permiten pasar la de una pieza concreta.
    ///
    /// Cita: <c>maxDeployHeight = 2500</c> en el referencia del módulo
    /// (<c>as-mono2/modulo de paracaidas.txt:10</c>).
    /// </summary>
    public const double MaxDeployHeight = 2_500.0;

    /// <summary>
    /// Fracción de la altura máxima de despliegue por debajo de la cual el
    /// paracaídas completa la apertura.
    ///
    /// La referencia tiene dos umbrales distintos, no uno. El despliegue manual
    /// (<c>modulo de paracaidas.cs:79</c>) abre entero por debajo de
    /// <c>maxDeployHeight * 0.2 * parachuteMultiplier</c>, sin resta. El paso
    /// automático (<c>modulo de paracaidas.cs:137</c>) usa la misma base menos 300 m:
    /// <c>maxDeployHeight * 0.2 * parachuteMultiplier - 300</c>. Esta
    /// simplificación usa el umbral manual, sin la resta.
    /// </summary>
    public const double FullOpenHeightFraction = 0.2;

    /// <summary>
    /// Fracción del área de la pieza que aporta la media apertura.
    ///
    /// Cita: la curva <c>drag</c> del módulo original vale 0 en el estado 0, 25
    /// en el 1 (media apertura) y 250 en el 2 (apertura total). En la referencia
    /// (<c> da la misma curva en las
    /// tres piezas del paracaídas (487, 488 y 853), así que la media apertura
    /// aporta 25/250 = 0.1 del área.
    ///
    /// El comentario anterior decía 0.06 y afirmaba que ése era el valor del
    /// paracaídas principal y de la variante <c>#18842</c>, apoyándose en
    /// <c>as-mono2/modulo de paracaidas.txt</c>. Ese archivo no está en el repositorio
    /// y el referencia lo contradice: la pieza principal (#487) también declara 25.
    /// </summary>
    public const double PartialAreaFraction = 25.0 / 250.0;

    /// <summary>
    /// Altura sobre la superficie por debajo de la cual el paracaídas pasa a
    /// apertura total, en metros.
    /// </summary>
    /// <param name="maxDeployHeight">Altura máxima de despliegue de la pieza, en metros.</param>
    /// <param name="parachuteMultiplier">Factor de paracaídas de la atmósfera del cuerpo.</param>
    public static double FullOpenAltitude(double maxDeployHeight, double parachuteMultiplier = 1.0)
        => maxDeployHeight * FullOpenHeightFraction * parachuteMultiplier;

    /// <summary>
    /// Fase que corresponde a un paracaídas desplegado a una altura dada. El
    /// límite es estricto: justo en el 20 % todavía queda a media apertura.
    /// </summary>
    /// <param name="heightAboveSurface">Altura sobre la superficie, en metros.</param>
    /// <param name="maxDeployHeight">Altura máxima de despliegue de la pieza, en metros.</param>
    /// <param name="parachuteMultiplier">Factor de paracaídas de la atmósfera del cuerpo.</param>
    public static ParachutePhase PhaseAt(
        double heightAboveSurface,
        double maxDeployHeight,
        double parachuteMultiplier = 1.0)
        => heightAboveSurface < FullOpenAltitude(maxDeployHeight, parachuteMultiplier)
            ? ParachutePhase.Full
            : ParachutePhase.Partial;

    /// <summary>
    /// Fase del paracaídas de la nave en el vuelo indicado. Sólo tiene sentido
    /// con el paracaídas ya desplegado; <see cref="EffectiveDeployedArea"/>
    /// ignora las piezas cerradas.
    /// </summary>
    /// <param name="simulator">Vuelo que aporta la altura y el cuerpo actual.</param>
    /// <param name="maxDeployHeight">Altura máxima de despliegue de la pieza, en metros.</param>
    public static ParachutePhase PhaseOf(FlightSimulator simulator, double maxDeployHeight = MaxDeployHeight)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        return PhaseAt(simulator.Altitude, maxDeployHeight, ParachuteMultiplier(simulator.CurrentBody));
    }

    /// <summary>Fracción del área de la pieza que aporta la fase indicada.</summary>
    public static double AreaFraction(ParachutePhase phase)
        => phase == ParachutePhase.Full ? 1.0 : PartialAreaFraction;

    /// <summary>
    /// Área de arrastre que aportan los paracaídas desplegados en la fase
    /// actual: la media apertura aporta una fracción y la apertura total el
    /// área completa de cada pieza.
    ///
    /// El área de cada pieza desplegada la suma
    /// <see cref="Ors.Core.Parts.Vessel.DeployedParachuteArea"/>; acá sólo se aplica la
    /// fracción de la fase. Una sola fórmula, un solo lugar: si cambia el
    /// conjunto de piezas que cuentan, cambia para el arrastre y para la regla
    /// a la vez.
    /// </summary>
    /// <param name="simulator">Vuelo que aporta la nave, la altura y el cuerpo actual.</param>
    /// <param name="maxDeployHeight">Altura máxima de despliegue de la pieza, en metros.</param>
    public static double EffectiveDeployedArea(
        FlightSimulator simulator,
        double maxDeployHeight = MaxDeployHeight)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        double fraction = AreaFraction(PhaseOf(simulator, maxDeployHeight));

        return simulator.Vessel.DeployedParachuteArea * fraction;
    }

    /// <summary>
    /// Verifica las condiciones de despliegue: la nave conserva un paracaídas
    /// sin abrir, el cuerpo actual tiene atmósfera con densidad suficiente, la
    /// velocidad relativa al aire está entre el mínimo y el máximo, y la nave no
    /// está destruida ni apoyada en el suelo.
    /// </summary>
    /// <param name="simulator">Vuelo que aporta el cuerpo, la atmósfera y la velocidad.</param>
    /// <returns>Si se puede desplegar y, cuando no, el motivo.</returns>
    public static ParachuteCheck CanDeploy(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        // Regla 4: una nave destruida o en el suelo no despliega nada.
        if (simulator.Mode == FlightMode.Destroyed)
        {
            return new ParachuteCheck(false, "la nave está destruida");
        }

        if (simulator.Mode == FlightMode.Landed)
        {
            return new ParachuteCheck(false, "la nave está apoyada en el suelo");
        }

        // El contacto con el agua ya termina el descenso por paracaídas.
        if (simulator.Mode == FlightMode.Splashed)
            return new ParachuteCheck(false, "la nave ya ha amerizado");

        // Regla 1: hace falta un paracaídas unido y todavía cerrado.
        if (!simulator.Vessel.HasUndeployedParachute)
        {
            return new ParachuteCheck(false, "no hay ningún paracaídas unido sin desplegar");
        }

        // Regla 2: sin atmósfera, o con aire demasiado tenue, no hay frenado.
        CelestialBody body = simulator.CurrentBody;
        if (body.Atmosphere is null)
        {
            return new ParachuteCheck(false, "el cuerpo actual no tiene atmósfera");
        }

        if (!double.IsFinite(simulator.AirDensity) || simulator.AirDensity <= MinDensity)
        {
            return new ParachuteCheck(false, "el aire es demasiado tenue para desplegar el paracaídas");
        }

        // Regla 3: la velocidad que cuenta es la relativa al aire, no la del suelo.
        double speed = AirRelativeVelocity(simulator).Magnitude;
        if (!double.IsFinite(speed))
            return new ParachuteCheck(false, "velocidad relativa al aire no válida");
        if (speed > MaxDeploySpeed)
        {
            return new ParachuteCheck(
                false,
                $"velocidad relativa al aire de {speed:0} m/s supera el máximo de {MaxDeploySpeed:0} m/s");
        }

        if (speed < MinDeploySpeed)
        {
            return new ParachuteCheck(
                false,
                $"velocidad relativa al aire de {speed:0.##} m/s queda por debajo del mínimo de {MinDeploySpeed:0} m/s");
        }

        return new ParachuteCheck(true, string.Empty);
    }

    /// <summary>Factor de paracaídas de la atmósfera del cuerpo; 1 si no tiene.</summary>
    private static double ParachuteMultiplier(CelestialBody body)
        => body.Atmosphere?.ParachuteMultiplier ?? 1.0;

    /// <summary>
    /// Velocidad de la nave relativa al aire.
    ///
    /// La atmósfera gira con el cuerpo, así que una nave quieta sobre el suelo ya
    /// tiene velocidad relativa. La cuenta es la misma que usa el arrastre y que
    /// mide el impacto: <see cref="CoRotation.AirRelativeVelocity"/> (item 568).
    /// Antes este archivo repetía la fórmula del viento porque el simulador no la
    /// exponía.
    /// </summary>
    private static Vec2d AirRelativeVelocity(FlightSimulator simulator)
        => CoRotation.AirRelativeVelocity(
            simulator.CurrentBody, simulator.RigidBody.Position, simulator.RigidBody.Velocity);
}
