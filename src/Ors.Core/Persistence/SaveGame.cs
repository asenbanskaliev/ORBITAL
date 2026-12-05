using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Core.Persistence;

/// <summary>Pieza dentro de una partida guardada.</summary>
public sealed class PartSave
{
    public string DefinitionId { get; set; } = string.Empty;

    public double GridX { get; set; }

    public double GridY { get; set; }

    public int Rotation { get; set; }

    /// <summary>
    /// Cantidades guardadas por recurso, con el nombre del recurso como clave.
    ///
    /// Falta en las partidas anteriores a la version 2, que solo guardaban
    /// combustible. Una pieza que no almacena nada lleva el mapa vacio.
    /// </summary>
    public Dictionary<string, double>? Resources { get; set; }

    /// <summary>
    /// Combustible guardado. Es un alias de lectura sobre
    /// <see cref="Resources"/>, que desde la version 2 es la unica copia.
    ///
    /// En los archivos version 1 el valor viaja como escalar en este mismo campo
    /// del JSON; al leerlos queda en <see cref="LegacyFuel"/> y la carga lo usa
    /// cuando no hay mapa. Desde la version 2 no se vuelve a escribir.
    /// </summary>
    [JsonIgnore]
    public double Fuel
        => Resources is not null && Resources.TryGetValue(FuelKey, out double amount) ? amount : _legacyFuel;

    /// <summary>
    /// Escalar heredado de las partidas version 1.
    ///
    /// Se lee del JSON y se vuelve a escribir solo cuando la pieza no tiene mapa
    /// de recursos: en ese caso el escalar es la unica copia del combustible y
    /// una lectura seguida de una escritura -lo que hace la puerta de flota al
    /// reconstruir cada nave con <see cref="SaveGameService.ToJson"/>- lo
    /// perderia (item 510). Una pieza con mapa no lo emite: desde la version 2 el
    /// mapa manda y el archivo no puede contradecirse.
    /// </summary>
    [JsonPropertyName("Fuel")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double LegacyFuel
    {
        get => Resources is null ? _legacyFuel : 0.0;
        set => _legacyFuel = value;
    }

    private const string FuelKey = nameof(ResourceId.Fuel);

    private double _legacyFuel;

    public bool EngineOn { get; set; }

    public bool ParachuteDeployed { get; set; }

    public bool Attached { get; set; } = true;

    /// <summary>Indice de etapa al que pertenece la pieza al guardar.</summary>
    public int StageIndex { get; set; }

    /// <summary>Temperatura de la pieza al guardar.</summary>
    public double Temperature { get; set; }

    /// <summary>
    /// Integridad de la pieza al guardar, de 1 (intacta) a 0 (cedida).
    ///
    /// Falta en las partidas anteriores a P16: al no venir en el archivo, queda
    /// el valor por defecto y la nave se lee intacta, que es lo que era.
    /// </summary>
    public double Integrity { get; set; } = 1.0;

    /// <summary>
    /// Color propio de la pieza al guardar, como <c>#RRGGBB</c>.
    ///
    /// Es opcional y aditivo, igual que los demás campos por pieza: una partida
    /// escrita antes de que el color viajara al archivo no trae el campo y la
    /// pieza se pinta con el color del catálogo; una pieza sin color propio
    /// tampoco lo escribe. La versión del formato subió a 3 cuando el color entró
    /// al archivo.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CustomColor { get; set; }

    /// <summary>
    /// Gas que le quedaba al globo al guardar, en segundos de sustentación.
    ///
    /// Es opcional y aditivo: las partidas escritas antes de que el gas viajara
    /// al archivo no traen el campo y el globo se abre lleno, que es el caso
    /// declarado de compatibilidad hacia atrás. Sólo los globos lo escriben; en
    /// el resto de las piezas queda nulo y no aparece en el JSON.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? GasRemaining { get; set; }

    /// <summary>
    /// Indica si la bolsa del globo estaba purgada al guardar.
    ///
    /// Es opcional y aditivo, igual que <see cref="GasRemaining"/>: sólo los
    /// globos purgados lo escriben, y una partida sin el campo abre con el globo
    /// inflado. La versión del formato subió a 3 cuando el purgado entró al
    /// archivo.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? BalloonVented { get; set; }

    /// <summary>
    /// Carga eléctrica que le quedaba a la pieza al guardar, en unidades.
    ///
    /// Es opcional y aditivo, igual que <see cref="GasRemaining"/>: las partidas
    /// escritas antes de que la carga viajara al archivo no traen el campo y la
    /// batería se abre llena, que es el caso declarado de compatibilidad hacia
    /// atrás. Sólo lo escriben las piezas que almacenan energía; en el resto
    /// queda nulo y no aparece en el JSON.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Power { get; set; }

    /// <summary>
    /// Vectorización habilitada al guardar. Es opcional y aditivo: sin el campo
    /// la pieza conserva el valor por defecto de su constructor. Sólo lo
    /// escriben las piezas con cardán.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? GimbalOn { get; set; }

    /// <summary>
    /// Ángulo de vectorización al guardar, en radianes. Es opcional y aditivo,
    /// igual que <see cref="GimbalOn"/>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? GimbalAngle { get; set; }

    /// <summary>
    /// ISP propio de la pieza al guardar, en segundos, cuando difiere del
    /// catálogo.
    ///
    /// La partida guarda el identificador y, cuando la pieza lleva la copia
    /// escalada por la dificultad, también sus dos cifras propias. Sin este campo
    /// el ISP volvía del catálogo y una partida Realista perdía el escalado al
    /// recargar (item 494). Una pieza sin escala no lo escribe, así que una
    /// partida de Normal o Difícil ocupa los mismos bytes que antes.
    ///
    /// Este campo y <see cref="DryMass"/> suben la versión del formato a 4
    /// (item 502): un lector anterior no los ignora, los descarta, y al volver a
    /// guardar reescribe la partida sin ellos. La compatibilidad es asimétrica
    /// (ver <see cref="SaveGameService.CurrentVersion"/>), así que el archivo
    /// tiene que declararse más nuevo para que ese lector se niegue.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Isp { get; set; }

    /// <summary>
    /// Masa seca propia de la pieza al guardar, en toneladas, cuando difiere del
    /// catálogo. Es el otro número que un preset de dificultad cambia, y sube la
    /// versión del formato por el mismo motivo que <see cref="Isp"/> (item 502).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DryMass { get; set; }
}

/// <summary>Nave dentro de una partida guardada.</summary>
public sealed class VesselSave
{
    public string Name { get; set; } = "Nave";

    public int ActiveStageIndex { get; set; }

    public List<PartSave> Parts { get; set; } = new();

    /// <summary>
    /// Indica si la nave era una base anclada al guardar.
    ///
    /// Es opcional y aditivo, igual que los campos por pieza: una partida
    /// escrita antes de que el anclaje viajara al archivo no trae el campo y la
    /// nave se abre sin anclar, que es el caso declarado de compatibilidad hacia
    /// atrás. Sólo se escribe cuando la bandera está encendida. La versión del
    /// formato subió a 3 cuando el anclaje entró al archivo.
    ///
    /// Vive en la nave y no en la partida suelta: una flota guarda una
    /// <see cref="SaveGame"/> por nave, así que cada una conserva su anclaje sin
    /// una tabla aparte.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsAnchored { get; set; }

    /// <summary>
    /// Tripulación enrolada en la nave al guardar, con el estado de cada uno.
    ///
    /// Es opcional y aditivo, igual que <see cref="IsAnchored"/>: una partida
    /// escrita antes de que la tripulación viajara al archivo no trae el bloque
    /// y al cargar el roster queda vacío, que es lo que la capa de juego vuelve
    /// a enrolar hasta la capacidad. Sólo se escribe cuando hay tripulantes. La
    /// versión del formato subió a 3 cuando la tripulación entró al archivo.
    ///
    /// Viaja en la nave porque el roster vive por nave: una flota guarda una
    /// <see cref="SaveGame"/> por cada una y cada nave conserva su tripulación.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<CrewMemberSave>? Crew { get; set; }
}

/// <summary>
/// Partida guardada.
///
/// Se guarda el estado completo del vuelo y no la intencion del jugador: al
/// cargar, la nave vuelve exactamente donde estaba, con el mismo combustible y
/// la misma etapa activa. Es lo que hace que guardar y salir no cueste progreso.
/// </summary>
public sealed class SaveGame
{
    /// <summary>Version del formato. Cambia cuando el formato deja de ser compatible.</summary>
    public int Version { get; set; } = SaveGameService.CurrentVersion;

    public double Time { get; set; }

    public string BodyCodeName { get; set; } = "Earth";

    public double PositionX { get; set; }

    public double PositionY { get; set; }

    public double VelocityX { get; set; }

    public double VelocityY { get; set; }

    public double Angle { get; set; }

    public string Mode { get; set; } = nameof(FlightMode.Physics);

    public int WarpIndex { get; set; }

    /// <summary>Instante absoluto de la alarma de la flota de una nave, en segundos de misión.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AlarmTime { get; set; }


    /// <summary>
    /// Indica si la carrera ya acreditó el aterrizaje de este vuelo.
    ///
    /// Es opcional y aditivo, igual que <see cref="World"/>: una partida escrita
    /// antes de que la marca viajara al archivo no trae el campo y se lee
    /// apagada, que es el vuelo de una partida anterior al item 712. Sólo se
    /// escribe cuando vale, así que la partida de un vuelo que todavía no cobró
    /// ocupa los mismos bytes que antes.
    ///
    /// La marca la enciende el cobro y la apaga el despegue siguiente. Sin ella,
    /// el vuelo que se guarda durante la repetición de un aterrizaje ya cobrado
    /// vuelve a pagarlo al reabrir. La versión del formato subió a 6 cuando la
    /// marca entró al archivo: un escritor anterior la descarta al reescribir y
    /// el defecto vuelve sin aviso.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LandingPaid { get; set; }

    /// <summary>
    /// Misiones completadas que tenía la carrera cuando se guardó el vuelo.
    ///
    /// Es la foto con la que la carga sabe si la economía avanzó después del
    /// archivo: un aterrizaje cobrado escribe <c>carrera.json</c> pero no
    /// <c>partida.json</c>, así que la partida del vuelo en el aire queda atrás
    /// y su aterrizaje volvería a pagarse al cargarla (item 712). Se compara con
    /// <c>CareerState.CompletedMissions</c>; la diferencia sólo puede crecer.
    ///
    /// Es opcional y aditivo: una partida escrita antes del campo no lo trae y
    /// se lee en nulo, que es "el archivo no lo dice". Una carga con nulo no
    /// compara: la partida vieja conserva el comportamiento que tenía y no
    /// pierde un premio por un dato que nunca declaró.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? CareerMissions { get; set; }

    public VesselSave Vessel { get; set; } = new();

    /// <summary>
    /// Ajustes del mundo en el que se jugó la partida: dificultad y semilla del
    /// terreno.
    ///
    /// Es opcional y aditivo, igual que los campos por pieza: una partida escrita
    /// antes de que el mundo viajara al archivo no trae el bloque y se lee con
    /// <see cref="WorldSettings.Default"/>, que es el mundo que esa partida
    /// jugaba. La versión del formato subió a 3 cuando el mundo entró al
    /// archivo.
    ///
    /// La carga del vuelo no lo consume: el sistema solar se construye antes de
    /// cargar. Se lee con <see cref="SaveGameService.ReadWorld"/> para armar ese
    /// sistema con los ajustes de la partida.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WorldSave? World { get; set; }

    /// <summary>
    /// Giro del anillo de gravedad al guardar.
    ///
    /// Es opcional y aditivo, igual que <see cref="World"/>: una partida escrita
    /// antes de que el giro viajara al archivo no trae el bloque y el anillo se
    /// lee quieto y sin pedido, que es su estado de fábrica. Sólo se escribe
    /// cuando hay giro que conservar. La versión del formato subió a 3 cuando el
    /// giro entró al archivo.
    ///
    /// Vive en la partida y no en la nave porque el estado del anillo está
    /// indexado por simulador; al cargar, el simulador nuevo recibe el bloque.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GravityRingSave? GravityRing { get; set; }

    /// <summary>
    /// Tutoriales ya completados en la partida.
    ///
    /// Es opcional y aditivo, igual que <see cref="World"/> y
    /// <see cref="GravityRing"/>: una partida escrita antes de que el progreso
    /// viajara al archivo no trae el bloque y al abrirla el tutorial arranca de
    /// fábrica. Sólo se escribe cuando hay algún tutorial completado. La versión
    /// del formato subió a 3 cuando el progreso entró al archivo.
    ///
    /// Se lee con <see cref="SaveGameService.ReadTutorials"/>, que valida cada
    /// identificador contra los tutoriales que existen. La carga del vuelo no lo
    /// consume: el progreso pertenece a la capa de juego.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TutorialSave? Tutorials { get; set; }
}

/// <summary>
/// Bloque de mundo de una partida guardada.
///
/// La dificultad viaja por nombre y no por número: un archivo legible que diga
/// <c>"Hard"</c> se diagnostica sin mirar el código, y un nombre que esta
/// compilación no conozca se rechaza con un mensaje claro en lugar de decodificar
/// como otra dificultad.
/// </summary>
public sealed class WorldSave
{
    /// <summary>Nombre de la dificultad, igual al de <see cref="Difficulty"/>.</summary>
    public string Difficulty { get; set; } = nameof(Ors.Core.Career.Difficulty.Normal);

    /// <summary>Semilla del terreno con la que se generó el mundo.</summary>
    public int TerrainSeed { get; set; }

    /// <summary>
    /// Casillas de sandbox de la partida, o nulo cuando no hay ninguna
    /// encendida.
    ///
    /// Es opcional y aditivo: una partida escrita antes de que el bloque
    /// existiera no lo trae y abre con las cinco casillas apagadas, que es el
    /// vuelo de siempre. Tampoco lo escribe una partida sin trucos, asi que el
    /// archivo de una sesion normal no crece por tener el lugar declarado.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SandboxSave? Sandbox { get; set; }
}

/// <summary>
/// Casillas de sandbox de una partida guardada.
///
/// Viaja dentro del bloque de mundo y no en los ajustes del jugador porque es
/// un dato de la partida: la referencia lo guarda en <c>WorldSettings.cheats</c>,
/// junto a la dificultad y el modo. Son las cinco casillas con efecto; las
/// cuatro que la referencia declara sin destino -<c>noBurnMarks</c>,
/// <c>infiniteBuildArea</c>, <c>partClipping</c> e <c>infiniteOxygen</c>- no se
/// escriben.
/// </summary>
public sealed class SandboxSave
{
    /// <summary>Los tanques no se vacian.</summary>
    public bool InfiniteFuel { get; set; }

    /// <summary>La gravedad vale cero salvo en orbita.</summary>
    public bool NoGravity { get; set; }

    /// <summary>El aire no aplica fuerza de arrastre.</summary>
    public bool NoAtmosphericDrag { get; set; }

    /// <summary>El contacto no rompe piezas ni destruye la nave.</summary>
    public bool UnbreakableParts { get; set; }

    /// <summary>La pieza sobrecalentada no se desprende.</summary>
    public bool NoHeatDamage { get; set; }
}

/// <summary>
/// Giro del anillo de gravedad de una partida guardada.
///
/// El estado vive en una tabla estática por simulador que el guardado no veía,
/// así que una nave guardada con el anillo girando volvía con el anillo
/// detenido: al cargar, el simulador es otro y su entrada en la tabla no existe.
///
/// Es opcional y aditivo: una partida escrita antes de que el bloque existiera
/// no lo trae y el anillo se lee quieto, que es el estado de fábrica. Las cinco
/// magnitudes son las que mueve la física de la rampa, así que restaurarlas deja
/// el giro donde estaba.
/// </summary>
public sealed class GravityRingSave
{
    /// <summary>Velocidad angular en curso del anillo, en rad/s.</summary>
    public double AngularVelocity { get; set; }

    /// <summary>Gravedad artificial que el anillo tenía pedida en el borde, en m/s2.</summary>
    public double TargetGravity { get; set; }

    /// <summary>Radio interior con el que se calculó el giro, en metros.</summary>
    public double Radius { get; set; }

    /// <summary>Indica si el anillo estaba pedido: girando o acelerando hacia su objetivo.</summary>
    public bool Enabled { get; set; }

    /// <summary>Indica si el anillo estaba frenando.</summary>
    public bool Stopping { get; set; }
}

/// <summary>
/// Progreso de tutoriales de una partida guardada.
///
/// Guarda los identificadores canónicos de los tutoriales completados. Es un
/// bloque aditivo y opcional: una partida sin él abre con el tutorial de
/// fábrica, y su lector valida cada identificador antes de darlo por cumplido.
/// </summary>
public sealed class TutorialSave
{
    /// <summary>Identificadores de los tutoriales completados, en su forma canónica.</summary>
    public List<string> CompletedTutorials { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, List<string>>? PartialSteps { get; set; }
}

/// <summary>
/// Un tripulante de la nave guardada: nombre, reservas y, si estaba afuera, su
/// punto y su actitud.
///
/// El roster vive en una tabla estática por nave que el guardado no veía, así
/// que al cargar el tripulante en EVA volvía adentro y con la reserva de oxígeno
/// llena. El bloque que agrupa a estos objetos es opcional y aditivo; dentro de
/// un bloque escrito por esta compilación todos los campos vienen.
///
/// Los componentes de posición, velocidad y actitud son opcionales porque
/// adentro y perdido no tienen posición propia: escribir una copia que no se usa
/// sólo agregaría datos que pueden quedar desfasados.
/// </summary>
public sealed class CrewMemberSave
{
    /// <summary>Nombre visible del tripulante; no puede faltar.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Estado respecto de la nave, por nombre de <see cref="CrewState"/>.</summary>
    public string State { get; set; } = nameof(CrewState.Inside);

    /// <summary>Oxígeno que le quedaba, en segundos.</summary>
    public double OxygenSeconds { get; set; }

    /// <summary>Propulsión que le quedaba en la mochila, en unidades.</summary>
    public double Propellant { get; set; }

    /// <summary>Capacidad máxima de la mochila, en unidades.</summary>
    public double MaxPropellant { get; set; }

    /// <summary>Posición en el mundo al guardar, en metros; sólo afuera.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? PositionX { get; set; }

    /// <summary>Componente Y de la posición al guardar, en metros; sólo afuera.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? PositionY { get; set; }

    /// <summary>Velocidad en el mundo al guardar, en m/s; sólo afuera.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? VelocityX { get; set; }

    /// <summary>Componente Y de la velocidad al guardar, en m/s; sólo afuera.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? VelocityY { get; set; }

    /// <summary>Actitud en el mundo al guardar, en radianes; sólo afuera.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Angle { get; set; }

    /// <summary>Velocidad angular al guardar, en rad/s; sólo afuera.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AngularVelocity { get; set; }
}

/// <summary>Causa por la que una partida no se puede cargar.</summary>
public sealed class SaveGameException : Exception
{
    public SaveGameException(string message) : base(message)
    {
    }

    public SaveGameException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Guardado y carga de partidas en JSON.
///
/// Se eligio JSON legible antes que un formato binario: una partida rota se
/// puede diagnosticar abriendo el archivo. La lectura acepta desde
/// <see cref="SaveGameService.FirstSupportedVersion"/> hasta
/// <see cref="SaveGameService.CurrentVersion"/>, para que subir el formato no
/// invalide las partidas que ya estan en disco.
/// </summary>
public static class SaveGameService
{
    /// <summary>Version de formato que escribe esta compilacion.</summary>
    /// <remarks>
    /// La versión 7 conserva la alarma temporal y la selección de nave de la flota.
    /// La 6 incorporó la marca del aterrizaje ya cobrado viaja con el vuelo
    /// (<see cref="SaveGame.LandingPaid"/>, item 712). La 5 la subieron las
    /// casillas de sandbox del bloque de mundo (<see cref="WorldSave.Sandbox"/>,
    /// item 536): son estado de la partida y viajan con ella.
    ///
    /// La 4 la subieron las cifras propias de cada pieza: <see cref="PartSave.Isp"/>
    /// y <see cref="PartSave.DryMass"/>, el ISP y la masa seca con los que la
    /// dificultad escalo la pieza en el editor (item 494, version corregida en el
    /// 502).
    ///
    /// Antes de la 4 el formato habia llegado a la 3 con los bloques
    /// <see cref="SaveGame.World"/>, <see cref="SaveGame.GravityRing"/>,
    /// <see cref="VesselSave.Crew"/> y <see cref="SaveGame.Tutorials"/>. Todos
    /// siguen siendo opcionales: un lector nuevo abre un archivo que no los trae
    /// con los valores de fabrica (<see cref="WorldSettings.Default"/>, anillo
    /// quieto, roster vacio, tutorial de fabrica), y una v4 sin el bloque de
    /// casillas abre con las cinco apagadas.
    ///
    /// Los campos por pieza son opcionales para el lector —una partida v3
    /// legitima no los trae y abre con las cifras del catalogo— pero no para el
    /// escritor de una compilacion anterior, y esa asimetria es la que fija el
    /// numero. Una compilacion que solo conoce la 3 acepta el archivo por el rango
    /// de versiones y al volver a guardar lo reescribe sin las cifras que no
    /// entiende: la nave Realista vuelve a Normal sin aviso. La version existe
    /// para negarse, no para adivinar. Con las casillas pasa lo mismo: una
    /// compilacion v4 las descartaria al reescribir y el jugador volveria a la
    /// partida con las cinco apagadas sin que nadie se lo diga. La 6 existe por
    /// la misma asimetria: una compilacion v5 acepta el archivo, descarta
    /// <see cref="SaveGame.LandingPaid"/> al reescribirlo y el aterrizaje de la
    /// partida vuelve a cobrarse dos veces sin aviso.
    ///
    /// El piso del rango no sube: <see cref="FirstSupportedVersion"/> sigue en 1
    /// porque una v1, una v2, una v3, una v4 y una v5 son legitimas y ninguna
    /// pierde nada al abrirse —lo que no traen no lo tenian—, mientras que una v6
    /// no pierde nada al ser rechazada por la compilacion anterior, que es el
    /// unico lector que la borraria.
    /// </remarks>
    // La versión 8 conserva los pasos parciales que un escritor v7 descartaría.
    public const int CurrentVersion = 8;

    /// <summary>
    /// Version mas vieja que se puede leer: la que existia antes del mapa de
    /// recursos. Se acepta porque hay partidas ya escritas en disco.
    /// </summary>
    public const int FirstSupportedVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Clave de un recurso en el mapa guardado: su nombre.</summary>
    internal static string ResourceKey(ResourceId resource) => resource.ToString();

    /// <summary>Reconstruye el recurso a partir de su clave guardada.</summary>
    private static bool TryParseResource(string? name, out ResourceId resource)
    {
        // Se compara contra los nombres del enum y no se usa TryParse: asi una
        // clave numerica como "0" no se cuela como si fuera un recurso valido.
        foreach (ResourceId candidate in Enum.GetValues<ResourceId>())
        {
            if (string.Equals(ResourceKey(candidate), name, System.StringComparison.Ordinal))
            {
                resource = candidate;
                return true;
            }
        }

        resource = default;
        return false;
    }

    /// <summary>Copia las cantidades por recurso de una pieza.</summary>
    private static Dictionary<string, double> CaptureResources(PartInstance part)
    {
        var resources = new Dictionary<string, double>(System.StringComparer.Ordinal);

        foreach (ResourceId resource in Enum.GetValues<ResourceId>())
        {
            double amount = part.Amount(resource);

            // Se guarda todo recurso que la pieza pueda almacenar aunque este
            // vacio: una pieza se construye llena, asi que un cero que no viaja
            // en el archivo volveria como capacidad completa.
            if (part.Definition.ResourceCapacity(resource) <= 0.0 && amount <= 0.0)
            {
                continue;
            }

            resources.Add(ResourceKey(resource), amount);
        }

        return resources;
    }

    /// <summary>
    /// Rechaza una cantidad que no se puede usar como estado de una pieza: una
    /// negativa rompe la masa y una no finita la contamina para siempre.
    /// </summary>
    private static void ValidateQuantity(string definitionId, string resourceName, double amount)
    {
        if (!double.IsFinite(amount))
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene una cantidad no finita del recurso '{resourceName}'.");
        }

        if (amount < 0.0)
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene una cantidad negativa del recurso '{resourceName}'.");
        }
    }

    /// <summary>
    /// Rechaza una reserva de gas que no se puede usar como estado de la pieza:
    /// una negativa dejaria al globo con gas "de menos" y una no finita
    /// contaminaria la sustentacion.
    /// </summary>
    private static void ValidateGas(string definitionId, double gas)
    {
        if (!double.IsFinite(gas))
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene una reserva de gas no finita.");
        }

        if (gas < 0.0)
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene una reserva de gas negativa.");
        }
    }

    /// <summary>
    /// Normaliza la carga electrica guardada de una pieza.
    ///
    /// Una carga no finita no tiene sentido fisico y se rechaza con el mismo
    /// criterio que el gas del globo. Una carga fuera de rango se recorta al
    /// intervalo [0, capacidad]: una partida escrita con otra capacidad no debe
    /// perderse por una diferencia que la propia pieza puede absorber, y el
    /// resultado es el mismo estado que dejaria el vuelo.
    /// </summary>
    private static double ClampPower(string definitionId, double capacity, double power)
    {
        if (!double.IsFinite(power))
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene una carga electrica no finita.");
        }

        return System.Math.Clamp(power, 0.0, capacity);
    }

    /// <summary>
    /// Normaliza el angulo de vectorizacion guardado: uno no finito contamina la
    /// direccion del empuje y se rechaza; uno fuera de rango se recorta al que
    /// declara el motor, que es el mismo limite que aplica el vuelo.
    /// </summary>
    private static double ClampGimbal(string definitionId, double range, double angle)
    {
        if (!double.IsFinite(angle))
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene un angulo de vectorizacion no finito.");
        }

        return System.Math.Clamp(angle, -range, range);
    }

    /// <summary>
    /// Lee el color propio guardado de una pieza. Un texto que no sea
    /// <c>#RRGGBB</c> se rechaza: no hay un sustituto honesto, y pintar la pieza
    /// de un color inventado escondería un archivo roto.
    /// </summary>
    private static PartColor ParseColor(string definitionId, string hex)
    {
        if (!PartColor.TryParse(hex, out PartColor color))
        {
            throw new SaveGameException(
                $"La pieza '{definitionId}' tiene un color '{hex}' que no es #RRGGBB.");
        }

        return color;
    }

    /// <summary>Extrae el estado actual del simulador a un objeto serializable.</summary>
    /// <param name="simulator">Vuelo del que se toma la foto.</param>
    /// <param name="tutorials">
    /// Progreso de tutoriales que viaja con la partida. Es opcional: sin él la
    /// partida no escribe el bloque y el tutorial abre de fábrica.
    /// </param>
    /// <param name="careerMissions">
    /// Misiones completadas de la carrera al guardar. Es la foto que le permite a
    /// la carga saber si la economía avanzó después del archivo (item 712). Es
    /// opcional: sin ella la partida no escribe el campo y la carga no compara.
    /// </param>
    public static SaveGame Capture(
        FlightSimulator simulator,
        TutorialProgress? tutorials = null,
        int? careerMissions = null)
    {
        var vessel = simulator.Vessel;
        var save = new SaveGame
        {
            Version = CurrentVersion,
            Time = simulator.Time,
            BodyCodeName = simulator.CurrentBody.CodeName,
            PositionX = simulator.RigidBody.Position.X,
            PositionY = simulator.RigidBody.Position.Y,
            VelocityX = simulator.RigidBody.Velocity.X,
            VelocityY = simulator.RigidBody.Velocity.Y,
            Angle = simulator.RigidBody.Angle,
            Mode = simulator.Mode.ToString(),
            WarpIndex = simulator.Warp.Index,

            // La marca del aterrizaje ya cobrado y la foto de la carrera viajan
            // con el vuelo: sin ellas, cargar la partida anterior a ese
            // aterrizaje lo cobra otra vez (item 712).
            LandingPaid = simulator.LandingPaid,
            CareerMissions = careerMissions,
            World = new WorldSave
            {
                Difficulty = simulator.World.Settings.Difficulty.ToString(),
                TerrainSeed = simulator.World.Settings.TerrainSeed,

                // Las casillas se leen del vuelo y no del mundo: son lo unico de
                // este bloque que cambia durante la partida, porque el panel las
                // enciende en vuelo. La copia que el sistema solar guarda en
                // <see cref="SolarSystem.Settings"/> se fijo al crear el mundo y
                // se quedaria con el estado del arranque.
                Sandbox = SandboxOf(simulator.Sandbox),
            },
        };

        save.Vessel.Name = vessel.Name;
        save.Vessel.ActiveStageIndex = vessel.ActiveStageIndex;
        save.Vessel.IsAnchored = vessel.IsAnchored ? true : null;

        foreach (var part in vessel.Parts)
        {
            // La copia escalada por la dificultad vive en la instancia: sus dos
            // cifras propias viajan con el identificador y sin escala no se
            // escribe nada (item 494).
            (double? isp, double? dryMass) = ScaledNumbers.Of(part.Definition);

            save.Vessel.Parts.Add(new PartSave
            {
                DefinitionId = part.Definition.Id,
                GridX = part.GridX,
                GridY = part.GridY,
                Rotation = part.Rotation,
                Isp = isp,
                DryMass = dryMass,
                Resources = CaptureResources(part),
                EngineOn = part.EngineOn,
                ParachuteDeployed = part.ParachuteDeployed,
                Attached = part.Attached,
                StageIndex = part.StageIndex,
                Temperature = part.Temperature,
                Integrity = part.Integrity,
                CustomColor = part.CustomColor?.ToHex(),
                GasRemaining = BalloonRules.IsBalloon(part.Definition) ? part.GasRemaining : null,
                BalloonVented = BalloonRules.IsBalloon(part.Definition) && part.BalloonVented ? true : null,
                Power = part.Definition.PowerStorage > 0.0 ? part.Power : null,
                GimbalOn = part.Definition.HasGimbal ? part.GimbalOn : null,
                GimbalAngle = part.Definition.HasGimbal ? part.GimbalAngle : null,
            });
        }

        save.Vessel.Crew = CaptureCrew(vessel);
        save.GravityRing = CaptureGravityRing(simulator);
        save.Tutorials = CaptureTutorials(tutorials);

        return save;
    }

    /// <summary>
    /// Copia el progreso de tutoriales, o nulo cuando no hay ninguno completado.
    /// Sin progreso no se escribe el bloque: la partida queda igual que antes de
    /// esta unidad.
    /// </summary>
    internal static TutorialSave? CaptureTutorials(TutorialProgress? tutorials)
    {
        if (tutorials is null || (tutorials.CompletedTutorials.Count == 0 && (tutorials.PartialSteps?.Count ?? 0) == 0))
        {
            return null;
        }

        return new TutorialSave
        {
            CompletedTutorials = new List<string>(tutorials.CompletedTutorials),
            PartialSteps = tutorials.PartialSteps is { Count: > 0 } partial
                ? partial.ToDictionary(pair => pair.Key, pair => new List<string>(pair.Value)) : null,
        };
    }

    /// <summary>
    /// Copia la tripulación enrolada, o nulo cuando la nave no tiene ninguna.
    ///
    /// Lee el roster sin crearlo (<see cref="CrewRoster.Find"/>): guardar no deja
    /// una entrada vacía en la tabla. Los componentes de posición sólo se
    /// escriben para el tripulante que está afuera, que es el único con posición
    /// propia.
    /// </summary>
    private static List<CrewMemberSave>? CaptureCrew(Vessel vessel)
    {
        CrewRoster? roster = CrewRoster.Find(vessel);

        if (roster is null || roster.IsEmpty)
        {
            return null;
        }

        var crew = new List<CrewMemberSave>(roster.Count);

        foreach (CrewMember member in roster.Members)
        {
            var saved = new CrewMemberSave
            {
                Name = member.Name,
                State = member.State.ToString(),
                OxygenSeconds = member.OxygenSeconds,
                Propellant = member.Propellant,
                MaxPropellant = member.MaxPropellant,
            };

            if (member.HasOwnPosition)
            {
                saved.PositionX = member.Position.X;
                saved.PositionY = member.Position.Y;
                saved.VelocityX = member.Velocity.X;
                saved.VelocityY = member.Velocity.Y;
                saved.Angle = member.Angle;
                saved.AngularVelocity = member.AngularVelocity;
            }

            crew.Add(saved);
        }

        return crew;
    }

    /// <summary>
    /// Copia el giro del anillo, o nulo cuando no hay estado que conservar.
    /// La decisión de qué es «nada que conservar» es del anillo, que conoce su
    /// propio estado de fábrica.
    /// </summary>
    private static GravityRingSave? CaptureGravityRing(FlightSimulator simulator)
    {
        if (ArtificialGravity.CaptureState(simulator) is not { } spin)
        {
            return null;
        }

        return new GravityRingSave
        {
            AngularVelocity = spin.AngularVelocity,
            TargetGravity = spin.TargetGravity,
            Radius = spin.Radius,
            Enabled = spin.Enabled,
            Stopping = spin.Stopping,
        };
    }

    public static string ToJson(SaveGame save) => JsonSerializer.Serialize(save, Options);

    /// <summary>
    /// Lee los ajustes del mundo con los que se jugó una partida guardada.
    ///
    /// Es lo primero que hay que hacer al cargar: con estos ajustes se construye
    /// el sistema solar (<see cref="DefaultSolarSystem.Create(WorldSettings)"/>)
    /// y sólo entonces el vuelo guardado se apoya en el terreno que pisaba y en
    /// los cuerpos del tamaño que tenían. Cargar con otro mundo deja la nave
    /// sobre un suelo distinto.
    ///
    /// Una partida sin el bloque de mundo se lee con
    /// <see cref="WorldSettings.Default"/>, que es el mundo que jugaba: la
    /// función no inventa una semilla ni una dificultad distintas de las de
    /// siempre.
    /// </summary>
    /// <exception cref="SaveGameException">
    /// El texto no es una partida, la partida declara una dificultad que esta
    /// compilación no conoce, o el bloque de mundo no es un objeto.
    /// </exception>
    public static WorldSettings ReadWorld(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Null)
                throw new SaveGameException("La partida guardada esta vacia.");
            RequireMetadataVersions(root);

            if (root.TryGetProperty("Vessels", out _))
            {
                // El mundo histórico por nave se migra con el mismo lector de
                // flota. La versión antigua de la raíz no es una versión propia.
                var fleet = FleetSaveService.FromJson(json);
                return WorldOf(new SaveGame { World = fleet.World });
            }

            var save = root.Deserialize<SaveGame>(Options)
                ?? throw new SaveGameException("La partida guardada esta vacia.");
            return WorldOf(save);
        }
        catch (JsonException error)
        {
            throw new SaveGameException("La partida guardada no es JSON valido.", error);
        }
        catch (FleetSaveException error)
        {
            throw new SaveGameException(error.Message, error);
        }
    }

    private static void RequireSupportedVersion(int version)
    {
        if (version < FirstSupportedVersion || version > CurrentVersion)
            throw new SaveGameException(
                $"Version de partida {version} no soportada (se aceptan de {FirstSupportedVersion} a {CurrentVersion}).");
    }

    // Los lectores parciales también deben rechazar una versión futura:
    // de lo contrario elegirían el mundo y tutoriales del vivo, mientras que
    // el lector de vuelo podría terminar recuperando otra generación.
    private static void RequireMetadataVersions(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new SaveGameException("La partida guardada no tiene un formato reconocido.");

        if (root.TryGetProperty("Vessels", out var vessels))
        {
            if (vessels.ValueKind != JsonValueKind.Array || vessels.GetArrayLength() == 0)
                throw new SaveGameException("La flota guardada no tiene naves.");
            foreach (var vessel in vessels.EnumerateArray()) RequireVersionOf(vessel);
        }
        else RequireVersionOf(root);
    }

    private static void RequireVersionOf(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw new SaveGameException("La flota guardada tiene una nave vacia.");
        // Se mantiene la lectura de documentos históricos sin el campo.
        if (!value.TryGetProperty(nameof(SaveGame.Version), out var version)) return;
        if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number))
            throw new SaveGameException("La version de partida no es un numero entero.");
        RequireSupportedVersion(number);
    }

    /// <summary>
    /// Copia las casillas de sandbox al bloque de mundo, o nulo cuando no hay
    /// ninguna encendida: una partida sin trucos escribe el archivo de siempre.
    /// </summary>
    private static SandboxSave? SandboxOf(SandboxOptions options)
    {
        if (!options.Any)
        {
            return null;
        }

        return new SandboxSave
        {
            InfiniteFuel = options.InfiniteFuel,
            NoGravity = options.NoGravity,
            NoAtmosphericDrag = options.NoAtmosphericDrag,
            UnbreakableParts = options.UnbreakableParts,
            NoHeatDamage = options.NoHeatDamage,
        };
    }

    /// <summary>
    /// Traduce el bloque de mundo de una partida a los ajustes del mundo, o al
    /// mundo por defecto cuando el bloque no está.
    /// </summary>
    private static WorldSettings WorldOf(SaveGame save)
    {
        if (save.World is null)
        {
            return WorldSettings.Default;
        }

        if (!Enum.TryParse(save.World.Difficulty, ignoreCase: false, out Difficulty difficulty)
            || !Enum.IsDefined(difficulty))
        {
            throw new SaveGameException(
                $"La partida declara la dificultad '{save.World.Difficulty}', que no existe en esta compilacion.");
        }

        return new WorldSettings
        {
            Difficulty = difficulty,
            TerrainSeed = save.World.TerrainSeed,
            Sandbox = SandboxOf(save.World.Sandbox),
        };
    }

    /// <summary>
    /// Lee el bloque de casillas de una partida guardada, o las cinco apagadas
    /// cuando no viene: es el vuelo de una partida escrita antes de que el
    /// bloque existiera.
    /// </summary>
    private static SandboxOptions SandboxOf(SandboxSave? sandbox)
    {
        if (sandbox is null)
        {
            return SandboxOptions.None;
        }

        return new SandboxOptions(
            InfiniteFuel: sandbox.InfiniteFuel,
            NoGravity: sandbox.NoGravity,
            NoAtmosphericDrag: sandbox.NoAtmosphericDrag,
            UnbreakableParts: sandbox.UnbreakableParts,
            NoHeatDamage: sandbox.NoHeatDamage);
    }

    /// <summary>
    /// Lee el progreso de tutoriales guardado en una partida.
    ///
    /// Acepta la partida individual y el sobre de flota: en las dos formas el
    /// bloque vive en la raíz del documento. Sin bloque devuelve un progreso
    /// vacío, que es el tutorial de fábrica de una partida vieja. Cada
    /// identificador se valida contra los tutoriales de esta compilación, para
    /// que un archivo editado a mano no marque como cumplido un tutorial
    /// inventado.
    /// </summary>
    /// <exception cref="SaveGameException">
    /// El texto no es JSON, la raíz no es un objeto, el bloque no es válido o
    /// nombra un tutorial que no existe.
    /// </exception>
    public static TutorialProgress ReadTutorials(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException error)
        {
            throw new SaveGameException("La partida guardada no es JSON valido.", error);
        }

        using (document)
        {
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new SaveGameException("La partida guardada no tiene un formato reconocido.");
            }

            RequireMetadataVersions(root);

            if (!root.TryGetProperty(nameof(SaveGame.Tutorials), out JsonElement block)
                || block.ValueKind == JsonValueKind.Null)
            {
                return new TutorialProgress();
            }

            TutorialSave? stored;
            try
            {
                stored = block.Deserialize<TutorialSave>(Options);
            }
            catch (JsonException error)
            {
                throw new SaveGameException(
                    "El progreso de tutoriales de la partida no tiene un formato valido.", error);
            }

            var progress = new TutorialProgress();

            foreach (string? tutorialId in stored?.CompletedTutorials ?? new List<string>())
            {
                if (string.IsNullOrWhiteSpace(tutorialId))
                {
                    throw new SaveGameException(
                        "La partida tiene un tutorial completado sin identificador.");
                }

                try
                {
                    progress.Complete(tutorialId);
                }
                catch (TutorialException error)
                {
                    throw new SaveGameException(
                        $"La partida marca como completado el tutorial '{tutorialId}', que no existe.",
                        error);
                }
            }

            try { progress.ImportPartial(stored?.PartialSteps); }
            catch (TutorialException error) { throw new SaveGameException("Progreso parcial de tutorial inválido.", error); }
            return progress;
        }
    }

    public static void Save(
        FlightSimulator simulator,
        string path,
        TutorialProgress? tutorials = null,
        int? careerMissions = null)
    {
        PlayerFile.Write(path, ToJson(Capture(simulator, tutorials, careerMissions)));
    }

    /// <summary>Reconstruye un simulador completo desde el texto de una partida.</summary>
    public static FlightSimulator Load(string json, SolarSystem system)
    {
        SaveGame? save;
        try
        {
            save = JsonSerializer.Deserialize<SaveGame>(json, Options);
        }
        catch (JsonException error)
        {
            throw new SaveGameException("La partida guardada no es JSON valido.", error);
        }

        if (save is null)
        {
            throw new SaveGameException("La partida guardada esta vacia.");
        }

        RequireSupportedVersion(save.Version);
        if (save.AlarmTime is double alarm && (!double.IsFinite(alarm) || alarm < 0))
            throw new SaveGameException("La alarma guardada no tiene un instante válido.");

        CelestialBody body = system.Find(save.BodyCodeName)
                             ?? throw new SaveGameException($"La partida referencia el cuerpo '{save.BodyCodeName}', que no existe.");

        if (save.Vessel is null)
        {
            throw new SaveGameException("La partida no tiene nave.");
        }

        if (save.Vessel.Parts is null)
        {
            throw new SaveGameException("La partida no tiene lista de piezas.");
        }

        var vessel = new Vessel(save.Vessel.Name);

        foreach (PartSave? saved in save.Vessel.Parts)
        {
            if (saved is null)
            {
                throw new SaveGameException("La partida tiene una pieza vacia.");
            }

            if (string.IsNullOrWhiteSpace(saved.DefinitionId))
            {
                throw new SaveGameException("La partida tiene una pieza sin identificador.");
            }

            PartDefinition definition;
            try
            {
                definition = PartCatalog.Require(saved.DefinitionId);
            }
            catch (KeyNotFoundException error)
            {
                throw new SaveGameException(
                    $"La partida usa la pieza '{saved.DefinitionId}', que ya no existe en el catalogo.", error);
            }

            // Las cifras propias son opcionales: sin ellas la pieza vuelve del
            // catalogo, que es lo que hacia esta capa antes del item 494, y una
            // partida de Normal o Dificil se abre igual que siempre. Un numero
            // que el vuelo no puede usar se rechaza con el mismo criterio que las
            // cantidades por recurso.
            string numbersError = ScaledNumbers.ErrorOf(saved.Isp, saved.DryMass);
            if (numbersError.Length > 0)
            {
                throw new SaveGameException(
                    $"La pieza '{saved.DefinitionId}' {numbersError}.");
            }

            definition = ScaledNumbers.With(definition, saved.Isp, saved.DryMass);

            string subject = $"La pieza '{saved.DefinitionId}'";

            PartInstance part = vessel.AddPart(definition, saved.GridX, saved.GridY, saved.Rotation);

            if (saved.Resources is not null)
            {
                foreach (KeyValuePair<string, double> entry in saved.Resources)
                {
                    if (!TryParseResource(entry.Key, out ResourceId resource))
                    {
                        throw new SaveGameException(
                            $"La partida usa el recurso '{entry.Key}', que ya no existe.");
                    }

                    ValidateQuantity(saved.DefinitionId, entry.Key, entry.Value);
                    part.SetAmount(resource, entry.Value);
                }
            }
            else
            {
                // Partida version 1: el combustible viajaba en el escalar.
                ValidateQuantity(saved.DefinitionId, ResourceKey(ResourceId.Fuel), saved.Fuel);
                part.Fuel = saved.Fuel;
            }

            // La celda entra en el centro de masa y en la inercia que
            // RecalculateMassProperties promedia al final: una no finita deja la
            // nave en NaN y ya no se puede volar. La regla mira tambien el
            // cuadrado de la coordenada y el producto con la masa de la pieza:
            // una celda finita de 1e160 deja la inercia en infinito (item 597).
            // Por eso se comprueba con la pieza ya cargada, cuya masa incluye el
            // combustible que trae el archivo y es la que la inercia multiplica.
            string cellError = PartCell.ErrorOf(saved.GridX, saved.GridY, part.CurrentMass);
            if (cellError.Length > 0)
            {
                throw new SaveGameException($"{subject} {cellError}.");
            }

            part.EngineOn = saved.EngineOn;
            part.ParachuteDeployed = saved.ParachuteDeployed;
            part.Attached = saved.Attached;

            // El indice de etapa es una orden de reserva para
            // RebuildStagesFromParts, que crea una etapa por cada indice
            // declarado: se acota antes de asignarlo, sin llegar a reservar.
            if (saved.StageIndex < 0 || saved.StageIndex >= Vessel.MaxStages)
            {
                throw new SaveGameException(
                    $"{subject} declara la etapa {saved.StageIndex}, fuera del rango 0 a " +
                    $"{Vessel.MaxStages - 1}.");
            }

            part.StageIndex = saved.StageIndex;

            // La temperatura y la integridad siguen la regla del gas, la carga y
            // la vectorizacion de esta misma pieza: un valor no finito deja la
            // pieza ardiendo para siempre.
            part.Temperature = RequireFinite(subject, nameof(PartSave.Temperature), saved.Temperature);
            part.Integrity = RequireFinite(subject, nameof(PartSave.Integrity), saved.Integrity);

            // El campo es opcional: en una partida vieja no viene y la pieza se
            // queda con la reserva llena del constructor.
            if (saved.GasRemaining is double gas)
            {
                ValidateGas(saved.DefinitionId, gas);
                part.GasRemaining = gas;
            }

            // Purgado del globo: sin el campo la pieza queda como la construyo
            // el constructor, que es el globo inflado.
            part.BalloonVented = saved.BalloonVented ?? false;

            // La carga y la vectorizacion siguen la misma regla: sin el campo la
            // pieza conserva el valor por defecto de su constructor.
            if (saved.Power is double power)
            {
                part.Power = ClampPower(saved.DefinitionId, part.Definition.PowerStorage, power);
            }

            if (saved.GimbalOn is bool gimbalOn)
            {
                part.GimbalOn = gimbalOn;
            }

            if (saved.GimbalAngle is double gimbalAngle)
            {
                part.GimbalAngle = ClampGimbal(saved.DefinitionId, part.Definition.GimbalRange, gimbalAngle);
            }

            // El color es opcional y aditivo: sin el campo la pieza queda sin
            // color propio y se pinta con el del catalogo.
            if (saved.CustomColor is string customColor)
            {
                part.CustomColor = ParseColor(saved.DefinitionId, customColor);
            }
        }

        // Una nave sin ninguna pieza unida tiene masa cero y el vuelo no la puede
        // usar: el vuelo siempre deja la etapa activa unida, asi que ese archivo
        // no viene de una sesion real.
        if (!vessel.Parts.Any(part => part.Attached))
        {
            throw new SaveGameException("La partida no tiene ninguna pieza unida a la nave.");
        }

        vessel.RebuildStagesFromParts();
        vessel.RecalculateMassProperties();

        // La cota por pieza del 597 no alcanza a la inercia: la inercia guardada
        // es la suma de esos terminos y dos piezas que pasan la puerta por
        // separado la desbordan juntas (item 603). La suma existe recien con la
        // nave armada, asi que la comprobacion va sobre el valor que
        // RecalculateMassProperties acaba de dejar.
        string inertiaError = vessel.InertiaError();
        if (inertiaError.Length > 0)
        {
            throw new SaveGameException($"La partida {inertiaError}.");
        }

        vessel.RestoreActiveStage(save.Vessel.ActiveStageIndex);

        // El anclaje es opcional: en una partida vieja no viene y la nave queda
        // sin anclar, que es el valor por defecto del constructor.
        vessel.IsAnchored = save.Vessel.IsAnchored ?? false;

        // La tripulación es opcional por la misma razón: sin bloque el roster
        // queda vacío y la capa de juego vuelve a enrolar hasta la capacidad.
        RestoreCrew(save.Vessel, vessel);

        // El estado del vuelo se valida antes de construir el simulador: un
        // tiempo, una posicion, una velocidad o una actitud no finitos
        // contaminan la simulacion para siempre y ni siquiera se pueden volver a
        // guardar, porque el escritor se niega a escribir un infinito.
        const string Flight = "La partida";

        double time = RequireFinite(Flight, nameof(SaveGame.Time), save.Time);
        var position = new Vec2d(
            RequireFinite(Flight, nameof(SaveGame.PositionX), save.PositionX),
            RequireFinite(Flight, nameof(SaveGame.PositionY), save.PositionY));
        var velocity = new Vec2d(
            RequireFinite(Flight, nameof(SaveGame.VelocityX), save.VelocityX),
            RequireFinite(Flight, nameof(SaveGame.VelocityY), save.VelocityY));
        double angle = RequireFinite(Flight, nameof(SaveGame.Angle), save.Angle);

        var state = new OrbitalState(time, position, velocity);
        var simulator = new FlightSimulator(system, vessel, body, state);

        // Las casillas de sandbox viajan en el bloque de mundo y se aplican al
        // vuelo cargado: sin esto la partida volveria con las cinco apagadas
        // aunque el archivo las declare encendidas. Sin bloque quedan apagadas,
        // que es el vuelo de una partida anterior al item 536.
        simulator.Sandbox = SandboxOf(save.World?.Sandbox);

        // La marca del aterrizaje ya cobrado vuelve con el vuelo. Una partida
        // anterior al campo no la trae y queda apagada, que es el vuelo de una
        // partida que no cobro nada.
        simulator.LandingPaid = save.LandingPaid;

        FlightMode mode = Enum.TryParse<FlightMode>(save.Mode, out FlightMode parsed)
            ? parsed
            : FlightMode.Physics;

        simulator.RestoreState(
            time,
            position,
            velocity,
            angle,
            mode,
            save.WarpIndex);

        // El giro del anillo es opcional y va indexado por simulador: sin bloque
        // el anillo queda quieto y sin pedido, que es el estado de fábrica de la
        // tabla. Con bloque, el simulador cargado recibe el giro que tenía.
        if (save.GravityRing is GravityRingSave ring)
        {
            ArtificialGravity.RestoreState(simulator, ReadGravityRing(ring));
        }

        // La esfera de influencia sale de la distancia y de las masas, asi que
        // cambia cuando cambia el sistema: una partida vieja puede declarar un
        // cuerpo que ya no contiene la nave. Se sube por la jerarquia hasta el
        // ancestro que la contiene y, si no es el cuerpo guardado, el estado se
        // reexpresa en su marco con la misma conversion que usa el vuelo al
        // entrar en una esfera. Con el cuerpo todavia adentro no se toca nada,
        // de modo que una partida corriente vuelve exactamente como se guardo.
        CelestialBody? contenedor = system.FindContainingAncestor(
            body,
            body.SolarSystemPosition(simulator.Time) + simulator.RigidBody.Position,
            simulator.Time);

        if (contenedor is not null && !ReferenceEquals(contenedor, body))
        {
            simulator.EnterSphereOfInfluence(contenedor);
        }

        return simulator;
    }

    /// <summary>
    /// Vuelve a enrolar la tripulación guardada en el roster de la nave cargada.
    ///
    /// El oxígeno y la mochila entran por el constructor, que es su única puerta
    /// de escritura; el estado y, si el tripulante estaba afuera, su punto y su
    /// actitud, por <see cref="CrewMember.RestoreState"/>. Sin bloque la nave
    /// queda con el roster vacío, que es el estado de fábrica de la tabla.
    /// </summary>
    /// <exception cref="SaveGameException">
    /// El bloque trae un tripulante vacío o sin nombre, un valor que el vuelo no
    /// puede usar o un estado que esta compilación no conoce.
    /// </exception>
    private static void RestoreCrew(VesselSave vessel, Vessel loaded)
    {
        if (vessel.Crew is null || vessel.Crew.Count == 0)
        {
            return;
        }

        CrewRoster roster = CrewRoster.Of(loaded);

        foreach (CrewMemberSave? saved in vessel.Crew)
        {
            if (saved is null)
            {
                throw new SaveGameException("La partida tiene un tripulante vacio.");
            }

            if (string.IsNullOrWhiteSpace(saved.Name))
            {
                throw new SaveGameException("La partida tiene un tripulante sin nombre.");
            }

            string subject = $"El tripulante '{saved.Name}'";

            RequireNonNegative(subject, nameof(CrewMemberSave.OxygenSeconds), saved.OxygenSeconds);
            RequireNonNegative(subject, nameof(CrewMemberSave.Propellant), saved.Propellant);
            RequireNonNegative(subject, nameof(CrewMemberSave.MaxPropellant), saved.MaxPropellant);

            // Se compara contra los nombres del enum y no se usa TryParse solo:
            // asi un valor numerico como "3" no se cuela como estado valido.
            if (!Enum.TryParse(saved.State, ignoreCase: false, out CrewState crewState)
                || !Enum.IsDefined(crewState))
            {
                throw new SaveGameException(
                    $"{subject} declara el estado '{saved.State}', que no existe en esta compilacion.");
            }

            Vec2d position = Vec2d.Zero;
            Vec2d velocity = Vec2d.Zero;
            double angle = 0.0;
            double angularVelocity = 0.0;

            // Sólo el tripulante que está afuera tiene posición propia; para los
            // demás el archivo no los escribe y <see cref="CrewMember.RestoreState"/>
            // los deja en cero.
            if (crewState == CrewState.OnEva)
            {
                position = new Vec2d(
                    RequireFinite(subject, nameof(CrewMemberSave.PositionX), saved.PositionX ?? 0.0),
                    RequireFinite(subject, nameof(CrewMemberSave.PositionY), saved.PositionY ?? 0.0));
                velocity = new Vec2d(
                    RequireFinite(subject, nameof(CrewMemberSave.VelocityX), saved.VelocityX ?? 0.0),
                    RequireFinite(subject, nameof(CrewMemberSave.VelocityY), saved.VelocityY ?? 0.0));
                angle = RequireFinite(subject, nameof(CrewMemberSave.Angle), saved.Angle ?? 0.0);
                angularVelocity = RequireFinite(
                    subject,
                    nameof(CrewMemberSave.AngularVelocity),
                    saved.AngularVelocity ?? 0.0);
            }

            var member = new CrewMember(
                saved.Name,
                saved.OxygenSeconds,
                saved.Propellant,
                saved.MaxPropellant);

            member.RestoreState(crewState, position, velocity, angle, angularVelocity);
            roster.Add(member);
        }
    }

    /// <summary>
    /// Valida el bloque de giro y lo traduce al estado del anillo.
    ///
    /// Un valor que el vuelo no puede usar se rechaza con el mismo criterio que
    /// las reservas de una pieza: una velocidad angular no finita contamina la
    /// gravedad artificial para siempre y una negativa no tiene sentido físico.
    /// </summary>
    private static ArtificialGravity.Snapshot ReadGravityRing(GravityRingSave saved)
    {
        const string Subject = "La partida";

        return new ArtificialGravity.Snapshot(
            RequireNonNegative(Subject, nameof(GravityRingSave.AngularVelocity), saved.AngularVelocity),
            RequireNonNegative(Subject, nameof(GravityRingSave.TargetGravity), saved.TargetGravity),
            RequireNonNegative(Subject, nameof(GravityRingSave.Radius), saved.Radius),
            saved.Enabled,
            saved.Stopping);
    }

    /// <summary>
    /// Rechaza un valor de estado que no es un número: un infinito o un NaN
    /// contamina para siempre la simulación que lo recibe. Devuelve el valor
    /// para usarlo en la misma expresión que lo valida.
    /// </summary>
    /// <param name="subject">A quién pertenece el valor, para el mensaje.</param>
    /// <param name="field">Nombre del campo del archivo, para el mensaje.</param>
    /// <param name="value">Valor leído.</param>
    private static double RequireFinite(string subject, string field, double value)
    {
        if (!double.IsFinite(value))
        {
            throw new SaveGameException($"{subject} tiene un valor no finito en '{field}'.");
        }

        return value;
    }

    /// <summary>
    /// Rechaza un valor negativo en una magnitud que no lo admite: oxígeno,
    /// propulsión, capacidad de la mochila, velocidad angular, gravedad objetivo
    /// y radio.
    /// </summary>
    /// <param name="subject">A quién pertenece el valor, para el mensaje.</param>
    /// <param name="field">Nombre del campo del archivo, para el mensaje.</param>
    /// <param name="value">Valor leído.</param>
    private static double RequireNonNegative(string subject, string field, double value)
    {
        if (RequireFinite(subject, field, value) < 0.0)
        {
            throw new SaveGameException($"{subject} tiene un valor negativo en '{field}'.");
        }

        return value;
    }

    /// <summary>
    /// Carga la partida de <paramref name="path"/>. Si el archivo vivo existe y
    /// no valida, usa el respaldo <c>.bak</c> con el mismo validador (item 626);
    /// el archivo que fallo queda intacto.
    /// </summary>
    public static FlightSimulator LoadFile(string path, SolarSystem system)
        => LoadFile(path, system, out _);

    /// <summary>
    /// Igual que <see cref="LoadFile(string, SolarSystem)"/> y ademas informa si
    /// el valor salio del respaldo, que es lo que el llamador necesita para
    /// avisar al jugador con <see cref="PlayerFile.BackupNotice"/>.
    /// </summary>
    public static FlightSimulator LoadFile(string path, SolarSystem system, out bool fromBackup)
        => PlayerFile.Read(path, json => Load(json, system), out fromBackup);
}
