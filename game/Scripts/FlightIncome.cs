using Ors.Core.Career;
using Ors.Core.Physics;

namespace Ors.Game;

/// <summary>
/// Ingreso de la carrera mientras se vuela: un aterrizaje completo, después de
/// un despegue real, acredita el premio de misión de <see cref="CareerRules"/>.
///
/// Es la única fuente de créditos del juego. Sin esto, una carrera nueva se
/// quedaba en los 1200 iniciales para siempre y las piezas caras del catálogo
/// nunca se desbloqueaban.
///
/// Se cuelga del aterrizaje y no del desafío porque el desafío se cumple una
/// sola vez por carrera y se guarda, mientras que el aterrizaje se repite una vez
/// por vuelo. Es además un logro que la escena ya detectaba: el mismo salto de
/// estado que dispara el sonido de aterrizaje.
///
/// El apoyo no paga. La nave arranca o se carga posada, y un cambio de apoyo a
/// vuelo sin separarse del suelo no es un vuelo: hace falta superar
/// <see cref="TakeoffAltitude"/>, el mismo kilómetro que el desafío de regreso
/// exige para dar el despegue por hecho.
/// </summary>
public sealed class FlightIncome
{
    /// <summary>
    /// Altura sobre la superficie que confirma que la nave despegó, en metros.
    /// Coincide con el paso de despegue del desafío de regreso.
    /// </summary>
    internal const double TakeoffAltitude = 1_000.0;

    private readonly CareerState _career;
    private FlightSimulator? _tracked;
    private bool _wasLanded;
    private bool _airborne;

    /// <exception cref="System.ArgumentNullException">La carrera es nula.</exception>
    public FlightIncome(CareerState career)
    {
        System.ArgumentNullException.ThrowIfNull(career);
        _career = career;
    }

    /// <summary>Estado de carrera que recibe los premios y aporta el saldo.</summary>
    public CareerState Career => _career;

    // Estado de la misión en curso; se arma durante el vuelo, no al cobrar.
    internal bool HasArmedLanding => _airborne;

    /// <summary>
    /// Mira el vuelo y acredita el premio cuando acaba de terminar un aterrizaje
    /// de un vuelo real. Devuelve los créditos acreditados; cero cuando no hubo
    /// premio.
    ///
    /// La condición es el salto a apoyado o amerizado, que el simulador da una
    /// sola vez por aterrizaje: quedarse apoyado no repite el cobro y volver a
    /// despegar arma el próximo. Cada aterrizaje cobrado deja su marca en el
    /// vuelo (<see cref="FlightSimulator.LandingPaid"/>), que viaja con la
    /// partida: una partida guardada antes de aterrizar vuelve a dejar la nave
    /// en el aire con la economía ya actualizada, y el aterrizaje repetido no se
    /// cobra dos veces (item 712). La salida física siguiente desde tierra o
    /// agua borra la marca; alcanzar la altura en un replay no la borra.
    /// </summary>
    /// <exception cref="System.ArgumentNullException">El vuelo es nulo.</exception>
    public double Observe(FlightSimulator flight)
    {
        System.ArgumentNullException.ThrowIfNull(flight);

        bool landed = flight.Mode is FlightMode.Landed or FlightMode.Splashed;
        bool tookOff = flight.Altitude >= TakeoffAltitude;

        if (!ReferenceEquals(flight, _tracked))
        {
            // Cambiar de nave en vuelo, o cargar una partida, empieza un
            // seguimiento nuevo. La nave que se toma ya apoyada no cobra un
            // aterrizaje que no hizo, y la que viene en el aire ya despego, asi
            // que su proximo aterrizaje es su mision. La marca de cobro no se
            // toca aca: la que trae el archivo dice si esa mision ya esta pagada.
            _tracked = flight;
            _wasLanded = landed;
            _airborne = !landed && tookOff;
        }
        else
        {
            // Una nueva salida observada desde tierra/agua no es el vuelo que
            // se cobró antes. En cambio, al cargar una nave YA en el aire,
            // alcanzar el umbral no borra el pago marcado por la carga: la
            // partida puede haberse guardado en pleno ascenso, debajo de 1 km.
            if (_wasLanded && flight.Mode is (FlightMode.Physics or FlightMode.OnRails))
            {
                flight.LandingPaid = false;
            }

            if (!_airborne && tookOff)
            {
                _airborne = true;
            }
        }

        double reward = 0.0;

        if (landed && !_wasLanded && _airborne)
        {
            _airborne = false;

            // El aterrizaje de este vuelo ya estaba cobrado antes de guardar: la
            // partida se cargo con la economia mas nueva que el vuelo. La marca
            // se consume sin pagar (item 712).
            if (flight.LandingPaid)
            {
                flight.LandingPaid = false;
            }
            else
            {
                reward = CareerRules.MissionReward;

                // Un catálogo sin piezas pagables deja el premio en cero; Award
                // rechaza los montos no positivos y no hay nada que acreditar.
                if (reward > 0.0)
                {
                    CareerRules.Award(_career, reward);
                    flight.LandingPaid = true;
                }
            }
        }

        _wasLanded = landed;
        return reward;
    }

    /// <summary>
    /// Marca el vuelo recién cargado como ya cobrado cuando la carrera tiene más
    /// misiones que las que declara la partida.
    ///
    /// Un aterrizaje cobrado escribe <c>carrera.json</c> pero no
    /// <c>partida.json</c>: la partida del vuelo en el aire queda con la foto de
    /// la carrera anterior al cobro. Al cargarla, ese vuelo repite el aterrizaje
    /// que ya se pagó y no se cobra otra vez (item 712).
    ///
    /// Lo llama la carga con la cifra que trae el archivo. Una partida cuyas
    /// misiones coinciden con la carrera está al día y su aterrizaje se cobra
    /// como siempre.
    /// </summary>
    public void MarkLandingPaidIfCareerAdvanced(FlightSimulator flight, int? careerMissionsAtSave)
    {
        System.ArgumentNullException.ThrowIfNull(flight);

        // Un archivo anterior al campo no declara la foto de la carrera: no hay
        // con que comparar y la partida vieja conserva su comportamiento.
        if (careerMissionsAtSave is int saved && _career.CompletedMissions > saved)
        {
            flight.LandingPaid = true;
        }
    }
}
