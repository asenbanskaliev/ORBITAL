namespace Ors.Core.Settings;

/// <summary>
/// Preferencias del jugador.
///
/// Son pocas a proposito: volumen, limite de tiempo acelerado, dificultad
/// termica, dificultad de paracaidas, pantalla completa, resolucion e idioma de
/// la interfaz. Cada una cambia algo verificable del juego, no un adorno.
/// </summary>
public sealed class GameSettings
{
    public const int CurrentVersion = 1;

    /// <summary>Volumen general, de 0 a 1.</summary>
    public double MasterVolume { get; set; } = 0.8;

    /// <summary>Audio silenciado.</summary>
    public bool Muted { get; set; }

    /// <summary>Autoguardado independiente: 0 desactivado; 60, 180 o 300 segundos reales.</summary>
    public int AutoSaveIntervalSeconds { get; set; }


    /// <summary>
    /// Ultimo escalon de tiempo acelerado que sigue calculando fisica.
    /// De 0 a 3: 1x, 2x, 3x y 5x.
    /// </summary>
    public int MaxPhysicsTimewarpIndex { get; set; } = 3;

    /// <summary>
    /// Multiplicador de calor de reingreso. 1 es la dificultad normal; menos de
    /// 1 perdona mas, mas de 1 exige escudo para cualquier reentrada.
    /// </summary>
    public double HeatDifficulty { get; set; } = 1.0;

    /// <summary>
    /// Multiplicador del area efectiva de los paracaidas que elige el jugador. 1
    /// es la dificultad normal; menos de 1 frena menos y mas de 1 hace frenar
    /// mas. Se multiplica con el valor del preset, no lo reemplaza.
    /// </summary>
    public double ParachuteDifficulty { get; set; } = 1.0;

    /// <summary>
    /// Dificultad elegida. Normal por defecto: las piezas del catalogo son esa
    /// tabla, y los otros presets escalan ISP y masas al construir.
    /// </summary>
    public Ors.Core.Career.Difficulty Difficulty { get; set; } = Ors.Core.Career.Difficulty.Normal;

    /// <summary>
    /// Multiplicador de calor del ajuste del jugador compuesto con el nivel que
    /// dicta la partida, no con el de las preferencias (item 472).
    ///
    /// La dificultad de una partida es el dato de esa partida: viaja en su
    /// archivo y escala sus planetas. El perfil de vuelo lee la misma, de modo
    /// que tocar otro nivel en la pantalla de partida nueva no cambia el calor
    /// de la partida que ya estaba guardada. El nivel del argumento es el que
    /// manda.
    ///
    /// Es la unica puerta del calor: no hay una lectura que tome
    /// <see cref="Difficulty"/> por su cuenta (item 486). La tenia, y quedo sin
    /// lector de juego cuando el 472 saco la preferencia del perfil de vuelo;
    /// una segunda puerta que volviera a componer con <see cref="Difficulty"/> se
    /// podria usar por error y devolveria el defecto del 472 -calor de la partida
    /// guardada con el nivel de la pantalla- sin que ninguna prueba lo note.
    ///
    /// Los dos factores se multiplican porque son dos ejes distintos: el ajuste
    /// del jugador es su preferencia y el preset es el balance de la partida. El
    /// producto conserva los dos, y 1.0 en cualquiera deja pasar al otro tal
    /// cual.
    ///
    /// La dificultad se valida aca, no solo en <see cref="Clamped"/>: un nivel
    /// fuera del enum (un ajustes.json editado a mano) cae en Normal en vez de
    /// hacer fallar el vuelo al entrar en <c>DifficultyPresets.For</c>.
    ///
    /// No se guarda: es una lectura derivada de dos campos que ya viajan en el
    /// archivo, y un campo de mas en ajustes.json seria un cambio de formato sin
    /// necesidad.
    /// </summary>
    /// <param name="difficulty">Nivel de la partida en curso o por empezar.</param>
    public double HeatMultiplierFor(Ors.Core.Career.Difficulty difficulty)
    {
        Ors.Core.Career.Difficulty level = System.Enum.IsDefined(difficulty)
            ? difficulty
            : Ors.Core.Career.Difficulty.Normal;

        return HeatDifficulty
               * Ors.Core.Career.DifficultyPresets.For(level).HeatVelocityMultiplier;
    }

    /// <summary>
    /// Multiplicador del paracaidas del ajuste del jugador compuesto con el
    /// nivel que dicta la partida, no con el de las preferencias (item 472).
    /// Vale el mismo criterio que <see cref="HeatMultiplierFor"/>: la dificultad
    /// de la partida es la del archivo y el perfil de vuelo la lee de ahi, y es
    /// la unica puerta del paracaidas (item 486).
    /// </summary>
    /// <param name="difficulty">Nivel de la partida en curso o por empezar.</param>
    public double ParachuteMultiplierFor(Ors.Core.Career.Difficulty difficulty)
    {
        Ors.Core.Career.Difficulty level = System.Enum.IsDefined(difficulty)
            ? difficulty
            : Ors.Core.Career.Difficulty.Normal;

        return ParachuteDifficulty
               * Ors.Core.Career.DifficultyPresets.For(level).ParachuteMultiplier;
    }

    /// <summary>
    /// Pantalla completa. Apagada por defecto: la ventana del proyecto arranca
    /// con tamano propio, y cambiar a pantalla completa sin pedirlo mueve la
    /// ventana del jugador en el primer arranque.
    /// </summary>
    public bool Fullscreen { get; set; }

    /// <summary>
    /// Resolucion de la ventana. Solo tiene efecto fuera de pantalla completa;
    /// se guarda igual para que volver a ventana recupere el tamano elegido.
    /// </summary>
    public VideoResolution Resolution { get; set; } = VideoModes.Default;

    /// <summary>
    /// Idioma de la interfaz.
    ///
    /// Se llama `UiLanguage` y no `Language` para no tapar el tipo
    /// <see cref="Ors.Core.Text.Language"/> dentro de esta clase: un miembro con
    /// el mismo nombre que el tipo rompe cualquier `Language.Spanish` escrito en
    /// el mismo archivo, que es el error que ya costo una tanda con `Math`.
    /// </summary>
    public Ors.Core.Text.Language UiLanguage { get; set; } = Ors.Core.Text.Language.Spanish;

    /// <summary>Valores de fabrica.</summary>
    public static GameSettings Default => new();

    /// <summary>
    /// Devuelve una copia con todos los valores dentro de rango.
    ///
    /// La copia la arma <see cref="CopyFrom"/>, que es la unica lista de campos
    /// de la clase; aca solo quedan las validaciones de los que tienen rango. Un
    /// campo nuevo se agrega en <see cref="CopyFrom"/> y viaja solo a la copia,
    /// sin que haya que acordarse de escribirlo dos veces.
    /// </summary>
    public GameSettings Clamped()
    {
        var clamped = new GameSettings();
        clamped.CopyFrom(this);

        clamped.MasterVolume = System.Math.Clamp(clamped.MasterVolume, 0.0, 1.0);
        if (clamped.AutoSaveIntervalSeconds is not (0 or 60 or 180 or 300))
            clamped.AutoSaveIntervalSeconds = 0;
        clamped.MaxPhysicsTimewarpIndex = System.Math.Clamp(clamped.MaxPhysicsTimewarpIndex, 0, 3);
        clamped.HeatDifficulty = System.Math.Clamp(clamped.HeatDifficulty, 0.25, 3.0);
        clamped.ParachuteDifficulty = System.Math.Clamp(clamped.ParachuteDifficulty, 0.25, 3.0);

        // Un valor fuera del enum (ajustes.json editado a mano) no tiene preset
        // y haria fallar DifficultyPresets.For al construir.
        clamped.Difficulty = System.Enum.IsDefined(clamped.Difficulty)
            ? clamped.Difficulty
            : Ors.Core.Career.Difficulty.Normal;

        // Una resolucion que esta lista no ofrece (ajustes.json editado a mano,
        // o una que se quito del juego) no se puede aplicar: cae en la base en
        // vez de dejar la ventana en un tamano que nadie eligio.
        clamped.Resolution = VideoModes.IsSupported(clamped.Resolution)
            ? clamped.Resolution
            : VideoModes.Default;

        // Un idioma que esta version no conoce (ajustes.json editado a mano, o un
        // idioma que se quito) cae en el de fabrica: la interfaz siempre tiene
        // que tener uno.
        clamped.UiLanguage = System.Enum.IsDefined(clamped.UiLanguage)
            ? clamped.UiLanguage
            : Ors.Core.Text.Language.Spanish;

        return clamped;
    }

    /// <summary>
    /// Copia en esta instancia los valores de <paramref name="other"/>, sin
    /// reemplazarla.
    ///
    /// Existe para que las preferencias sean un solo objeto mientras el juego
    /// corre: la pantalla de ajustes, el selector de dificultad y la tecla de
    /// silencio guardan la referencia y tienen que seguir leyendo la misma
    /// despues de guardar. Reemplazar la instancia dejaba a cada uno con una
    /// copia vieja, y el proximo guardado de la pantalla pisaba lo que hubiera
    /// escrito el otro.
    ///
    /// Es la unica lista de campos de la clase: <see cref="Clamped"/> la usa para
    /// armar su copia. No valida nada; el recorte lo hace <see cref="Clamped"/>
    /// sobre su copia.
    /// </summary>
    public void CopyFrom(GameSettings other)
    {
        System.ArgumentNullException.ThrowIfNull(other);

        // Copiar sobre la misma instancia es valido: cada linea lee el campo
        // antes de escribirlo.
        MasterVolume = other.MasterVolume;
        Muted = other.Muted;
        AutoSaveIntervalSeconds = other.AutoSaveIntervalSeconds;
        MaxPhysicsTimewarpIndex = other.MaxPhysicsTimewarpIndex;
        HeatDifficulty = other.HeatDifficulty;
        ParachuteDifficulty = other.ParachuteDifficulty;
        Difficulty = other.Difficulty;
        Fullscreen = other.Fullscreen;
        Resolution = other.Resolution;
        UiLanguage = other.UiLanguage;
    }


    public override string ToString()
        => $"volumen {MasterVolume:0.00}{(Muted ? " (mudo)" : string.Empty)}, " +
           $"warp fisico hasta {MaxPhysicsTimewarpIndex}, calor x{HeatDifficulty:0.00}, " +
           $"{(Fullscreen ? "pantalla completa" : Resolution.ToString())}";
}
