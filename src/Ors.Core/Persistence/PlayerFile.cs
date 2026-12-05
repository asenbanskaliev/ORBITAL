using System.Runtime.ExceptionServices;
using System.Text;

// Los puntos de inyeccion de las pruebas del item 646 son `internal` y no
// publicos a proposito: son la unica forma de hacer fallar el movimiento del
// temporal, que desde afuera no se puede provocar (ver el comentario de
// TempMoveHook y analisis/cambios/646-vuelta-atras.md).
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Ors.Core.Tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Ors.Persistence.Probe")]

namespace Ors.Core.Persistence;

/// <summary>
/// Puerta unica de escritura de los archivos del jugador.
///
/// Todos los escritores del nucleo —partida, flota, disenio, sistema propio,
/// ajustes, teclas y piezas— escriben por aca. Antes cada uno hacia
/// <c>File.WriteAllText</c> sobre la ruta viva: un corte de luz, un disco lleno
/// o un cierre forzado a mitad dejaba el archivo truncado y sin la version
/// anterior (hallazgo F1 de la revision C13), y el arranque caia a la nave de
/// ejemplo o reiniciaba la economia.
///
/// La forma es una sola y tiene tres pasos:
///
/// 1. El contenido se escribe entero en un temporal del mismo directorio y se
///    fuerza a disco. La ruta viva no se abre para escritura en ningun momento,
///    asi que un corte durante este paso no puede truncarla.
/// 2. El temporal se intercambia con <see cref="File.Replace(string, string, string)"/>
///    cuando el sistema lo ofrece: en el mismo volumen el reemplazo es atomico y
///    el archivo anterior pasa al respaldo <c>.bak</c>. O queda el archivo nuevo,
///    o queda el anterior: nunca medio archivo.
/// 3. Si el sistema no ofrece reemplazo atomico, el anterior se renombra al
///    respaldo y recien despues el temporal toma su lugar. El respaldo ya existe
///    durante toda la ventana, de modo que un corte deja el contenido anterior
///    recuperable aunque el archivo vivo falte un instante.
///
/// Si algo falla, el temporal se descarta y la excepcion sale: el llamador decide
/// que avisar, y el archivo anterior sigue intacto.
///
/// El respaldo es <c>nombre.json.bak</c> y guarda siempre la version
/// inmediatamente anterior. Es la recuperacion manual de un archivo que una
/// version nueva del formato ya no sepa leer.
///
/// Desde el item 626 la puerta tambien lee: <see cref="Read{T}"/> entrega el
/// archivo vivo ya validado por el lector de turno y, solo si ese archivo
/// existe y no pasa la validacion, intenta el respaldo con el mismo validador.
/// La decision vive aca una sola vez y cada lector la hereda, en vez de
/// repetirla.
///
/// Desde el item 629 la recuperacion tiene cuarentena. Una lectura que entrego
/// el respaldo deja anotado que el archivo vivo de esa ruta no valia, y el
/// guardado siguiente de esa misma ruta aparta el archivo vivo como
/// <c>nombre.json.danado</c> antes de escribir, en vez de empujarlo al respaldo
/// con <see cref="File.Replace(string, string, string)"/>. Sin esa regla el
/// primer guardado despues de recuperar convertia la unica copia sana en la
/// copia danada, que es justo el dano que la recuperacion del 626 no impedia.
/// El archivo apartado no se borra nunca: se renombra.
///
/// Desde el item 708 (707-P1) la puerta defiende tambien el respaldo de un
/// archivo vivo que cambio por fuera. La puerta anota el texto exacto que
/// entrego en cada lectura validada y en cada guardado con exito; antes de mover
/// el archivo vivo al respaldo comprueba que siga siendo ese texto. Si cambio
/// (un corte, una edicion a mano, una compilacion vieja), ese contenido no es
/// una version anterior: se aparta como <c>nombre.json.danado</c> y el respaldo
/// sano no se toca. La comprobacion no depende del formato ni de un validador:
/// es «el archivo es el que la puerta dejo», que es lo unico que una puerta de
/// escritura puede afirmar sin conocer el documento. Si la puerta nunca vio el
/// archivo vivo (primer guardado de un archivo que nadie leyo por aca), rota
/// como siempre; los lectores que todavia no pasan por la puerta son el 709.
///
/// La misma unidad cierra dos huecos mas: el temporal se verifica completo
/// contra el contenido antes de cualquier paso destructivo (y un punto de
/// inyeccion interno deja medir ese orden), y dos instancias se turnan con un
/// cerrojo con nombre sobre la ruta destino, de modo que el segundo espera en
/// vez de competir por el temporal compartido. El cerrojo es de la sesion de
/// Windows: dos ventanas del juego en la misma sesion se turnan; el proceso
/// sigue siendo uno por sesion, que es la decision D5.
///
/// Desde el item 710 (707-P3) la puerta tampoco informa exito sobre un archivo
/// que no quedo escrito: despues de publicar el temporal, lee de vuelta el
/// archivo vivo y lo compara con el contenido. Si no coincide —o no existe— sale
/// una <see cref="System.IO.IOException"/> que nombra el archivo, y la ruta
/// queda marcada para que el guardado siguiente la aparte como danada. El
/// llamador que decidia el mensaje ya distinguia exito de fallo
/// (<c>Main.ApplySaveKey</c>, <c>game/Scripts/Main.cs:2339-2345</c>); lo que
/// faltaba era que el fallo llegara hasta ahi.
///
/// Desde el item 713 la puerta no carga un archivo por encima de
/// <see cref="MaxFileBytes"/> (1 MiB, fijado por la medicion de
/// analisis/c21/D6-LIMITE.md). La regla es rechazar, nunca cargar en silencio:
/// el archivo que lo supera —vivo o respaldo, que son las dos lecturas de la
/// puerta— sale con <see cref="PlayerFileTooLargeException"/>, que nombra el
/// tamano y el limite, y no se toca ni se aparta. El limite se mira sobre el
/// handle ya abierto, de modo que no hay ventana entre medir y leer. Si el
/// jugador prefiere un aviso en lugar de un rechazo, es una decision del
/// propietario y se cambia en este unico punto.
///
/// Desde el item 724 la puerta sostiene el archivo en vez de resolver la ruta.
/// La revision adversarial C21-R midio tres ventanas que dejaban pasar el dano:
///
/// 1. Entre la comprobacion del archivo vivo y el reemplazo, un escritor ajeno
///    podia cambiar el archivo y el respaldo terminaba con sus bytes
///    (<c>bak_es_el_roto=True</c>, 5 de 5). Ahora el vivo se abre una sola vez,
///    con <see cref="FileShare.Read"/> —que niega la escritura ajena— y
///    <see cref="FileShare.Delete"/> —que deja a la puerta renombrarlo—, y ese
///    handle se sostiene desde la comprobacion hasta que la rotacion termina: lo
///    que llega al respaldo es lo que se valido. El cerrojo, ademas, se pide por
///    identidad del archivo (los junctions resueltos) y no por el texto de la
///    ruta, porque dos nombres del mismo archivo pedian dos cerrojos distintos.
/// 2. Entre la lectura de vuelta y el retorno del guardado, un escritor ajeno
///    dejaba el archivo sin los bytes que la puerta acababa de dar por escritos
///    (<c>exito_sin_los_bytes=3</c>). Ahora la verificacion devuelve el handle
///    abierto, con el mismo permiso que niega escritura, y la puerta lo sostiene
///    hasta retornar.
/// 3. La copia que rescataba al jugador moria en el guardado siguiente
///    (<c>C4_copia_sana_sostenida=NINGUN ARTEFACTO</c>, 12 de 12): el respaldo
///    rota con cada guardado. La recuperacion deja esa copia aparte en
///    <c>nombre.json.bak.1</c>, una generacion que ningun guardado pisa.
/// </summary>
public static class PlayerFile
{
    /// <summary>Sufijo del respaldo con la version anterior del archivo.</summary>
    public const string BackupSuffix = ".bak";

    /// <summary>Sufijo del temporal que se escribe antes de reemplazar.</summary>
    public const string TempSuffix = ".tmp";

    /// <summary>
    /// Sufijo del archivo danado que se aparta en el guardado siguiente a una
    /// recuperacion (item 629).
    /// </summary>
    public const string DamagedSuffix = ".danado";

    /// <summary>
    /// Sufijo de la copia que rescato al jugador: la primera generacion del
    /// respaldo, apartada de la rotacion (item 724).
    /// </summary>
    public const string RescuedSuffix = ".bak.1";

    /// <summary>
    /// Tamano maximo, en bytes, de un archivo del jugador que la puerta acepta
    /// leer: 1 MiB (1 048 576 B). No es un numero redondo elegido a mano: lo fijo
    /// la medicion de analisis/c21/D6-LIMITE.md. Cubre con 3,59x el peor caso
    /// realista medido (25 naves completas, 292 111 B), con 48x el
    /// <c>sistema.json</c> real (21 841 B) y con 181x el <c>partida.json</c> real
    /// (5 794 B); su lectura cuesta 8,2 ms (partida individual) o 17,4 ms
    /// (flota), mientras 64 MiB cuestan 609-988 ms y 321-513 MiB de asignacion.
    /// </summary>
    public const long MaxFileBytes = 1L * 1024 * 1024;

    /// <summary>
    /// Rutas cuyo archivo vivo no paso la validacion en alguna lectura y que
    /// todavia no guardaron desde entonces, es decir, rutas en las que el
    /// respaldo ya es la unica copia sana.
    ///
    /// La marca es de la ruta y no de la puerta: recuperar una partida no puede
    /// cambiar como se guarda otro archivo del jugador. No se borra porque una
    /// lectura posterior acepte el mismo texto: el mismo archivo puede pasar el
    /// validador de los tutoriales y no el del vuelo, y desarmar la cuarentena
    /// con esa lectura dejaria el respaldo sano a un guardado de distancia.
    ///
    /// Tampoco necesita sobrevivir al proceso: si el jugador cierra entre
    /// recuperar y guardar, el archivo vivo sigue roto y la lectura siguiente
    /// vuelve a recuperar y a marcar la ruta, asi que la cuarentena llega igual
    /// al primer guardado que pueda pisar el respaldo.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> BrokenLive =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Texto exacto que la puerta entrego en la ultima lectura validada o en el
    /// ultimo guardado con exito de cada ruta (item 708).
    ///
    /// Es la prueba de que el archivo vivo sigue siendo el que la puerta dejo:
    /// un texto distinto no es una version anterior del documento, es un archivo
    /// que cambio por fuera y no puede reemplazar al respaldo sano. La marca es
    /// de la ruta, como <see cref="BrokenLive"/>, y tampoco necesita sobrevivir
    /// al proceso: en la sesion siguiente la primera lectura validada la repone.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> LastGood =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Cerrojos de escritura por ruta destino (item 708). Un solo
    /// <see cref="Mutex"/> con nombre por ruta: la clave es la identidad
    /// canonica del archivo —<see cref="WriteLockKey"/>, con los junctions
    /// resueltos—, de modo que dos instancias que guardan el mismo archivo
    /// piden el mismo cerrojo aunque lo nombren distinto. No se liberan al
    /// terminar: duran lo que dura el proceso y uno de ellos descartado
    /// mientras otro hilo espera es peor que uno de mas.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Mutex> WriteGates =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Espera maxima por el cerrojo de una ruta. Una instancia que murio con el
    /// cerrojo tomado lo libera el sistema; una que tarda mas que esto esta
    /// colgada y el guardado falla con un error que lo dice, en vez de esperar
    /// para siempre.
    /// </summary>
    private static readonly TimeSpan WriteGateTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Movimiento del temporal a la ruta viva, con punto de inyeccion para las
    /// pruebas del item 646. En produccion es nulo y la puerta hace
    /// <see cref="File.Move(string, string)"/>.
    ///
    /// Existe porque las dos vueltas atras de <see cref="Swap"/> solo corren
    /// cuando ese movimiento falla y ese fallo no se puede provocar desde
    /// afuera: un handle sobre la ruta viva bloquea antes el renombre que aparta
    /// el anterior, y con permiso de borrado el nombre queda libre y el
    /// movimiento entra igual. Un directorio en la ruta viva hace que
    /// <see cref="File.Exists(string)"/> devuelva <c>false</c> y se tome el
    /// camino sin vuelta atras. Medido, ver analisis/cambios/646-vuelta-atras.md.
    ///
    /// El valor es por hilo para que una prueba que lo reemplaza no alcance a
    /// otra que corre en paralelo, y se repone en el mismo metodo que lo usa.
    /// </summary>
    [ThreadStatic]
    internal static Action<string, string>? TempMoveHook;

    /// <summary>
    /// Reemplazo atomico del temporal por la ruta viva, con el anterior al
    /// respaldo: el otro punto de inyeccion del item 646. En produccion es nulo
    /// y la puerta hace <see cref="File.Replace(string, string, string)"/>.
    ///
    /// Una prueba lo usa para lanzar <see cref="PlatformNotSupportedException"/>,
    /// que es lo unico que elige el camino sin reemplazo atomico: en Windows
    /// <see cref="File.Replace(string, string, string)"/> nunca lanza eso, asi
    /// que la vuelta atras de ese camino no tiene otra puerta de entrada.
    /// </summary>
    [ThreadStatic]
    internal static Action<string, string, string>? AtomicReplaceHook;

    /// <summary>
    /// Aviso de que el temporal esta completo y forzado a disco, justo antes de
    /// cualquier paso destructivo (item 708). En produccion es nulo.
    ///
    /// Existe para medir el orden sin cortar la energia: en el instante en que
    /// corre, el temporal ya tiene el contenido entero y el archivo vivo todavia
    /// no se toco. Si una refactorizacion moviera el referencia despues del
    /// intercambio, la prueba que lo usa deja de ver el temporal completo y cae.
    /// La durabilidad de esa escritura frente a un corte de energia no se puede
    /// observar desde el proceso; lo que se fija aca es el orden.
    /// </summary>
    [ThreadStatic]
    internal static Action<string>? FlushCompletedHook;

    /// <summary>
    /// Aviso de que el archivo vivo quedo verificado y la puerta esta a punto de
    /// devolver exito (item 724). En produccion es nulo.
    ///
    /// Existe para medir la ventana entre la lectura de vuelta y el retorno, que
    /// es la que el C21-R abrio con un truncador externo
    /// (<c>exito_sin_los_bytes=3</c> de 4 guardados exitosos). En el instante en
    /// que corre, la puerta ya comprobo los bytes y todavia no retorno; la
    /// prueba intenta escribir el archivo desde ahi y el handle que sostiene la
    /// puerta tiene que negarlo. Igual que los otros ganchos, es por hilo.
    /// </summary>
    [ThreadStatic]
    internal static Action<string>? LiveVerifiedHook;

    /// <summary>
    /// Aviso al jugador de una carga que tuvo que usar el respaldo. Existe en la
    /// puerta para que el texto sea uno solo y no lo componga cada llamador.
    /// </summary>
    /// <param name="path">Ruta del archivo vivo que no se pudo leer.</param>
    public static string BackupNotice(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        string name = Path.GetFileName(path);
        return $"Se cargo {name}{BackupSuffix} porque {name} no se pudo leer; "
               + $"el archivo danado se aparta como {name}{DamagedSuffix} al guardar.";
    }

    /// <summary>
    /// Lee el archivo del jugador en <paramref name="path"/> y lo entrega ya
    /// validado por <paramref name="parse"/> (item 626).
    ///
    /// La regla es conservadora y asimetrica a proposito:
    ///
    /// 1. Si el archivo vivo existe y <paramref name="parse"/> lo acepta, se
    ///    devuelve ese. El respaldo no se abre ni se toca: un <c>.bak</c> viejo
    ///    y sano no puede ganarle al archivo bueno por ser viejo.
    /// 2. Si el archivo vivo existe y <paramref name="parse"/> lo rechaza, se
    ///    intenta <c>nombre.json.bak</c> con el mismo validador. Solo se acepta
    ///    si pasa esa misma validacion.
    /// 3. La recuperacion no toca el archivo vivo al leer: el arranque lee
    ///    <c>partida.json</c> tres veces seguidas (mundo, tutoriales y naves) y
    ///    la segunda no puede encontrar la ruta vacia. El archivo que fallo se
    ///    aparta como <c>nombre.json.danado</c> en el guardado siguiente, y
    ///    nunca se borra (item 629). El respaldo que rescato tampoco se borra ni
    ///    se pisa: se copia a <c>nombre.json.bak.1</c> (item 724), una
    ///    generacion que la rotacion no toca.
    /// 4. Si el respaldo no existe, no se puede leer o tampoco valida, sale el
    ///    error del archivo vivo. El respaldo no tapa la causa.
    /// 5. Si el archivo vivo no existe, no hay recuperacion: la ausencia no es
    ///    corrupcion y borrar una partida no puede resucitar la anterior.
    /// </summary>
    /// <typeparam name="T">Valor ya validado que devuelve el lector.</typeparam>
    /// <param name="path">Ruta del archivo vivo.</param>
    /// <param name="parse">Lector que valida el texto y lanza si no sirve.</param>
    /// <param name="fromBackup">
    /// <c>true</c> cuando el valor salio del respaldo y el archivo vivo quedo
    /// intacto. El llamador lo usa para avisar al jugador.
    /// </param>
    /// <exception cref="System.IO.IOException">No se pudo leer el archivo vivo.</exception>
    public static T Read<T>(string path, Func<string, T> parse, out bool fromBackup)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(parse);
        var result = ProgressTransaction.Run(path, () =>
        {
            T value = ReadCore(path, parse, out bool recovered);
            return (value, recovered);
        });
        fromBackup = result.recovered;
        return result.value;
    }

    // Una ranura puede rotar en segundo plano. La lectura validada actualiza
    // LastGood/cuarentena, por lo que no debe registrar la generación antigua
    // después de que ya se publicó otra. La interacción no espera al escritor.
    internal static T ReadFlightArchive<T>(string path, Func<string, T> parse, out bool fromBackup)
    {
        ArgumentNullException.ThrowIfNull(path);
        string target = Path.GetFullPath(path);
        Mutex gate = TryEnterWriteGate(target, TimeSpan.Zero) ?? throw new FlightArchiveBusyException();
        try { return ReadCore(target, parse, out fromBackup); }
        finally { ReleaseWriteGate(gate); }
    }

    /// <summary>Consulta la existencia después de recuperar una compra pendiente.</summary>
    public static bool Exists(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return ProgressTransaction.Run(path, () => File.Exists(path));
    }

    private static T ReadCore<T>(string path, Func<string, T> parse, out bool fromBackup)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(parse);

        string target = Path.GetFullPath(path);

        fromBackup = false;

        // Sin archivo vivo no se intenta nada: que el lector de turno vea la
        // ausencia con la excepcion de siempre. Un vivo por encima del limite
        // tampoco se intenta: sale el rechazo, que nombra el tamano y el tope.
        string text = ReadAllTextLimited(target);

        try
        {
            T value = parse(text);

            // El mismo texto puede pasar un validador y no otro: los tutoriales
            // abren un archivo que el vuelo rechaza. Por eso esta lectura no
            // desarma la cuarentena de la ruta; la desarma el guardado. Lo que
            // si deja es la constancia de que el archivo vivo es este texto
            // (item 708): si despues cambia por fuera, no puede ir al respaldo.
            LastGood[target] = text;
            return value;
        }
        catch (Exception liveError) when (!IsFatal(liveError))
        {
            string? backupText = TryReadAllText(target + BackupSuffix);

            if (backupText is null)
            {
                // Sin respaldo, el error del archivo vivo sale tal cual.
                throw;
            }

            if (!TryParse(parse, backupText, out T recovered))
            {
                // El respaldo tampoco sirve: se informa la causa del vivo.
                ExceptionDispatchInfo.Capture(liveError).Throw();
            }

            // Item 629: el vivo no vale y su valor sale del respaldo. La marca
            // hace que el proximo guardado de esta ruta lo aparte en lugar de
            // empujarlo al respaldo, que es la unica copia sana que queda.
            //
            // Item 724: esa copia sana tampoco puede rotar. El respaldo siguiente
            // ya es otra version, y el guardado posterior se la llevaba: la copia
            // que rescato al jugador se conserva aparte, en una generacion que
            // ningun guardado pisa.
            BrokenLive[target] = 0;
            PreserveRescuedCopy(target, backupText);

            fromBackup = true;
            return recovered;
        }
    }

    /// <summary>
    /// Escribe <paramref name="content"/> en <paramref name="path"/> sin pasar
    /// nunca por el archivo vivo y dejando el anterior en
    /// <see cref="BackupSuffix"/>.
    ///
    /// Si la ultima lectura de esa ruta solo pudo entregar el respaldo, el
    /// archivo escrito en su lugar no vale como version anterior: se aparta en
    /// <see cref="DamagedSuffix"/> y el respaldo sano no se toca (item 629). Lo
    /// mismo vale si el archivo vivo dejo de ser el texto que la puerta entrego
    /// (item 708): un archivo que cambio por fuera no es una version anterior.
    ///
    /// La escritura entera se hace con el cerrojo de la ruta tomado, asi que dos
    /// instancias que guardan el mismo archivo se turnan en vez de competir por
    /// el temporal compartido. Desde el item 724 el archivo vivo se abre una sola
    /// vez y el handle se sostiene mientras dura la rotacion: lo que llega al
    /// respaldo es lo que se valido, no lo que haya en la ruta en ese instante.
    /// </summary>
    /// <exception cref="System.IO.IOException">No se pudo escribir o intercambiar.</exception>
    /// <exception cref="UnauthorizedAccessException">El archivo o la carpeta lo impiden.</exception>
    public static void Write(string path, string content)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(content);
        ProgressTransaction.Run(path, () =>
        {
            WriteCore(path, content);
            return true;
        });
    }

    internal static void WriteCore(string path, string content, long maxBytes = MaxFileBytes)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(content);

        // El límite de lectura también se aplica antes de sustituir un
        // archivo válido por otro que esta compilación no podría reabrir.
        long size = Encoding.UTF8.GetByteCount(content);
        if (size > maxBytes)
            throw new PlayerFileTooLargeException(path, size, maxBytes);

        string target = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(target) ?? ".";
        Directory.CreateDirectory(directory);

        // Desde aca, ninguna otra instancia escribe esta ruta. El cerrojo se
        // toma antes de tocar el temporal: el temporal es uno solo por ruta y
        // compartirlo es justo lo que hacia fallar a una de las dos instancias.
        Mutex gate = EnterWriteGate(target);
        LiveFile live = LiveFile.Missing;
        LiveFile? published = null;

        try
        {
            // Item 724: el vivo se abre UNA vez y el handle se sostiene hasta que
            // la rotacion termina. `FileShare.Read` niega la escritura ajena
            // durante toda la ventana que el 708 dejaba abierta entre
            // `ChangedOutsideTheGate` y `File.Replace`; `FileShare.Delete` deja
            // que la puerta misma lo renombre.
            live = LiveFile.Open(target);

            // Se consulta antes de escribir: si el guardado falla, la marca queda
            // y el proximo intento vuelve a apartar el archivo danado. Tambien se
            // aparta el vivo que ya no es el que la puerta dejo (item 708).
            string? known = LastGood.TryGetValue(target, out string? delivered) ? delivered : null;
            bool apartarDanado = BrokenLive.ContainsKey(target) || live.ChangedOutside(known);

            // El temporal vive en el mismo directorio a proposito: un reemplazo entre
            // volumenes no es atomico y el sistema lo rechaza.
            string temp = target + TempSuffix;

            try
            {
                WriteThrough(temp, content);

                // Item 708: el temporal tiene que estar entero antes de moverlo.
                // Un temporal corto nunca llega a la ruta viva.
                EnsureTempComplete(temp, content);

                // Punto de medida del orden: completo y la referencia, vivo intacto.
                FlushCompletedHook?.Invoke(temp);
                // Una alteración posterior a la escritura, incluso de igual
                // longitud, no puede llegar a la ruta viva ni al respaldo.
                EnsureTempComplete(temp, content);

                // `live` sigue abierto: lo que el reemplazo mueve al respaldo es
                // exactamente el contenido que se valido, no el que haya en la
                // ruta en este instante (item 724).
                // El respaldo ordinario puede rotar, pero una versión futura
                // no puede desaparecer ni siquiera en el segundo guardado.
                if (SchemaVersion(content) is int version)
                {
                    PreserveFutureVersion(target, target, version);
                    PreserveFutureVersion(target + BackupSuffix, target, version);
                }

                Swap(temp, target, apartarDanado);

                // Item 710: el guardado solo puede devolver exito si el archivo
                // vivo quedo con estos bytes. Sin esta comprobacion el llamador
                // publicaba «guardado» sobre un archivo que no estaba.
                //
                // Item 724: la verificacion deja el handle abierto y la puerta lo
                // sostiene hasta retornar, asi que un escritor ajeno no puede
                // cambiar el archivo entre la lectura de vuelta y el exito.
                published = EnsureLiveComplete(target, content, maxBytes);

                // Ventana entre la verificacion y el retorno (item 724).
                LiveVerifiedHook?.Invoke(target);

                // La cuarentena se consume con el guardado que la uso: el siguiente
                // vuelve a rotar el respaldo como cualquier otro.
                BrokenLive.TryRemove(target, out _);

                // El archivo vivo es ahora este texto: el proximo guardado puede
                // volver a moverlo al respaldo sin dudar (item 708).
                LastGood[target] = content;
            }
            catch
            {
                Discard(temp);
                throw;
            }
        }
        finally
        {
            published?.Dispose();
            live.Dispose();
            ReleaseWriteGate(gate);
        }
    }

    /// <summary>
    /// Toma el cerrojo de escritura de la ruta destino (item 708). El nombre sale
    /// de la identidad del archivo y no del texto de la ruta (item 724), asi que
    /// dos procesos que guardan el mismo archivo piden el mismo cerrojo aunque
    /// lleguen por nombres distintos; sin prefijo de espacio de nombres, Windows
    /// lo deja en el ambito de la sesion, que es donde viven las dos ventanas del
    /// juego.
    ///
    /// Un cerrojo abandonado no es un fallo: la instancia anterior murio a mitad
    /// del guardado y el sistema lo libera. El archivo lo protegen el temporal y
    /// el intercambio atomico; el cerrojo solo evita que dos instancias compitan
    /// por ellos.
    /// </summary>
    private static Mutex EnterWriteGate(string target)
        => TryEnterWriteGate(target, WriteGateTimeout) ?? throw new IOException(
            $"Otra instancia no termino de guardar {Path.GetFileName(target)} "
            + $"en {WriteGateTimeout.TotalSeconds:0} s.");

    private static Mutex? TryEnterWriteGate(string target, TimeSpan wait)
    {
        string key = WriteLockKey(target);
        Mutex gate = WriteGates.GetOrAdd(
            key,
            static canonical => new Mutex(initiallyOwned: false, LockName(canonical)));
        try { return gate.WaitOne(wait) ? gate : null; }
        catch (AbandonedMutexException) { return gate; }
    }

    /// <summary>Libera el cerrojo de escritura de la ruta destino (item 708).</summary>
    private static void ReleaseWriteGate(Mutex gate)
    {
        try
        {
            gate.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // El hilo ya no lo tenia: no hay nada que liberar y el guardado
            // tampoco fallo por esto.
        }
    }

    /// <summary>
    /// Nombre del cerrojo de una ruta. La clave sale de <see cref="WriteLockKey"/>
    /// —la identidad del archivo, no el texto de la ruta— y se resume con SHA-256
    /// porque un nombre de mutex tiene tope de longitud y la ruta puede tener
    /// cualquier cosa.
    /// </summary>
    internal static string WriteLockName(string path) => LockName(WriteLockKey(path));

    /// <summary>Resume una clave canonica en un nombre de mutex.</summary>
    private static string LockName(string key)
    {
        byte[] digest = System.Security.Cryptography.SHA256.HashData(
            Encoding.UTF8.GetBytes(key.ToUpperInvariant()));

        return "Ors.PlayerFile." + Convert.ToHexString(digest)[..32];
    }

    /// <summary>
    /// Clave canonica de una ruta: la identidad fisica del archivo, no el texto
    /// con el que se lo nombra (item 724).
    ///
    /// <see cref="Path.GetFullPath"/> no resuelve junctions ni enlaces, y el
    /// C21-R midio dos cerrojos distintos para el mismo archivo con un junction
    /// (<c>mismo_cerrojo=False</c>). La resolucion recorre los directorios hasta
    /// el primero que no es un enlace y vuelve armando la ruta real; el nombre
    /// final queda en mayusculas porque Windows no distingue.
    ///
    /// Limite declarado: un enlace duro o un nombre corto 8.3 del mismo archivo
    /// no se resuelven por aca; el caso medido era el junction.
    /// </summary>
    private static string WriteLockKey(string target)
    {
        string full = Path.GetFullPath(target);

        try
        {
            if (new FileInfo(full).LinkTarget is not null
                && File.ResolveLinkTarget(full, returnFinalTarget: true) is { } linked)
            {
                full = linked.FullName;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        string directory = Path.GetDirectoryName(full) ?? ".";
        return Path.Combine(RealDirectory(directory), Path.GetFileName(full));
    }

    /// <summary>
    /// Devuelve el directorio real de <paramref name="directory"/>: si la ruta
    /// pasa por un junction o un enlace, la del destino. Sube hasta el primer
    /// tramo que no es un enlace y vuelve armando la ruta con los nombres ya
    /// resueltos.
    /// </summary>
    private static string RealDirectory(string directory)
    {
        try
        {
            var info = new DirectoryInfo(directory);
            if (!info.Exists)
            {
                return directory;
            }

            if (info.ResolveLinkTarget(returnFinalTarget: true) is { } target)
            {
                return target.FullName;
            }
        }
        catch (IOException)
        {
            return directory;
        }
        catch (UnauthorizedAccessException)
        {
            return directory;
        }

        string? parent = Path.GetDirectoryName(directory);
        if (parent is null || string.Equals(parent, directory, StringComparison.Ordinal))
        {
            return directory;
        }

        return Path.Combine(RealDirectory(parent), Path.GetFileName(directory));
    }

    /// <summary>
    /// Comprueba que el temporal tenga exactamente los bytes del contenido
    /// (item 708). La escritura ya se forzo a disco; si el archivo quedo corto
    /// (disco lleno que no aviso, sistema de archivos que trunco) no se publica
    /// medio archivo en la ruta viva.
    /// </summary>
    private static void EnsureTempComplete(string temp, string content)
    {
        byte[] expected = Encoding.UTF8.GetBytes(content);
        using var stream = new FileStream(temp, FileMode.Open, FileAccess.Read, FileShare.Read);
        long written = stream.Length;
        if (written != expected.Length)
            throw new IOException(
                $"El temporal de {Path.GetFileName(temp)} quedo con {written} bytes "
                + $"y se esperaban {expected.Length}; no se publica.");

        byte[] actual = new byte[expected.Length];
        stream.ReadExactly(actual);
        if (!actual.AsSpan().SequenceEqual(expected))
            throw new IOException($"El temporal de {Path.GetFileName(temp)} no coincide con los bytes esperados; no se publica.");
    }

    /// <summary>
    /// El archivo vivo abierto una sola vez durante un guardado (item 724).
    ///
    /// El handle pide <see cref="FileShare.Read"/> y <see cref="FileShare.Delete"/>:
    /// niega la escritura de cualquier otro proceso —que es la ventana del C21-R
    /// entre la comprobacion y la rotacion— y a la vez permite que la propia
    /// puerta renombre el archivo a respaldo o a danado.
    ///
    /// <see cref="Text"/> es lo que se leyo de ese mismo handle, no de la ruta:
    /// es <c>null</c> cuando el archivo no existe o no se pudo leer (por ejemplo,
    /// supera <see cref="MaxFileBytes"/>), y en ese caso la puerta lo trata como
    /// cambiado.
    /// </summary>
    private sealed class LiveFile : IDisposable
    {
        private readonly FileStream? _stream;

        private LiveFile(FileStream? stream, string? text)
        {
            _stream = stream;
            Text = text;
        }

        /// <summary>Arma el resultado de una verificacion con el handle abierto.</summary>
        public static LiveFile Verified(FileStream stream, string text) => new(stream, text);

        /// <summary>Sin archivo vivo: ni handle ni texto.</summary>
        public static LiveFile Missing { get; } = new(null, null);

        /// <summary>Texto leido del handle, o <c>null</c> si no se pudo leer.</summary>
        public string? Text { get; }

        /// <summary>
        /// Abre el archivo vivo negando la escritura ajena. Un archivo ausente o
        /// que no se puede abrir no es un fallo de la puerta: devuelve un
        /// <see cref="LiveFile"/> sin texto, que el guardado trata como cambiado.
        /// </summary>
        public static LiveFile Open(string target)
        {
            FileStream stream;

            try
            {
                stream = new FileStream(
                    target,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read | FileShare.Delete,
                    bufferSize: 4096);
            }
            catch (IOException)
            {
                return Missing;
            }
            catch (UnauthorizedAccessException)
            {
                return Missing;
            }

            try
            {
                return new LiveFile(stream, ReadDecoded(stream, target));
            }
            catch (IOException)
            {
                return new LiveFile(stream, null);
            }
            catch (UnauthorizedAccessException)
            {
                return new LiveFile(stream, null);
            }
        }

        /// <summary>
        /// Indica si el archivo vivo dejo de ser el texto que la puerta entrego
        /// (item 708). Sin constancia previa no hay veredicto: el guardado rota
        /// como siempre, porque la puerta no puede afirmar que el contenido sea
        /// otro. Un archivo que no se puede leer tampoco se puede defender: se
        /// trata como cambiado y se aparta, que es la accion que no destruye el
        /// respaldo.
        /// </summary>
        public bool ChangedOutside(string? known)
            => known is not null
               && (Text is null || !string.Equals(Text, known, StringComparison.Ordinal));

        public void Dispose() => _stream?.Dispose();
    }

    /// <summary>
    /// Escribe el temporal completo y lo fuerza a disco. Se usa UTF-8 sin marca
    /// de orden, que es lo que dejaba <c>File.WriteAllText</c>: el archivo no
    /// cambia de bytes por pasar por esta puerta.
    /// </summary>
    private static void WriteThrough(string temp, string content)
    {
        using var stream = new FileStream(
            temp,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 4096,
            FileOptions.WriteThrough);
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        writer.Write(content);
        writer.Flush();
        stream.Flush(flushToDisk: true);
    }

    // La versión de una flota vive en sus naves, no en la raíz histórica
    // del sobre. Se toma la mayor para no perder una nave de versión futura.
    private static int? SchemaVersion(string text)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind != System.Text.Json.JsonValueKind.Object) return null;
            if (root.TryGetProperty("Vessels", out var vessels)
                && vessels.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                int? version = null;
                foreach (var vessel in vessels.EnumerateArray())
                {
                    if (ReadVersion(vessel) is int number)
                        version = version is int previous ? Math.Max(previous, number) : number;
                }
                return version;
            }
            return ReadVersion(root);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private static int? ReadVersion(System.Text.Json.JsonElement element)
        => element.ValueKind == System.Text.Json.JsonValueKind.Object
            && element.TryGetProperty("Version", out var value)
            && value.ValueKind == System.Text.Json.JsonValueKind.Number
            && value.TryGetInt32(out int version) && version > 0 ? version : null;

    // Copia inmutable identificada por SHA-256. No reserializa el archivo:
    // conserva campos desconocidos, codificación y cualquier espacio original.
    // Si la copia no se puede acreditar, se cancela la rotación.
    private static void PreserveFutureVersion(string source, string target, int currentVersion)
    {
        if (!File.Exists(source)) return;
        byte[] bytes;
        string text;
        using (var input = new FileStream(source, FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete))
        {
            if (input.Length > MaxFileBytes)
                throw new PlayerFileTooLargeException(source, input.Length, MaxFileBytes);
            bytes = new byte[(int)input.Length];
            input.ReadExactly(bytes);
            using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true);
            text = reader.ReadToEnd();
        }

        if (SchemaVersion(text) is not int version || version <= currentVersion) return;
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        string archive = target + ".future-" + hash;
        if (Directory.Exists(archive))
            throw new IOException("No se puede conservar la versión futura: el destino es una carpeta.");
        if (File.Exists(archive))
        {
            if (new FileInfo(archive).Length != bytes.Length
                || !File.ReadAllBytes(archive).AsSpan().SequenceEqual(bytes))
                throw new IOException("La copia de versión futura no coincide; no se sobrescribe.");
            return;
        }

        string temp = archive + "." + Guid.NewGuid().ToString("N") + TempSuffix;
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.WriteThrough))
            {
                output.Write(bytes);
                output.Flush(flushToDisk: true);
            }
            if (!File.ReadAllBytes(temp).AsSpan().SequenceEqual(bytes))
                throw new IOException("La copia de versión futura quedó incompleta.");
            File.Move(temp, archive);
        }
        finally
        {
            Discard(temp);
        }
    }

    /// <summary>
    /// Pone el temporal en la ruta viva. Con archivo anterior usa reemplazo
    /// atomico; sin archivo anterior el renombre alcanza porque no hay nada que
    /// perder.
    ///
    /// <paramref name="apartarDanado"/> cambia el primer caso: el anterior no se
    /// guarda como respaldo, que ya es la copia buena que se acaba de cargar,
    /// sino que se aparta como archivo danado. Si el temporal no llega a su
    /// lugar, el danado vuelve a la ruta viva y la excepcion sale: el estado
    /// queda como estaba antes del intento.
    ///
    /// Quien llama sostiene el handle del archivo vivo (item 724) durante toda
    /// esta operacion: el renombre que hace cada rama —al respaldo, al danado—
    /// mueve ese mismo archivo, que nadie mas puede cambiar mientras dura.
    /// </summary>
    private static void Swap(string temp, string target, bool apartarDanado)
    {
        if (!File.Exists(target))
        {
            MoveTempToLive(temp, target);
            return;
        }

        if (apartarDanado)
        {
            File.Move(target, target + DamagedSuffix, overwrite: true);

            try
            {
                MoveTempToLive(temp, target);
            }
            catch
            {
                // Se restituye el danado: la ruta viva vuelve a tener el
                // contenido que tenia antes del intento y nada se perdio.
                File.Move(target + DamagedSuffix, target, overwrite: true);
                throw;
            }

            return;
        }

        try
        {
            ReplaceAtomically(temp, target, target + BackupSuffix);
        }
        catch (PlatformNotSupportedException)
        {
            // Sin reemplazo atomico: primero se aparta el anterior al respaldo y
            // despues el temporal toma su lugar. Hay una ventana en la que la
            // ruta viva no existe, pero el contenido anterior ya esta a salvo en
            // el respaldo y el nuevo nunca se escribe a medias, asi que ninguna
            // de las dos versiones puede quedar corrupta.
            File.Move(target, target + BackupSuffix, overwrite: true);

            try
            {
                MoveTempToLive(temp, target);
            }
            catch
            {
                // Se restituye el anterior: la ruta viva vuelve a tener el
                // contenido que tenia antes del intento.
                File.Move(target + BackupSuffix, target, overwrite: true);
                throw;
            }
        }
    }

    /// <summary>
    /// Pone el temporal en la ruta viva. Sin inyeccion es
    /// <see cref="File.Move(string, string)"/>: la ruta viva no existia o se
    /// acaba de apartar, asi que no hay nada que pisar.
    /// </summary>
    private static void MoveTempToLive(string temp, string target)
    {
        Action<string, string>? hook = TempMoveHook;
        if (hook is null)
        {
            File.Move(temp, target);
            return;
        }

        hook(temp, target);
    }

    /// <summary>
    /// Intercambia el temporal con la ruta viva y deja el anterior en
    /// <paramref name="backup"/>. Sin inyeccion es
    /// <see cref="File.Replace(string, string, string)"/> con
    /// <c>ignoreMetadataErrors</c>, que es lo que ofrece el sistema en este
    /// volumen.
    /// </summary>
    private static void ReplaceAtomically(string temp, string target, string backup)
    {
        Action<string, string, string>? hook = AtomicReplaceHook;
        if (hook is null)
        {
            File.Replace(temp, target, backup, ignoreMetadataErrors: true);
            return;
        }

        hook(temp, target, backup);
    }

    /// <summary>
    /// Comprueba que el archivo vivo quedo con el contenido que la puerta acaba
    /// de escribir (item 710, 707-P3).
    ///
    /// El temporal se verifica completo antes de moverlo, pero eso no dice nada
    /// del archivo vivo: el movimiento o el reemplazo pueden salir sin error y
    /// dejar la ruta sin el contenido (una carpeta redirigida que acepta el
    /// intercambio y no publica los bytes, una herramienta que se lleva el
    /// nombre despues del renombre). Hasta el 710 esa diferencia no se miraba y
    /// la escritura devolvia exito: el jugador veia «Partida guardada en ...» y
    /// el archivo no estaba. El rojo del C21-B lo midio con dos instancias: en 6
    /// de 20 rondas las dos reportaron exito.
    ///
    /// Se lee de vuelta en el mismo texto que se escribio (UTF-8 sin marca, que
    /// es lo que deja <see cref="WriteThrough"/>) y con el cerrojo de la ruta
    /// todavia tomado, asi que ninguna otra instancia de la puerta puede cambiar
    /// el archivo entre el intercambio y la comprobacion.
    ///
    /// Item 724: la lectura se hace por un handle que niega la escritura ajena y
    /// vuelve abierto. Quien llama lo sostiene hasta retornar, de modo que el
    /// exito que informa la puerta es el estado del archivo en ese instante.
    /// Antes de esta regla un truncador externo dejaba el archivo sin los bytes
    /// despues de la verificacion y el guardado informaba exito
    /// (<c>exito_sin_los_bytes=3</c> de 4 en el C21-R).
    ///
    /// Si el vivo no es ese texto, la ruta queda marcada como danada: el guardado
    /// siguiente la aparta como <c>nombre.json.danado</c> en vez de empujarla al
    /// respaldo, que puede ser la ultima copia sana. La excepcion es lo que
    /// impide que el llamador publique un guardado que no ocurrio.
    /// </summary>
    /// <exception cref="System.IO.IOException">
    /// El archivo vivo no existe o no tiene el contenido escrito.
    /// </exception>
    private static LiveFile EnsureLiveComplete(string target, string content, long maxBytes)
    {
        FileStream stream;

        try
        {
            // El mismo permiso que el handle de la validacion: niega la escritura
            // ajena y deja que la puerta misma renombre el archivo (item 724).
            stream = new FileStream(
                target,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                bufferSize: 4096);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            BrokenLive[target] = 0;

            throw new IOException(
                $"{Path.GetFileName(target)} no quedo escrito: "
                + "el archivo no existe despues del intercambio.",
                error);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            BrokenLive[target] = 0;

            throw new IOException(
                $"{Path.GetFileName(target)} no quedo escrito: "
                + $"no se pudo leer de vuelta ({error.Message}).",
                error);
        }

        string live;

        try
        {
            live = ReadDecoded(stream, target, maxBytes);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            stream.Dispose();
            BrokenLive[target] = 0;

            throw new IOException(
                $"{Path.GetFileName(target)} no quedo escrito: "
                + $"no se pudo leer de vuelta ({error.Message}).",
                error);
        }

        if (string.Equals(live, content, StringComparison.Ordinal))
        {
            // El handle vuelve abierto: quien llama lo sostiene hasta retornar, de
            // modo que nadie puede cambiar el archivo entre la verificacion y el
            // exito informado (item 724).
            return LiveFile.Verified(stream, live);
        }

        stream.Dispose();
        BrokenLive[target] = 0;

        throw new IOException(
            $"{Path.GetFileName(target)} no quedo escrito: el archivo vivo tiene "
            + $"{Encoding.UTF8.GetByteCount(live)} bytes y se escribieron "
            + $"{Encoding.UTF8.GetByteCount(content)}.");
    }

    /// <summary>Descarta el temporal de un intento fallido sin tapar el error original.</summary>
    private static void Discard(string temp)
    {
        try
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>
    /// Valida <paramref name="text"/> con el lector de turno sin dejar salir su
    /// excepcion: la recuperacion necesita saber si el respaldo sirve o no.
    /// </summary>
    private static bool TryParse<T>(Func<string, T> parse, string text, out T value)
    {
        try
        {
            value = parse(text);
            return true;
        }
        catch (Exception error) when (!IsFatal(error))
        {
            value = default!;
            return false;
        }
    }

    /// <summary>
    /// Lee el respaldo si existe. Un respaldo ausente o ilegible no es un error
    /// propio: deja que salga el del archivo vivo, que es la causa real.
    ///
    /// El respaldo respeta el mismo limite que el archivo vivo (item 713): uno
    /// por encima del tope se trata como ausente, para que el limite del vivo no
    /// se pueda esquivar por la puerta de atras cargando un respaldo gigante.
    /// </summary>
    private static string? TryReadAllText(string path)
    {
        try
        {
            return File.Exists(path) ? ReadAllTextLimited(path) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Guarda la copia que rescato al jugador en <c>nombre.json.bak.1</c>
    /// (item 724). El respaldo rota con cada guardado; esta generacion no, porque
    /// es el unico artefacto que puede devolverle la partida que la recuperacion
    /// entrego cuando el respaldo siguiente ya es otra version.
    ///
    /// No puede hacer fallar la recuperacion: si no se puede escribir —un
    /// directorio con ese nombre, un permiso denegado— la lectura sigue siendo
    /// valida y el respaldo intacto. Solo se pisa cuando otra recuperacion trae
    /// otra copia: la ultima que rescato al jugador es la que importa.
    /// </summary>
    private static void PreserveRescuedCopy(string target, string rescuedText)
    {
        string rescued = target + RescuedSuffix;
        string temp = rescued + TempSuffix;

        try
        {
            if (File.Exists(rescued)
                && string.Equals(TryReadAllText(rescued), rescuedText, StringComparison.Ordinal))
            {
                return;
            }

            WriteThrough(temp, rescuedText);
            EnsureTempComplete(temp, rescuedText);
            File.Move(temp, rescued, overwrite: true);
        }
        catch (IOException)
        {
            Discard(temp);
        }
        catch (UnauthorizedAccessException)
        {
            Discard(temp);
        }
    }

    /// <summary>
    /// Lee el texto entero de un archivo del jugador sin pasar de
    /// <see cref="MaxFileBytes"/> (item 713).
    ///
    /// La longitud se mira sobre el handle ya abierto, no con una consulta
    /// aparte: asi no queda una ventana entre medir y leer en la que el archivo
    /// pueda crecer, y el archivo que supera el tope no llega a cargarse en
    /// memoria. La decodificacion es la misma de <see cref="File.ReadAllText(string)"/>
    /// —UTF-8 con deteccion de marca de orden— para que el limite no cambie los
    /// bytes que ven los lectores.
    /// </summary>
    /// <exception cref="PlayerFileTooLargeException">
    /// El archivo supera <see cref="MaxFileBytes"/>; no se lee.
    /// </exception>
    private static string ReadAllTextLimited(string path)
    {
        using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096);

        return ReadDecoded(stream, path);
    }

    /// <summary>
    /// Lee el texto entero de un handle ya abierto sobre un archivo del jugador,
    /// sin pasar de <see cref="MaxFileBytes"/> (items 713 y 724). La longitud se
    /// mira sobre el mismo handle que se lee, asi que no hay ventana entre medir
    /// y leer. El handle no se cierra: lo cierra quien lo abrio.
    /// </summary>
    /// <exception cref="PlayerFileTooLargeException">
    /// El archivo supera <see cref="MaxFileBytes"/>; no se lee.
    /// </exception>
    private static string ReadDecoded(FileStream stream, string path, long maxBytes = MaxFileBytes)
    {
        long size = stream.Length;
        if (size > maxBytes)
        {
            throw new PlayerFileTooLargeException(path, size, maxBytes);
        }

        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true);

        return reader.ReadToEnd();
    }

    /// <summary>
    /// Un fallo del proceso no es un archivo roto: no se recupera de un
    /// <see cref="OutOfMemoryException"/> ni de uno de pila.
    /// </summary>
    private static bool IsFatal(Exception error)
        => error is OutOfMemoryException or StackOverflowException or AccessViolationException;
}

/// <summary>
/// Un archivo del jugador supera <see cref="PlayerFile.MaxFileBytes"/> y la
/// puerta no lo carga (item 713).
///
/// Hereda de <see cref="System.IO.IOException"/> a proposito: los llamadores ya
/// tratan una lectura fallida como <c>IOException</c> y caen al mundo de fabrica
/// o al aviso de carga. Una excepcion de otra familia escaparia del arranque en
/// vez de informar el rechazo.
/// </summary>
public sealed class PlayerFileTooLargeException : System.IO.IOException
{
    /// <summary>
    /// Construye el error con el mensaje que ve el jugador: nombra el archivo, el
    /// tamano real y el limite, para que el rechazo no sea un «no se pudo leer»
    /// sin causa.
    /// </summary>
    /// <param name="path">Ruta del archivo rechazado.</param>
    /// <param name="actualBytes">Tamano real del archivo, en bytes.</param>
    /// <param name="limitBytes">Limite aplicado, en bytes.</param>
    public PlayerFileTooLargeException(string path, long actualBytes, long limitBytes)
        : base(
            $"{System.IO.Path.GetFileName(path)} ocupa {actualBytes} bytes "
            + $"y el limite por archivo del jugador es {limitBytes} bytes "
            + (limitBytes == PlayerFile.MaxFileBytes ? "(1 MiB); no se carga." : "no se carga."))
    {
        FilePath = path;
        ActualBytes = actualBytes;
        LimitBytes = limitBytes;
    }

    /// <summary>Ruta del archivo que supero el limite.</summary>
    public string FilePath { get; }

    /// <summary>Tamano real del archivo, en bytes.</summary>
    public long ActualBytes { get; }

    /// <summary>Limite que el archivo supero, en bytes.</summary>
    public long LimitBytes { get; }
}
