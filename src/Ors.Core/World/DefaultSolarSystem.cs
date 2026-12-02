using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;

namespace Ors.Core.World;

/// <summary>
/// Sistema solar por defecto.
///
/// Los valores fisicos salen de los datos de planetas que el juego de
/// referencia publica en disco, carpeta "Custom Solar Systems/Example/Planet
/// Data", version 1.5: radio, gravedad, orbita, atmosfera, altura de timewarp,
/// multiplicador de SOI y profundidad de oceano. Se usan como hechos numericos
/// de referencia para lograr equivalencia funcional; la implementacion de
/// abajo es propia.
///
/// El sistema es una version a escala reducida del real: la Tierra tiene
/// 314.97 km de radio en lugar de 6371 km, lo que hace que un lanzamiento
/// orbital dure minutos y no horas. Radios y orbitas ya eran los de la referencia.
///
/// Tres datos no se pueden copiar tal cual y se documentan aca:
///
/// 1. Rotacion: los archivos de planetas no traen periodo de rotacion y el
///    la referencia de MonoBehaviours no incluye los cuerpos celestes. Se conservan
///    los periodos siderales reales que ya usaba el proyecto.
/// 2. Relieve: la formula de terreno de la referencia suma amplitudes (por ejemplo
///    35 + 5 + 1 + 30 = 71 m en la Tierra, dificultad normal). Ese es el
///    relieve de tierra firme de la referencia, pero nuestro generador escala el
///    relieve con el radio (ver <see cref="SolarSystem.GetTerrain"/>), asi que
///    <see cref="CelestialBody.MaxTerrainHeight"/> guarda el relieve que el
///    simulador produce de verdad. Usar 71 m dejaria el terreno simulado muy
///    por encima del limite declarado y romperia el corte de timewarp.
/// 3. Oceano: ver <see cref="SeaLevelFromOceanDepth"/>.
///
/// El sistema se puede construir escalado por dificultad: ver
/// <see cref="Create(DifficultyPreset)"/>. Sin preset, o con Normal, es
/// exactamente el sistema que describen los datos de arriba, magnitud por
/// magnitud.
/// </summary>
public static class DefaultSolarSystem
{
    /// <summary>
    /// Fraccion maxima del relieve que puede quedar bajo el agua. La referencia
    /// define la costa con una mascara de oceano que no viaja en los datos; sin
    /// ella, se acota para que siempre quede tierra firme donde aterrizar.
    /// </summary>
    private const double MaxOceanFraction = 0.9;

    /// <summary>Construye el sistema solar completo, listo para usar, sin escalar.</summary>
    public static SolarSystem Create() => Create(DifficultyPresets.For(Difficulty.Normal));

    /// <summary>
    /// Construye el sistema solar de un mundo nuevo: la dificultad elige el
    /// preset y la semilla cambia el relieve de todos los cuerpos.
    ///
    /// Es el camino que usa la creacion de mundo: los dos ajustes quedan
    /// grabados en <see cref="SolarSystem.Settings"/>, viajan con la partida y se
    /// vuelven a leer al cargar (<see cref="Persistence.SaveGameService.ReadWorld"/>).
    ///
    /// Es el único lector que interpreta <see cref="WorldSettings.Difficulty"/>
    /// como preset, así que exige un registro con
    /// <see cref="WorldSettings.DifficultyScalesBodies"/> en verdadero. Un sistema
    /// propio devuelve ese campo en falso y su <see cref="SolarSystem.Settings"/>
    /// no es una receta de construccion: pasarlo por acá armaría el sistema de
    /// fábrica escalado por una dificultad que ese mundo declaró sin escalar.
    /// </summary>
    /// <exception cref="ArgumentNullException">Los ajustes son nulos.</exception>
    public static SolarSystem Create(WorldSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Create(DifficultyPresets.For(settings.Difficulty), settings.TerrainSeed);
    }

    /// <summary>
    /// Construye el sistema solar escalado según el preset de dificultad.
    ///
    /// Qué se conserva y qué se escala (decidido a partir de
    /// `` de la referencia, que multiplica el radio y deja la
    /// gravedad de superficie intacta salvo que el cuerpo la declare aparte):
    ///
    /// 1. Se conserva la gravedad de superficie. En la referencia la masa se
    ///    deriva de ella con `Kepler.GetMass(g, r) = g * r^2`, así que mu crece
    ///    con el cuadrado del radio y la velocidad orbital en la superficie,
    ///    `v = sqrt(mu / r) = sqrt(g * r)`, crece con la raíz del radio. Con
    ///    Realista (radio x20) la misma nave que llega a órbita en Normal se
    ///    queda corta: es exactamente la dificultad que se busca. Conservar mu
    ///    en lugar de la gravedad habría dejado la gravedad de superficie en
    ///    9.8 / 400 m/s², un cuerpo que no sostiene ni un aterrizaje.
    /// 2. Se escala la distancia orbital con el mismo factor que el radio. Sin
    ///    eso, Fobos (469 km) quedaría enterrado dentro de Marte (3.39 millones
    ///    de metros) y la esfera de influencia dejaría de rodear al cuerpo. Con
    ///    ambas escaladas, la SOI (`a * (m / M)^0.4 * multiplicador`, calculada
    ///    en <see cref="SolarSystem.Seal"/>) escala con el radio y ninguna luna
    ///    queda fuera de su propia esfera.
    /// 3. La altura de atmósfera y su curva escalan con su propio factor, que en
    ///    la referencia es mucho menor que el del radio (3.33 y 3 contra 20). La
    ///    atmósfera queda relativamente más fina sobre un cuerpo más grande.
    /// 4. La altura de timewarp escala con la longitud, no con la atmósfera como
    ///    en la referencia (``): nuestro terreno escala con el
    ///    radio, así que un corte de timewarp escalado solo 3.33 veces quedaría
    ///    por debajo de las montañas de los cuerpos grandes.
    ///
    /// 5. Algunos cuerpos declaran su propia escala de radio o de gravedad
    ///    (``). En ese caso esa escala reemplaza a la
    ///    global para ese cuerpo, y su mu = g · r² se recalcula con los valores
    ///    resultantes. La distancia orbital se sigue escalando con la global,
    ///    como en la referencia (`smaDifficultyScale`), así que la jerarquía de
    ///    lunas no cambia y ningún satélite queda dentro de su planeta. Ver
    ///    <see cref="BodyScaleOverrides"/> para la tabla transcripta.
    ///
    /// No se escalan el período de rotación, la densidad de superficie, el
    /// multiplicador de SOI ni el relieve en metros de origen: la referencia
    /// tampoco los toca.
    ///
    /// Normal devuelve exactamente el sistema sin escalar: con las tres escalas
    /// en 1.0 y sin overrides, ningún valor pasa por una multiplicación.
    ///
    /// La semilla del terreno se aplica a todos los cuerpos: cambia el relieve y,
    /// con él, la costa, porque el nivel del mar se mide sobre el terreno
    /// generado (ver <see cref="SeaLevelFromOceanDepth"/>). No cambia ninguna
    /// magnitud orbital ni el relieve máximo declarado.
    /// </summary>
    /// <exception cref="ArgumentNullException">El preset es nulo.</exception>
    public static SolarSystem Create(DifficultyPreset preset, int terrainSeed = 0)
    {
        ArgumentNullException.ThrowIfNull(preset);

        var scaling = new SystemScaling(preset.SystemScale, preset.AtmosphereScale, preset.AtmosphereCurveScale)
        {
            BodyOverrides = preset.BodyOverrides,
        };
        var system = new SolarSystem
        {
            Name = "Sistema Solar",
            Scaling = scaling,
            Settings = new WorldSettings
            {
                Difficulty = preset.Difficulty,
                TerrainSeed = terrainSeed,

                // Este camino sí pasa la dificultad por el preset, así que el
                // mundo lo declara: es el otro lado de lo que hace el cargador de
                // sistemas propios (ver WorldSettings.DifficultyScalesBodies).
                DifficultyScalesBodies = true,
            },
        };

        // --- Estrella -------------------------------------------------------
        var sun = system.Add("Sun", 34_817_000.0, 247.0);
        sun.DisplayName = "Sol";
        sun.Atmosphere = scaling.Apply(new AtmosphereModel
        {
            Height = 300_000.0,
            SurfaceDensity = 0.005,
            Curve = 13.0,
            UpperAtmosphere = 0.5,
            ShockwaveIntensity = 0.5,
        });
        sun.MapColor = (1.0f, 0.85f, 0.3f);
        sun.TimewarpHeight = scaling.ApplyLength(500_000.0);
        sun.RotationPeriod = 0;

        // --- Planetas -------------------------------------------------------
        AddPlanet(system, "Earth", "Tierra", 314_970.0, 9.8,
            parent: "Sun", sma: 7_480_000_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.5,
            atmosphere: new AtmosphereModel { Height = 30_000.0, SurfaceDensity = 0.005, Curve = 10.0, UpperAtmosphere = 0.333 },
            color: (0.45f, 0.68f, 1.0f), timewarpHeight: 25_000.0, rotationPeriod: 43_200.0,
            oceanDepth: 5_000.0, landRelief: 71.0);

        AddPlanet(system, "Venus", "Venus", 300_000.0, 8.87,
            parent: "Sun", sma: 5_410_000_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: new AtmosphereModel { Height = 40_000.0, SurfaceDensity = 0.025, Curve = 13.0, UpperAtmosphere = 0.375 },
            color: (0.95f, 0.8f, 0.5f), timewarpHeight: 35_000.0, rotationPeriod: -20_995_200.0);

        AddPlanet(system, "Mercury", "Mercurio", 120_000.0, 3.27,
            parent: "Sun", sma: 2_895_000_000.0, ecc: 0.20, argP: 29.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.6f, 0.55f, 0.5f), timewarpHeight: 2_500.0, rotationPeriod: 5_061_600.0);

        AddPlanet(system, "Mars", "Marte", 169_500.0, 3.61,
            parent: "Sun", sma: 11_395_000_000.0, ecc: 0.10, argP: 286.0, direction: 1, soiMultiplier: 2.5,
            atmosphere: new AtmosphereModel
            {
                Height = 20_000.0,
                SurfaceDensity = 0.0008,
                Curve = 9.0,
                UpperAtmosphere = 0.15,
                ShockwaveIntensity = 0.35,
                ParachuteMultiplier = 1.8,
            },
            color: (0.85f, 0.42f, 0.25f), timewarpHeight: 15_000.0, rotationPeriod: 88_642.0);

        AddPlanet(system, "Jupiter", "Júpiter", 3_500_000.0, 24.8,
            parent: "Sun", sma: 38_930_000_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.5,
            atmosphere: new AtmosphereModel
            {
                Height = 100_000.0, SurfaceDensity = 0.025, Curve = 15.0, UpperAtmosphere = 0.3,
                ShockwaveIntensity = 0.5, ParachuteMultiplier = 3.0,
            },
            color: (0.85f, 0.7f, 0.5f), timewarpHeight: 80_000.0, rotationPeriod: 35_640.0);

        AddPlanet(system, "Saturn", "Saturno", 2_911_600.0, 10.44,
            parent: "Sun", sma: 71_676_500_000.0, ecc: 0.05, argP: 339.39, direction: 1, soiMultiplier: 1.5,
            atmosphere: new AtmosphereModel
            {
                Height = 100_000.0, SurfaceDensity = 0.025, Curve = 15.0, UpperAtmosphere = 0.3,
                ShockwaveIntensity = 0.5, ParachuteMultiplier = 3.0,
            },
            color: (0.9f, 0.82f, 0.6f), timewarpHeight: 80_000.0, rotationPeriod: 38_340.0);

        AddPlanet(system, "Uranus", "Urano", 1_268_100.0, 8.69,
            parent: "Sun", sma: 143_548_581_600.0, ecc: 0.04, argP: 97.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: new AtmosphereModel
            {
                Height = 100_000.0, SurfaceDensity = 0.025, Curve = 15.0, UpperAtmosphere = 0.3,
                ShockwaveIntensity = 0.5, ParachuteMultiplier = 3.0,
            },
            color: (0.55f, 0.85f, 0.9f), timewarpHeight: 80_000.0, rotationPeriod: -61_200.0);

        AddPlanet(system, "Neptune", "Neptuno", 1_238_200.0, 11.15,
            parent: "Sun", sma: 224_920_500_000.0, ecc: 0.0, argP: 273.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: new AtmosphereModel
            {
                Height = 100_000.0, SurfaceDensity = 0.025, Curve = 15.0, UpperAtmosphere = 0.3,
                ShockwaveIntensity = 0.5, ParachuteMultiplier = 3.0,
            },
            color: (0.35f, 0.55f, 0.95f), timewarpHeight: 80_000.0, rotationPeriod: 57_960.0);

        AddPlanet(system, "Pluto", "Plutón", 59_400.0, 0.62,
            parent: "Sun", sma: 295_321_156_550.0, ecc: 0.24, argP: 0.0, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.75f, 0.65f, 0.55f), timewarpHeight: 2_000.0, rotationPeriod: -551_800.0);

        AddPlanet(system, "Ceres", "Ceres", 23_475.0, 0.284,
            parent: "Sun", sma: 20_700_000_000.0, ecc: 0.07, argP: 73.6, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.55f, 0.55f, 0.58f), timewarpHeight: 3_000.0, rotationPeriod: 32_400.0);

        // --- Lunas de la Tierra ---------------------------------------------
        AddPlanet(system, "Moon", "Luna", 86_500.0, 1.42,
            parent: "Earth", sma: 11_200_000.0, ecc: 0.055, argP: 304.0, direction: 1, soiMultiplier: 1.35,
            atmosphere: null, color: (0.7f, 0.7f, 0.72f), timewarpHeight: 5_000.0, rotationPeriod: 2_361_000.0);

        AddPlanet(system, "Near_Earth_Asteroid", "Asteroide cercano", 100.0, 0.034,
            parent: "Earth", sma: 37_200_000.0, ecc: 0.37, argP: 247.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.5f, 0.45f, 0.4f), timewarpHeight: 250.0, rotationPeriod: 0.0);

        // --- Lunas de Marte --------------------------------------------------
        AddPlanet(system, "Phobos", "Fobos", 1_000.0, 0.087,
            parent: "Mars", sma: 469_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.55f, 0.5f, 0.45f), timewarpHeight: 1_000.0, rotationPeriod: 27_554.0);

        AddPlanet(system, "Deimos", "Deimos", 600.0, 0.054,
            parent: "Mars", sma: 1_173_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.55f, 0.5f, 0.45f), timewarpHeight: 1_000.0, rotationPeriod: 109_080.0);

        // --- Lunas de Júpiter ------------------------------------------------
        AddPlanet(system, "Io", "Ío", 91_000.0, 1.796,
            parent: "Jupiter", sma: 16_868_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.9f, 0.85f, 0.45f), timewarpHeight: 5_000.0, rotationPeriod: 152_900.0);

        AddPlanet(system, "Europa", "Europa", 78_000.0, 1.314,
            parent: "Jupiter", sma: 26_836_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.5,
            atmosphere: null, color: (0.85f, 0.82f, 0.75f), timewarpHeight: 5_000.0, rotationPeriod: 306_800.0);

        AddPlanet(system, "Ganymede", "Ganimedes", 132_000.0, 1.428,
            parent: "Jupiter", sma: 42_816_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.25,
            atmosphere: null, color: (0.65f, 0.62f, 0.58f), timewarpHeight: 5_000.0, rotationPeriod: 618_200.0);

        AddPlanet(system, "Callisto", "Calisto", 120_000.0, 1.235,
            parent: "Jupiter", sma: 75_200_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.25,
            atmosphere: null, color: (0.5f, 0.48f, 0.45f), timewarpHeight: 5_000.0, rotationPeriod: 1_441_900.0);

        AddPlanet(system, "Thebe", "Tebe", 2_465.0, 0.019,
            parent: "Jupiter", sma: 8_875_560.0, ecc: 0.01, argP: 0.0, direction: 1, soiMultiplier: 8.0,
            atmosphere: null, color: (0.45f, 0.42f, 0.4f), timewarpHeight: 2_000.0, rotationPeriod: 0.0);

        // --- Lunas de Saturno ------------------------------------------------
        AddPlanet(system, "Mimas", "Mimas", 9_910.0, 0.064,
            parent: "Saturn", sma: 7_421_560.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 3.0,
            atmosphere: null, color: (0.75f, 0.75f, 0.75f), timewarpHeight: 3_000.0, rotationPeriod: 81_400.0);

        AddPlanet(system, "Enceladus", "Encélado", 12_600.0, 0.113,
            parent: "Saturn", sma: 9_521_480.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 3.0,
            atmosphere: null, color: (0.9f, 0.9f, 0.92f), timewarpHeight: 2_000.0, rotationPeriod: 118_400.0);

        AddPlanet(system, "Tethys", "Tetis", 26_550.0, 0.146,
            parent: "Saturn", sma: 11_784_760.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 3.0,
            atmosphere: null, color: (0.8f, 0.8f, 0.8f), timewarpHeight: 1_000.0, rotationPeriod: 163_000.0);

        AddPlanet(system, "Dione", "Dione", 28_070.0, 0.212,
            parent: "Saturn", sma: 15_095_840.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.8f, 0.8f, 0.82f), timewarpHeight: 1_000.0, rotationPeriod: 236_200.0);

        AddPlanet(system, "Rhea", "Rea", 38_175.0, 0.26,
            parent: "Saturn", sma: 21_081_600.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.78f, 0.78f, 0.8f), timewarpHeight: 2_000.0, rotationPeriod: 390_400.0);

        AddPlanet(system, "Titan", "Titán", 128_700.0, 1.35,
            parent: "Saturn", sma: 48_874_800.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: new AtmosphereModel { Height = 40_000.0, SurfaceDensity = 0.015, Curve = 13.0, UpperAtmosphere = 0.375 },
            color: (0.9f, 0.7f, 0.4f), timewarpHeight: 40_000.0, rotationPeriod: 1_377_600.0,
            oceanDepth: 500.0, landRelief: 4_001.0);

        AddPlanet(system, "Iapetus", "Jápeto", 36_750.0, 0.223,
            parent: "Saturn", sma: 142_432_800.0, ecc: 0.02, argP: 0.0, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.6f, 0.58f, 0.55f), timewarpHeight: 5_000.0, rotationPeriod: 7_906_000.0);

        AddPlanet(system, "Pan", "Pan", 705.0, 0.031,
            parent: "Saturn", sma: 6_329_600.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 5.0,
            atmosphere: null, color: (0.7f, 0.7f, 0.7f), timewarpHeight: 1_000.0, rotationPeriod: 0.0);

        // --- Lunas de Urano --------------------------------------------------
        AddPlanet(system, "Miranda", "Miranda", 11_790.0, 0.076,
            parent: "Uranus", sma: 5_175_600.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 3.0,
            atmosphere: null, color: (0.7f, 0.72f, 0.75f), timewarpHeight: 3_000.0, rotationPeriod: 122_000.0);

        AddPlanet(system, "Ariel", "Ariel", 28_945.0, 0.246,
            parent: "Uranus", sma: 7_636_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.75f, 0.75f, 0.78f), timewarpHeight: 2_000.0, rotationPeriod: 217_700.0);

        AddPlanet(system, "Umbriel", "Umbriel", 29_235.0, 0.195,
            parent: "Uranus", sma: 10_640_000.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.5,
            atmosphere: null, color: (0.45f, 0.45f, 0.48f), timewarpHeight: 2_000.0, rotationPeriod: 358_100.0);

        AddPlanet(system, "Titania", "Titania", 39_400.0, 0.371,
            parent: "Uranus", sma: 17_436_400.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.5,
            atmosphere: null, color: (0.72f, 0.7f, 0.68f), timewarpHeight: 3_000.0, rotationPeriod: 752_400.0);

        AddPlanet(system, "Oberon", "Oberón", 38_070.0, 0.358,
            parent: "Uranus", sma: 23_340_800.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.65f, 0.6f, 0.58f), timewarpHeight: 3_000.0, rotationPeriod: 1_161_000.0);

        AddPlanet(system, "Puck", "Puck", 4_050.0, 0.054,
            parent: "Uranus", sma: 3_440_160.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 4.0,
            atmosphere: null, color: (0.6f, 0.6f, 0.62f), timewarpHeight: 2_000.0, rotationPeriod: 0.0);

        // --- Lunas de Neptuno ------------------------------------------------
        AddPlanet(system, "Triton", "Tritón", 67_670.0, 0.779,
            parent: "Neptune", sma: 14_190_360.0, ecc: 0.0, argP: 0.0, direction: -1, soiMultiplier: 2.0,
            atmosphere: null, color: (0.8f, 0.78f, 0.75f), timewarpHeight: 2_000.0, rotationPeriod: -508_000.0);

        AddPlanet(system, "Proteus", "Proteo", 10_450.0, 0.054,
            parent: "Neptune", sma: 4_705_880.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 4.0,
            atmosphere: null, color: (0.5f, 0.5f, 0.52f), timewarpHeight: 4_000.0, rotationPeriod: 0.0);

        AddPlanet(system, "Naiad", "Náyade", 1_650.0, 0.054,
            parent: "Neptune", sma: 1_928_976.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 7.0,
            atmosphere: null, color: (0.55f, 0.55f, 0.55f), timewarpHeight: 2_000.0, rotationPeriod: 0.0);

        // --- Lunas de Plutón --------------------------------------------------
        AddPlanet(system, "Charon", "Caronte", 30_300.0, 0.288,
            parent: "Pluto", sma: 701_440.0, ecc: 0.0, argP: 0.0, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.7f, 0.68f, 0.66f), timewarpHeight: 2_000.0, rotationPeriod: 551_800.0);

        AddPlanet(system, "Nix", "Nix", 2_490.0, 0.002,
            parent: "Pluto", sma: 1_947_760.0, ecc: 0.002, argP: 0.0, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.65f, 0.63f, 0.6f), timewarpHeight: 2_000.0, rotationPeriod: 0.0);

        AddPlanet(system, "Hydra", "Hidra", 1_900.0, 0.005,
            parent: "Pluto", sma: 2_589_520.0, ecc: 0.005, argP: 0.0, direction: 1, soiMultiplier: 1.0,
            atmosphere: null, color: (0.65f, 0.63f, 0.6f), timewarpHeight: 2_500.0, rotationPeriod: 0.0);

        system.Seal();
        return system;
    }

    /// <summary>
    /// Traduce la profundidad de oceano de la referencia a un nivel del mar de
    /// nuestro modelo.
    ///
    /// En el juego original el mar esta anclado en el radio del cuerpo: donde
    /// hay agua el terreno se hunde <paramref name="oceanDepth"/> metros por
    /// debajo del radio y la tierra firme sube hasta <paramref name="landRelief"/>
    /// metros sobre el radio. Nuestro terreno nunca baja de cero, asi que no
    /// hay fondo negativo donde hundir el mar: se comprime el perfil original
    /// (-profundidad a +relieve) dentro del relieve efectivo del generador
    /// (minimo a maximo) y el mar queda a la fraccion
    /// profundidad / (profundidad + relieve) de ese relieve, igual que en el
    /// original. La fraccion se acota a <see cref="MaxOceanFraction"/> porque
    /// la referencia decide la costa con una mascara que no esta en los datos.
    ///
    /// Tierra: profundidad 5000 m y relieve 71 m dan casi todo el perfil bajo
    /// el agua, acotado al 90%. Titan: 500 m y 4001 m dan lagos someros en las
    /// zonas bajas.
    /// </summary>
    private static double SeaLevelFromOceanDepth(SolarSystem system, CelestialBody body, double oceanDepth, double landRelief)
    {
        const int samples = 360;
        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;

        for (int i = 0; i < samples; i++)
        {
            double height = system.TerrainHeightAt(body, i * System.Math.Tau / samples);
            min = System.Math.Min(min, height);
            max = System.Math.Max(max, height);
        }

        double fraction = System.Math.Min(MaxOceanFraction, oceanDepth / (oceanDepth + landRelief));
        return min + (max - min) * fraction;
    }

    private static CelestialBody AddPlanet(
        SolarSystem system,
        string codeName,
        string displayName,
        double radius,
        double gravity,
        string parent,
        double sma,
        double ecc,
        double argP,
        int direction,
        double soiMultiplier,
        AtmosphereModel? atmosphere,
        (float R, float G, float B) color,
        double timewarpHeight,
        double rotationPeriod,
        double oceanDepth = 0.0,
        double landRelief = 0.0)
    {
        var parentBody = system.Require(parent);
        var body = system.Add(codeName, radius, gravity);
        body.DisplayName = displayName;
        body.Parent = parentBody;
        body.Atmosphere = atmosphere is null ? null : system.Scaling.Apply(atmosphere);
        body.MapColor = color;
        body.TimewarpHeight = system.Scaling.ApplyLength(timewarpHeight);
        body.RotationPeriod = rotationPeriod;
        body.SphereOfInfluenceMultiplier = soiMultiplier;

        // El relieve maximo declarado tiene que cubrir el terreno que el
        // generador produce de verdad: se toma del mismo generador que usa el
        // resto de la simulacion para que no haya dos escalas distintas.
        body.MaxTerrainHeight = system.GetTerrain(body).MaxHeight;

        if (oceanDepth > 0.0)
        {
            body.SeaLevel = SeaLevelFromOceanDepth(system, body, oceanDepth, landRelief);
        }

        // El argumento del periapsis viene en grados en los datos de origen. La
        // distancia orbital se escala con el radio del sistema: el parámetro
        // gravitacional del padre ya sale escalado de su masa.
        body.Orbit = ConicOrbit.FromElements(
            system.Scaling.ApplyLength(sma),
            ecc,
            argP * MathUtil.Deg2Rad,
            trueAnomaly: 0.0,
            gravitationalParameter: parentBody.Mass,
            time: 0.0,
            direction: direction);

        return body;
    }
}
