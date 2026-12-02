using Ors.Core.Career;
using Ors.Core.Physics;

namespace Ors.Core.World;

/// <summary>
/// Ajustes con los que se crea un mundo nuevo.
///
/// Es el homonimo de la pantalla de creacion de mundo de la referencia: lo que el
/// jugador elige antes de que exista la partida y que despues viaja con ella, de
/// modo que la partida guardada se vuelva a abrir en el mundo en el que se jugo.
///
/// Solo entran los ajustes que este simulador puede cambiar de verdad. Los del
/// jugador son tres:
///
/// 1. La dificultad, que elige el preset con el que se construye el sistema
///    (escala de radios y distancias, atmósfera y piezas). Ver
///    <see cref="DefaultSolarSystem.Create(WorldSettings)"/>. Un sistema propio
///    la reusa sólo como balance, y por eso el registro declara cuál de las dos
///    semánticas vale en <see cref="DifficultyScalesBodies"/> (item 493).
/// 2. La semilla del terreno, que cambia el relieve de todos los cuerpos. Ver
///    <see cref="TerrainGenerator"/>.
/// 3. Las casillas de sandbox, que no cambian la creacion del mundo sino las
///    reglas del vuelo que ese mundo juega. Ver <see cref="Sandbox"/>.
///
/// Quedan afuera, y se declaran como diferencia en la documentacion de la
/// unidad, la resolucion con la que se dibuja el mundo, la escala libre y la
/// cantidad de cuerpos: el nucleo no los parametriza. La escala existe solo
/// como preset de dificultad, el terreno se muestrea con los pasos fijos de
/// <see cref="SolarSystem"/> y el sistema por defecto es una lista fija de
/// cuerpos. Ofrecerlos como ajuste seria prometer un efecto que el simulador no
/// tiene.
/// </summary>
public sealed record WorldSettings
{
    /// <summary>
    /// Mundo por defecto: dificultad Normal y semilla 0, que es exactamente el
    /// terreno que el simulador generaba antes de que la semilla existiera.
    /// </summary>
    public static WorldSettings Default { get; } = new();

    /// <summary>
    /// Dificultad de la partida. Significa dos cosas distintas y este registro
    /// declara cuál de las dos vale en <see cref="DifficultyScalesBodies"/>
    /// (item 493, hallazgo 7 de la revisión 488):
    ///
    /// 1. <b>Preset con el que se arma el sistema.</b> Es lo que lee
    ///    <see cref="DefaultSolarSystem.Create(WorldSettings)"/>: la dificultad
    ///    elige las escalas de radio, de órbita y de atmósfera con las que se
    ///    construyen los cuerpos. Es la semántica de un mundo de fábrica.
    /// 2. <b>Sólo el balance de la partida.</b> Es lo que devuelve un sistema
    ///    propio: el archivo declara su geometría y la dificultad no mueve un
    ///    solo cuerpo, pero sigue componiendo calor, paracaídas y piezas. Ver
    ///    <see cref="SolarSystemLoader.FromFile(SolarSystemFile, WorldSettings)"/>.
    ///
    /// La distinción no se puede deducir del sistema terminado: un mundo de
    /// fábrica en Normal tiene la escala neutra igual que un sistema propio,
    /// porque el preset normal no multiplica nada. Por eso viaja en un campo y no
    /// en prosa: quien tome <see cref="SolarSystem.Settings"/> de un sistema
    /// propio y lo pase a <see cref="DefaultSolarSystem.Create(WorldSettings)"/>
    /// construiría el sistema de fábrica escalado por una dificultad que ese
    /// mundo declaró sin escalar.
    /// </summary>
    public Difficulty Difficulty { get; init; } = Difficulty.Normal;

    /// <summary>
    /// Si <see cref="Difficulty"/> escaló, o escala, los cuerpos de este mundo.
    ///
    /// Verdadero en un mundo de fábrica, donde la dificultad es el preset de
    /// <see cref="DefaultSolarSystem.Create(WorldSettings)"/>; falso en un sistema
    /// propio, donde la geometría viene del archivo y la dificultad es sólo el
    /// balance de la partida (<see cref="SolarSystemLoader"/>).
    ///
    /// Es aditivo y su valor por defecto es verdadero, que es la semántica de
    /// <see cref="Default"/>, de la creación de mundo y de la lectura de una
    /// partida guardada: ningún lector existente cambia de comportamiento porque
    /// el dato esté declarado. La escala neutra de
    /// <see cref="SolarSystem.Scaling"/> no sirve como discriminador, porque un
    /// mundo de fábrica en Normal tampoco escala nada.
    /// </summary>
    public bool DifficultyScalesBodies { get; init; } = true;

    /// <summary>
    /// Semilla del terreno. Dos semillas distintas dan relieve distinto en el
    /// mismo cuerpo y la misma semilla lo reproduce; 0 es el terreno de siempre.
    /// No cambia el relieve maximo declarado de cada cuerpo: eso depende del
    /// radio y de la altura de corte de timewarp, no del dibujo del suelo.
    /// </summary>
    public int TerrainSeed { get; init; }

    /// <summary>
    /// Casillas de sandbox de la partida, apagadas por defecto.
    ///
    /// Es el homonimo de <c>WorldSettings.cheats</c> de la referencia: un dato de la
    /// partida y no una preferencia del jugador, asi que viaja con el archivo
    /// guardado y no con <c>ajustes.json</c>. Ver
    /// <see cref="SandboxOptions"/>.
    ///
    /// Arranca en <see cref="SandboxOptions.None"/>, que es el vuelo de siempre:
    /// una partida escrita antes de que las casillas existieran abre con todas
    /// apagadas y ninguna de sus fisicas cambia.
    /// </summary>
    public SandboxOptions Sandbox { get; init; } = SandboxOptions.None;
}
