using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Verificacion de escena del hub de carrera, por bloque: el saldo, los tres
/// desafios y las seis mejoras tienen que salir de los archivos, y una partida
/// sin carrera no puede romper la pantalla.
///
/// La prueba escribe los tres archivos con cifras que la pantalla no genera por
/// su cuenta (saldo 4321, misiones 3, un desafio cumplido y una mejora
/// comprada), monta la escena por su misma puerta de lectura y compara lo que
/// se ve contra lo que el archivo dice.
///
/// Los archivos se siembran en una carpeta temporal propia de la prueba, no en
/// la del jugador: la pantalla lee esa misma ruta porque <see cref="GameFlow"/>
/// la recibe inyectada. Asi ni la siembra ni el borrado del caso "sin carrera"
/// tocan la carrera guardada, y un corte de la escena no la puede dejar a
/// medias (item 559).
/// </summary>
public static partial class SelfTest
{
    /// <summary>Saldo sembrado; distinto de los 1200 de una carrera nueva.</summary>
    private const int HubFunds = 4321;

    /// <summary>Misiones sembradas; distinto del cero de una carrera nueva.</summary>
    private const int HubMissions = 3;

    /// <summary>
    /// Archivo de carrera escrito por la prueba. La lista de piezas va vacia a
    /// proposito: el hub no muestra piezas y un archivo invalido distraeria de
    /// lo que se mide.
    /// </summary>
    private const string HubCareerJson =
        "{ \"Version\": 1, \"Funds\": 4321, \"UnlockedParts\": [], \"CompletedMissions\": 3 }";

    /// <summary>Una sola mejora comprada: la raiz de la primera rama.</summary>
    private const string HubUpgradesJson =
        "{ \"Version\": 1, \"PurchasedUpgrades\": [\"upgrade_rcs\"] }";

    /// <summary>El desafio de altura cumplido, con sus dos pasos en orden.</summary>
    private const string HubChallengesJson =
        "{ \"Version\": 1, \"Challenges\": [ { \"ChallengeId\": \"challenge_10km\", " +
        "\"CompletedSteps\": [\"step_5km\", \"step_10km\"], \"Completed\": true, \"Failed\": false } ] }";

    /// <summary>Margen minimo libre, igual que en las otras pantallas medidas.</summary>
    private const int HubRequiredMargin = 8;

    /// <summary>Carpeta temporal de la prueba; <c>null</c> fuera de <c>--hub-test</c>.</summary>
    private static string? _hubDataDir;

    /// <summary>
    /// Redirige los archivos del hub a una carpeta temporal propia. La escena la
    /// llama antes de montar la pantalla cuando corre con <c>--hub-test</c>.
    ///
    /// Sin esto la prueba siembra <c>carrera.json</c>, <c>mejoras.json</c> y
    /// <c>desafios.json</c> en la carpeta del jugador y los borra para medir el
    /// caso "sin carrera": si la escena muere entre las dos salidas (un tope de
    /// `verify.ps1`, un cierre a la fuerza) el `finally` no corre y la carrera
    /// queda sembrada o perdida (item 559). La carpeta del jugador solo se lee.
    /// </summary>
    internal static void PrepareHubTestDataDir()
    {
        _hubDataDir = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-hubtest-{System.Guid.NewGuid():N}");

        System.IO.Directory.CreateDirectory(_hubDataDir);
        GameFlow.UseUserDataDir(_hubDataDir);
    }

    /// <summary>Devuelve los archivos a la carpeta del jugador y borra la temporal.</summary>
    private static void ReleaseHubTestDataDir()
    {
        GameFlow.ResetUserDataDir();

        if (_hubDataDir is not null && System.IO.Directory.Exists(_hubDataDir))
        {
            System.IO.Directory.Delete(_hubDataDir, recursive: true);
        }

        _hubDataDir = null;
    }

    /// <summary>Corre la verificacion y devuelve el codigo de salida de la escena.</summary>
    internal static int RunHubTest(Hub hub)
    {
        // Los bloques de siempre comparan contra el castellano que el jugador ya
        // leia. Con el cuerpo ruteado por la tabla (item 727), el idioma del
        // archivo de preferencias decidiria el texto y la comparacion dejaria de
        // ser comparable: se fija el castellano y se restituye al cerrar.
        Language previousLanguage = Localization.Current;
        GD.Print($"HUBTEST idioma inicial={previousLanguage}");
        Localization.SetLanguage(Language.Spanish);

        string careerPath = GameFlow.CareerPath;
        string upgradePath = GameFlow.UpgradePath;
        string challengePath = GameFlow.ChallengePath;
        string[] paths = { careerPath, upgradePath, challengePath };

        bool[] existed = paths.Select(System.IO.File.Exists).ToArray();
        string?[] original = paths
            .Select((path, index) => existed[index] ? System.IO.File.ReadAllText(path) : null)
            .ToArray();

        // El veredicto se arma en una variable: un `return` dentro del `try` ya
        // tendria el valor calculado cuando corre el `finally`, y la
        // restauracion tambien puede fallar.
        bool passed = false;

        try
        {
            System.IO.File.WriteAllText(careerPath, HubCareerJson);
            System.IO.File.WriteAllText(upgradePath, HubUpgradesJson);
            System.IO.File.WriteAllText(challengePath, HubChallengesJson);

            string careerBefore = System.IO.File.ReadAllText(careerPath);
            string upgradesBefore = System.IO.File.ReadAllText(upgradePath);
            string challengesBefore = System.IO.File.ReadAllText(challengePath);

            hub.Reload();
            List<string> texts = TextsOf(hub);

            // 1. Cabecera: el saldo y las misiones se leen del archivo, no de
            //    una carrera nueva que la pantalla acabara de fabricar.
            bool fileHasFunds = System.IO.File.ReadAllText(careerPath)
                .Contains(HubFunds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    System.StringComparison.Ordinal);
            bool fundsShown = texts.Any(text => text.Contains(
                HubFunds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                System.StringComparison.Ordinal));
            bool missionsShown = texts.Any(text => text.Contains(
                $"Misiones completadas: {HubMissions}",
                System.StringComparison.Ordinal));
            bool fundsOk = fileHasFunds && fundsShown && missionsShown;

            // 2. Desafios: los tres del catalogo, el cumplido marcado y el
            //    activo elegido por el progreso guardado (el primero sin
            //    cumplir, que con el de altura cerrado es el de orbita).
            IReadOnlyList<Challenge> catalog = ChallengeCatalog.Create();
            Challenge heightChallenge = ChallengeCatalog.Require("challenge_10km");
            Challenge orbitChallenge = ChallengeCatalog.Require("challenge_orbit");
            Challenge returnChallenge = ChallengeCatalog.Require("challenge_return");

            bool namesShown = catalog.All(challenge =>
                texts.Any(text => text.StartsWith(challenge.Name + " ", System.StringComparison.Ordinal)));
            bool completedShown = texts.Any(text =>
                text.StartsWith(heightChallenge.Name + " ", System.StringComparison.Ordinal)
                && text.Contains("cumplido", System.StringComparison.Ordinal));
            bool pendingShown = texts.Any(text =>
                    text.StartsWith(orbitChallenge.Name + " ", System.StringComparison.Ordinal)
                    && text.Contains("pendiente", System.StringComparison.Ordinal))
                && texts.Any(text =>
                    text.StartsWith(returnChallenge.Name + " ", System.StringComparison.Ordinal)
                    && text.Contains("pendiente", System.StringComparison.Ordinal));
            bool activeShown = texts.Any(text =>
                text == $"Desafio activo: {orbitChallenge.Name}");
            bool challengesOk = namesShown && completedShown && pendingShown && activeShown;

            // 3. Mejoras: las seis con su precio, agrupadas bajo las tres raices
            //    del arbol (una por rama) y con la unica compra marcada.
            IReadOnlyList<CareerUpgrade> upgrades = UpgradeTree.All;
            CareerUpgrade rcs = UpgradeTree.Find("upgrade_rcs")!;
            CareerUpgrade thermal = UpgradeTree.Find("upgrade_thermal")!;

            bool namesAndPrices = upgrades.All(upgrade =>
                texts.Any(text => text.StartsWith(upgrade.Name + " ", System.StringComparison.Ordinal)
                                  && text.Contains($"{upgrade.Cost} creditos", System.StringComparison.Ordinal)));
            bool purchasedShown = texts.Any(text =>
                text.StartsWith(rcs.Name + " ", System.StringComparison.Ordinal)
                && text.EndsWith("comprada", System.StringComparison.Ordinal));
            bool notPurchasedShown = texts.Any(text =>
                text.StartsWith(thermal.Name + " ", System.StringComparison.Ordinal)
                && text.EndsWith("no comprada", System.StringComparison.Ordinal));

            // La rama sale del requisito, no de un campo nuevo: cada raiz reune
            // su segunda capa. La cuenta comprada se deriva del archivo
            // sembrado, que solo compro la raiz de la primera rama.
            var roots = upgrades.Where(upgrade => upgrade.Requires is null).ToArray();
            bool branchesShown = roots.Length == 3;

            foreach (CareerUpgrade root in roots)
            {
                var branch = upgrades.Where(upgrade => ReferenceEquals(HubRootOf(upgrade), root)).ToArray();
                int bought = branch.Count(upgrade =>
                    string.Equals(upgrade.Id, "upgrade_rcs", System.StringComparison.OrdinalIgnoreCase));
                string expected = $"Rama: {root.Name}   {bought} de {branch.Length}";
                branchesShown &= texts.Contains(expected);
            }

            bool globalShown = texts.Contains(
                $"Mejoras compradas: 1 de {upgrades.Count}");
            bool upgradesOk = namesAndPrices && purchasedShown && notPurchasedShown
                              && branchesShown && globalShown;

            // 4. Sin escritura: pintar la pantalla no puede tocar los archivos.
            bool untouched = System.IO.File.ReadAllText(careerPath) == careerBefore
                             && System.IO.File.ReadAllText(upgradePath) == upgradesBefore
                             && System.IO.File.ReadAllText(challengePath) == challengesBefore;

            // 4b. El cuerpo de la pantalla en los dos idiomas (item 727, fila X25
            //     de C23-B). La siembra sigue en disco: la seccion 5 la borra.
            bool bodyOk = ReportHubBody(hub);
            bool noticeOk = ReportHubNotice(hub);

            // 5. Una partida sin carrera no rompe la pantalla: se pintan los
            //    tres desafios y las seis mejoras, se avisa que no hay carrera y
            //    no se crea ningun archivo.
            foreach (string path in paths)
            {
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }

            bool noThrow = true;

            try
            {
                hub.Reload();
            }
            catch (System.Exception error)
            {
                noThrow = false;
                GD.Print($"HUBTEST excepcion sin carrera: {error.GetType().Name}: {error.Message}");
            }

            List<string> emptyTexts = TextsOf(hub);
            bool noCareerShown = emptyTexts.Any(text =>
                text.Contains("Sin carrera", System.StringComparison.Ordinal));
            bool stillLists = catalog.All(challenge =>
                    emptyTexts.Any(text => text.StartsWith(challenge.Name + " ", System.StringComparison.Ordinal)))
                && upgrades.All(upgrade =>
                    emptyTexts.Any(text => text.StartsWith(upgrade.Name + " ", System.StringComparison.Ordinal)));
            bool stillMissing = paths.All(path => !System.IO.File.Exists(path));
            bool missingOk = noThrow && noCareerShown && stillLists && stillMissing;

            // 5b. El aviso de "sin carrera" tambien sale de la tabla en los dos
            //     idiomas; la siembra ya no existe, asi que este es el estado que
            //     mide la rama.
            bool noCareerOk = ReportHubNoCareer(hub);

            // 6. Barra de acciones: los cuatro botones y reanudar deshabilitado
            //    cuando no hay partida guardada, igual que en el menu.
            Button[] buttons = hub.FindChildren("*", "Button", true, false).Cast<Button>().ToArray();
            bool actionsOk = new[] { "Construir", "Reanudar", "Ajustes", "Volver" }
                .All(label => buttons.Any(button => button.Text == label));
            Button? resume = buttons.FirstOrDefault(button => button.Text == "Reanudar");
            actionsOk &= resume is not null
                         && resume.Disabled == !System.IO.File.Exists(GameFlow.SavePath);

            // 7. Geometria: los cuatro bloques contra el viewport real, con el
            //    mismo margen minimo que las otras pantallas.
            Vector2 viewport = hub.GetViewport().GetVisibleRect().Size;

            Rect2 BlockRect(string name)
            {
                if (hub.FindChild(name, true, false) is not Control control)
                    return new Rect2(0, 0, float.MaxValue, float.MaxValue);
                // Las acciones viven en la cabecera. Mide el margen en el
                // marco del viewport, no respecto a su contenedor inmediato.
                Rect2 measured = OccupiedRect(control);
                return new Rect2(control.GetGlobalRect().Position, measured.Size);
            }

            Rect2 occupied = BlockRect("Header")
                .Merge(BlockRect("Challenges"))
                .Merge(BlockRect("Upgrades"))
                .Merge(BlockRect("Actions"));
            int margin = SmallestMargin(occupied, viewport);
            bool fits = InsideScreen(occupied, viewport) && margin >= HubRequiredMargin;

            // 7b. Los tres titulos en ingles (item 723, fila X25 de C23-B): con
            //     el idioma en ingles la pantalla tiene que pedir cada titulo a
            //     la tabla, y con el espanol tiene que decir lo mismo de antes.
            bool titlesOk = ReportHubTitles(hub);

            // 8. desafios.json roto con su respaldo sano: la pantalla tiene que
            //    cargar el progreso del respaldo y avisarlo (items 709 y 716).
            bool backupOk = ReportBackupChallenge(hub, out string backupLine);

            passed = fundsOk && challengesOk && upgradesOk && untouched && missingOk
                     && actionsOk && fits && titlesOk && backupOk
                     && bodyOk && noticeOk && noCareerOk;
            GD.Print($"HUBTEST saldo archivo={HubFunds} en_archivo={fileHasFunds} " +
                     $"pantalla={fundsShown} misiones={missionsShown} ok={fundsOk}");
            GD.Print($"HUBTEST desafios catalogo={catalog.Count} nombres={namesShown} " +
                     $"cumplido={completedShown} pendientes={pendingShown} activo={activeShown} " +
                     $"ok={challengesOk}");
            GD.Print($"HUBTEST mejoras total={upgrades.Count} ramas={roots.Length} " +
                     $"nombres={namesAndPrices} comprada={purchasedShown} " +
                     $"sin_comprar={notPurchasedShown} ramas_ok={branchesShown} " +
                     $"global={globalShown} ok={upgradesOk}");
            GD.Print($"HUBTEST escritura intacta={untouched} sin_carrera={missingOk} " +
                     $"no_rompe={noThrow} aviso={noCareerShown} listas={stillLists} " +
                     $"archivos_ausentes={stillMissing}");
            GD.Print($"HUBTEST acciones botones={buttons.Length} ok={actionsOk}");
            GD.Print($"HUBTEST medida ancho={Measure(occupied.Size.X)}/{Measure(viewport.X)} " +
                     $"alto={Measure(occupied.Size.Y)}/{Measure(viewport.Y)} " +
                     $"margen={margin} entra={fits}");
            GD.Print($"HUBTEST respaldo {backupLine} ok={backupOk}");            GD.Print(passed ? "HUBTEST OK" : "HUBTEST FALLIDO");
        }
        catch (System.Exception error)
        {
            GD.Print($"HUBTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            passed = false;
        }
        finally
        {
            try
            {
                for (int index = 0; index < paths.Length; index++)
                {
                    if (existed[index])
                    {
                        System.IO.File.WriteAllText(paths[index], original[index]!);
                    }
                    else if (System.IO.File.Exists(paths[index]))
                    {
                        System.IO.File.Delete(paths[index]);
                    }
                }
            }
            catch (System.Exception error)
            {
                GD.Print($"HUBTEST FALLIDO: excepcion restaurando los archivos: " +
                         $"{error.GetType().Name}: {error.Message}");
                passed = false;
            }

            // La carpeta temporal se borra aparte: un error restaurando no puede
            // dejarla atras. La carpeta del jugador no depende de este paso.
            try
            {
                ReleaseHubTestDataDir();
            }
            catch (System.Exception error)
            {
                GD.Print($"HUBTEST FALLIDO: excepcion borrando la carpeta temporal: " +
                         $"{error.GetType().Name}: {error.Message}");
                passed = false;
            }

            Localization.SetLanguage(previousLanguage);
        }

        return passed ? 0 : 1;
    }

    /// <summary>
    /// El progreso de desafios de la pantalla tiene que salir del lector del
    /// nucleo, que es el unico que abre el respaldo (items 709 y 716). Antes de
    /// esta unidad el hub leia el archivo vivo con <c>File.ReadAllText</c> +
    /// <c>FromJson</c>: roto el vivo, la pantalla caia a un progreso vacio y el
    /// <c>.bak</c> sano no se miraba nunca.
    ///
    /// La ruta es la misma que la escena inyecta (<see cref="GameFlow"/>), que en
    /// <c>--hub-test</c> es la carpeta temporal de la prueba: no se toca la
    /// carrera del jugador.
    /// </summary>
    private static bool ReportBackupChallenge(Hub hub, out string line)
    {
        string challengePath = GameFlow.ChallengePath;
        const string backupJson =
            "{ \"Version\": 1, \"Challenges\": [ { \"ChallengeId\": \"challenge_10km\", " +
            "\"CompletedSteps\": [\"step_5km\", \"step_10km\"], \"Completed\": true, \"Failed\": false } ] }";
        const string corrupt = "{ archivo corrupto";

        int steps;
        bool fromBackup;
        bool noticed;
        string notice;

        try
        {
            System.IO.File.WriteAllText(challengePath + PlayerFile.BackupSuffix, backupJson);
            System.IO.File.WriteAllText(challengePath, corrupt);

            hub.Reload();

            steps = hub.Challenges.CompletedSteps("challenge_10km");
            fromBackup = steps == 2 && hub.Challenges.IsCompleted("challenge_10km");
            notice = hub.Notice;
            noticed = notice == PlayerFile.BackupNotice(challengePath);
        }
        finally
        {
            // La prueba se lleva sus dos archivos: el respaldo lo escribio ella,
            // y el vivo lo restituye el `finally` de la corrida.
            string backupPath = challengePath + PlayerFile.BackupSuffix;

            if (System.IO.File.Exists(backupPath))
            {
                System.IO.File.Delete(backupPath);
            }
        }

        line = $"pasos={steps} desde_respaldo={fromBackup} aviso={noticed} texto=\"{notice}\"";

        return fromBackup && noticed;
    }

    /// <summary>
    /// Los tres titulos del hub en los dos idiomas (item 723, fila X25 de
    /// C23-B). La pantalla los escribe en <see cref="Hub.Reload"/>, que es la
    /// misma puerta que usa el arranque; la prueba cambia el idioma en memoria y
    /// vuelve a pintar, sin tocar los ajustes guardados del jugador.
    ///
    /// En ingles cada titulo tiene que ser el de la tabla y ninguno de los tres
    /// literales castellanos puede quedar en pantalla; en espanol tienen que ser
    /// exactamente los de siempre, o cablear la tabla habria cambiado lo que el
    /// jugador ya leia.
    /// </summary>
    private static bool ReportHubTitles(Hub hub)
    {
        string[] keys = { "hub.title.career", "hub.title.challenges", "hub.title.upgrades" };
        string[] spanish = { "Carrera", "Desafíos", "Mejoras" };

        Language previous = Localization.Current;
        var missingEnglish = new List<string>();
        var leftSpanish = new List<string>();
        var changedSpanish = new List<string>();

        try
        {
            Localization.SetLanguage(Language.English);
            hub.Reload();
            List<string> english = TextsOf(hub);

            for (int i = 0; i < keys.Length; i++)
            {
                if (!english.Contains(Localization.Get(keys[i])))
                {
                    missingEnglish.Add(keys[i]);
                }

                if (english.Contains(spanish[i]))
                {
                    leftSpanish.Add(spanish[i]);
                }
            }

            Localization.SetLanguage(Language.Spanish);
            hub.Reload();
            List<string> espanol = TextsOf(hub);

            for (int i = 0; i < spanish.Length; i++)
            {
                if (!espanol.Contains(spanish[i]))
                {
                    changedSpanish.Add(spanish[i]);
                }
            }
        }
        finally
        {
            Localization.SetLanguage(previous);
        }

        bool ok = missingEnglish.Count == 0 && leftSpanish.Count == 0 && changedSpanish.Count == 0;

        GD.Print($"HUBTEST ingles titulos={keys.Length} " +
                 $"faltan_ingles={(missingEnglish.Count == 0 ? "ninguno" : string.Join(" | ", missingEnglish))} " +
                 $"restan_espanol={(leftSpanish.Count == 0 ? "ninguno" : string.Join(" | ", leftSpanish))} " +
                 $"espanol_igual={(changedSpanish.Count == 0 ? "foto" : string.Join(" | ", changedSpanish))} " +
                 $"ok={ok}");

        return ok;
    }

    /// <summary>
    /// Foto del castellano que el jugador leia antes del item 727: la clave
    /// nueva y el literal exacto que el codigo escribia a mano. La prueba la
    /// compara contra la tabla, asi que rutear una frase por la tabla no puede
    /// cambiar ni una letra.
    ///
    /// Los nombres y las descripciones de las mejoras entran porque el jugador
    /// los lee en la tienda y en el hub: el dato del catalogo queda intacto y la
    /// clave estable es el identificador de la mejora (decision del propietario
    /// del 02/12/2026). La foto fija el castellano que ya se mostraba.
    /// </summary>
    private static readonly (string Key, string Spanish)[] HubLanguagePhoto =
    {
        ("hub.header.funds", "Saldo: {0:0} créditos"),
        ("hub.header.missions", "Misiones completadas: {0}"),
        ("hub.noCareer", "Sin carrera iniciada"),
        ("hub.noCareer.body", "Desafios y mejoras se muestran sin progreso guardado."),
        ("hub.notice.challengesRead", "No se pudo leer el progreso de desafios: {0}"),
        ("hub.challenge.active", "Desafio activo: {0}"),
        ("hub.challenge.row", "{0}   {1}   {2} de {3} pasos"),
        ("hub.challenge.state.completed", "cumplido"),
        ("hub.challenge.state.failed", "fallido"),
        ("hub.challenge.state.pending", "pendiente"),
        ("hub.upgrades.bought", "Mejoras compradas: {0} de {1}"),
        ("hub.upgrades.branch", "Rama: {0}   {1} de {2}"),
        ("hub.upgrades.row", "{0}   {1} creditos   {2}"),
        ("hub.upgrades.owned", "comprada"),
        ("hub.upgrades.notOwned", "no comprada"),
        ("hub.action.build", "Construir"),
        ("hub.action.resume", "Reanudar"),
        ("hub.action.settings", "Ajustes"),
        ("hub.action.back", "Volver"),
        ("upgrade.upgrade_rcs.name", "Control de actitud RCS"),
        ("upgrade.upgrade_rcs.description",
            "Habilita los propulsores de control para orientar la nave en vuelo."),
        ("upgrade.upgrade_thermal.name", "Protección térmica"),
        ("upgrade.upgrade_thermal.description",
            "Habilita el escudo térmico para sobrevivir al reingreso."),
        ("upgrade.upgrade_staging.name", "Etapas desacoplables"),
        ("upgrade.upgrade_staging.description",
            "Habilita separadores y refuerzos estructurales para cohetes de varias etapas."),
        ("upgrade.upgrade_docking.name", "Atraque orbital"),
        ("upgrade.upgrade_docking.description",
            "Habilita puertos de atraque y el acople entre naves."),
        ("upgrade.upgrade_landing.name", "Aterrizaje de precisión"),
        ("upgrade.upgrade_landing.description",
            "Habilita patas de aterrizaje y el descenso controlado hasta la superficie."),
        ("upgrade.upgrade_solar.name", "Energía solar"),
        ("upgrade.upgrade_solar.description",
            "Habilita baterías, núcleos de sonda y la operación de etapas superiores no tripuladas."),
    };

    /// <summary>
    /// Siembra con un desafio fallido. La siembra principal no tiene ninguno y
    /// la frase del estado fallido quedaria sin medir en pantalla.
    /// </summary>
    private const string HubChallengesFailedJson =
        "{ \"Version\": 1, \"Challenges\": [ " +
        "{ \"ChallengeId\": \"challenge_10km\", \"CompletedSteps\": [\"step_5km\", \"step_10km\"], " +
        "\"Completed\": true, \"Failed\": false }, " +
        "{ \"ChallengeId\": \"challenge_return\", \"CompletedSteps\": [], " +
        "\"Completed\": false, \"Failed\": true } ] }";

    /// <summary>
    /// El cuerpo del hub en los dos idiomas (item 727, filas X25 y X26 de C23-B).
    ///
    /// Tres mediciones separadas:
    ///   1. La foto: cada valor en castellano de la tabla es el literal que el
    ///      codigo escribia a mano antes. Es la no-regresion del texto.
    ///   2. Las dos pasadas: la pantalla contiene cada linea del cuerpo armada
    ///      con la tabla y con el estado sembrado. Es la prueba de que cada fila
    ///      pide su frase a la tabla en vez de escribirla.
    ///   3. El repintado: el panel de ajustes se cierra con <c>TreeExited</c> y
    ///      la pantalla vuelve a pintar, asi que un idioma cambiado ahi no deja
    ///      el bloque en el idioma anterior.
    ///
    /// El estado es el que sembraron los bloques 1 a 3: saldo 4321, misiones 3,
    /// el desafio de altura cumplido y la mejora RCS comprada.
    /// </summary>
    private static bool ReportHubBody(Hub hub)
    {
        string challengePath = GameFlow.ChallengePath;
        Language previous = Localization.Current;
        var changedSpanish = new List<string>();
        var missingSpanish = new List<string>();
        var missingEnglish = new List<string>();
        string spanishTexts = string.Empty;
        string englishTexts = string.Empty;
        bool failedOk = false;
        bool settingsOk = false;

        try
        {
            Localization.SetLanguage(Language.Spanish);

            foreach ((string key, string spanish) in HubLanguagePhoto)
            {
                if (!string.Equals(Localization.Get(key), spanish, System.StringComparison.Ordinal))
                {
                    changedSpanish.Add(key);
                }
            }

            hub.Reload();
            List<string> espanol = TextsOf(hub);
            missingSpanish.AddRange(HubBodyLines(hub).Where(line => !espanol.Contains(line)));
            spanishTexts = string.Join(" | ", espanol);

            // El estado fallido no esta en la siembra principal: se escribe una
            // entrada fallida, se pinta y se restituye la siembra.
            System.IO.File.WriteAllText(challengePath, HubChallengesFailedJson);
            hub.Reload();
            string failedSpanish = FailedChallengeRow();
            bool failedEspanol = TextsOf(hub).Contains(failedSpanish);

            Localization.SetLanguage(Language.English);
            hub.Reload();
            bool failedEnglish = TextsOf(hub).Contains(FailedChallengeRow());
            failedOk = failedEspanol && failedEnglish;

            System.IO.File.WriteAllText(challengePath, HubChallengesJson);
            hub.Reload();
            List<string> english = TextsOf(hub);
            missingEnglish.AddRange(HubBodyLines(hub).Where(line => !english.Contains(line)));
            englishTexts = string.Join(" | ", english);

            // El repintado por el panel de ajustes: la pantalla queda en
            // castellano, se abre el panel por su boton de verdad, el panel
            // cambia el idioma (se fija el ingles sin volver a pintar) y al
            // cerrarse la pantalla se reengancha a su salida y vuelve a escribir
            // todo. Sin el reenganche, el cuerpo se quedaria en el anterior.
            Localization.SetLanguage(Language.Spanish);
            hub.Reload();

            Button? ajustes = hub.FindChildren("*", "Button", true, false)
                .Cast<Button>()
                .FirstOrDefault(button => button.Text == Localization.Get("hub.action.settings"));

            Localization.SetLanguage(Language.English);
            ajustes?.EmitSignal(BaseButton.SignalName.Pressed);
            SettingsPanel? panel = hub.GetChildren().OfType<SettingsPanel>().FirstOrDefault();

            if (panel is not null)
            {
                hub.RemoveChild(panel);
                panel.Free();
            }

            List<string> afterSettings = TextsOf(hub);
            settingsOk = ajustes is not null && panel is not null
                         && HubBodyLines(hub).All(afterSettings.Contains)
                         && !afterSettings.Contains("Saldo: 4321 créditos");
        }
        finally
        {
            Localization.SetLanguage(previous);

            // La siembra de la prueba queda como estaba: la seccion 5 la borra.
            if (System.IO.File.Exists(challengePath))
            {
                System.IO.File.WriteAllText(challengePath, HubChallengesJson);
            }

            hub.Reload();
        }

        bool ok = changedSpanish.Count == 0 && missingSpanish.Count == 0
                  && missingEnglish.Count == 0 && failedOk && settingsOk;

        GD.Print($"HUBTEST cuerpo foto={(changedSpanish.Count == 0 ? "si" : string.Join(" | ", changedSpanish))} " +
                 $"faltan_espanol={(missingSpanish.Count == 0 ? "ninguna" : string.Join(" | ", missingSpanish))} " +
                 $"faltan_ingles={(missingEnglish.Count == 0 ? "ninguna" : string.Join(" | ", missingEnglish))} " +
                 $"fallido={failedOk} ajustes={settingsOk} ok={ok}");
        GD.Print($"HUBTEST cuerpo espanol textos=\"{spanishTexts}\"");
        GD.Print($"HUBTEST cuerpo ingles textos=\"{englishTexts}\"");

        return ok;
    }

    /// <summary>
    /// Las lineas que el cuerpo del hub tiene que mostrar con el estado vigente,
    /// en el idioma activo. Se arman con la tabla y con el catalogo; la pantalla
    /// tiene que contener cada una.
    /// </summary>
    private static List<string> HubBodyLines(Hub hub)
    {
        var lines = new List<string>();
        IReadOnlyList<CareerUpgrade> upgrades = UpgradeTree.All;
        CareerUpgrade[] roots = upgrades.Where(upgrade => upgrade.Requires is null).ToArray();

        lines.Add(string.Format(Localization.Get("hub.header.funds"), hub.Career.Funds));
        lines.Add(string.Format(Localization.Get("hub.header.missions"), hub.Career.CompletedMissions));
        lines.Add(string.Format(
            Localization.Get("hub.challenge.active"), ChallengeCatalog.Active(hub.Challenges).Name));

        foreach (Challenge challenge in ChallengeCatalog.Create())
        {
            string state = Localization.Get(
                hub.Challenges.IsCompleted(challenge.Id) ? "hub.challenge.state.completed"
                : hub.Challenges.IsFailed(challenge.Id) ? "hub.challenge.state.failed"
                : "hub.challenge.state.pending");
            lines.Add(string.Format(
                Localization.Get("hub.challenge.row"),
                challenge.Name,
                state,
                hub.Challenges.CompletedSteps(challenge.Id),
                challenge.Steps.Count));
        }

        lines.Add(string.Format(
            Localization.Get("hub.upgrades.bought"),
            CareerUpgrades.Ids(hub.Career).Count,
            upgrades.Count));

        foreach (CareerUpgrade root in roots)
        {
            CareerUpgrade[] branch = upgrades
                .Where(upgrade => ReferenceEquals(HubRootOf(upgrade), root))
                .ToArray();
            int bought = branch.Count(upgrade => CareerUpgrades.IsPurchased(hub.Career, upgrade.Id));
            lines.Add(string.Format(
                Localization.Get("hub.upgrades.branch"),
                UpgradeNameKey(root),
                bought,
                branch.Length));

            foreach (CareerUpgrade upgrade in branch)
            {
                string state = Localization.Get(
                    CareerUpgrades.IsPurchased(hub.Career, upgrade.Id)
                        ? "hub.upgrades.owned"
                        : "hub.upgrades.notOwned");
                lines.Add(string.Format(
                    Localization.Get("hub.upgrades.row"), UpgradeNameKey(upgrade), upgrade.Cost, state));
            }
        }

        lines.Add(Localization.Get("hub.action.build"));
        lines.Add(Localization.Get("hub.action.resume"));
        lines.Add(Localization.Get("hub.action.settings"));
        lines.Add(Localization.Get("hub.action.back"));

        return lines;
    }

    /// <summary>
    /// Nombre visible de una mejora, resuelto contra la tabla por su
    /// identificador. La prueba no llama al resolutor de la escena: mide lo que
    /// la pantalla tiene que mostrar, no lo que el resolutor devuelve.
    /// </summary>
    private static string UpgradeNameKey(CareerUpgrade upgrade)
        => Localization.Get($"upgrade.{upgrade.Id}.name");

    /// <summary>Fila del desafio fallido en el idioma activo.</summary>
    private static string FailedChallengeRow()
    {
        Challenge retorno = ChallengeCatalog.Require("challenge_return");

        return string.Format(
            Localization.Get("hub.challenge.row"),
            retorno.Name,
            Localization.Get("hub.challenge.state.failed"),
            0,
            retorno.Steps.Count);
    }

    /// <summary>
    /// Verifica los tres avisos de lectura y la recuperación con respaldo en
    /// los dos idiomas, leyendo las etiquetas de la pantalla.
    /// </summary>
    private static bool ReportHubNotice(Hub hub)
    {
        const string corrupt = "{ archivo corrupto";
        string[] paths = { GameFlow.CareerPath, GameFlow.UpgradePath, GameFlow.ChallengePath };
        string[] original = { HubCareerJson, HubUpgradesJson, HubChallengesJson };
        string[] spanish =
        {
            "No se pudo leer la carrera (El estado de carrera no es JSON válido.). Se empieza de nuevo.",
            "No se pudo leer el progreso de mejoras (El progreso de mejoras no es JSON válido.). Se vuela sin mejoras.",
            "No se pudo leer el progreso de desafios: El progreso de desafíos no es JSON válido.",
        };
        string[] english =
        {
            "Could not read the career. Starting a new career.",
            "Could not read the upgrade progress. Continuing without upgrades.",
            "Could not read the challenge progress.",
        };
        Language previous = Localization.Current;
        bool ok = true;

        try
        {
            foreach (Language language in new[] { Language.Spanish, Language.English })
            {
                Localization.SetLanguage(language);
                var observed = new List<string>();
                bool languageOk = true;

                for (int i = 0; i < paths.Length; i++)
                {
                    if (System.IO.File.Exists(paths[i] + PlayerFile.BackupSuffix))
                    {
                        System.IO.File.Delete(paths[i] + PlayerFile.BackupSuffix);
                    }

                    System.IO.File.WriteAllText(paths[i], corrupt);
                    hub.Reload();
                    string expected = (language == Language.Spanish ? spanish : english)[i];
                    languageOk &= TextsOf(hub).Contains(expected)
                                  && System.IO.File.ReadAllText(paths[i]) == corrupt;
                    observed.Add(hub.Notice);
                    System.IO.File.WriteAllText(paths[i], original[i]);
                }

                for (int i = 0; i < paths.Length; i++)
                {
                    System.IO.File.WriteAllText(paths[i] + PlayerFile.BackupSuffix, original[i]);
                    System.IO.File.WriteAllText(paths[i], corrupt);
                }

                hub.Reload();
                string recovered = string.Join(" ", paths.Select(path =>
                {
                    string file = System.IO.Path.GetFileName(path);
                    return language == Language.Spanish
                        ? PlayerFile.BackupNotice(path)
                        : $"Loaded {file}.bak because {file} could not be read; " +
                          $"the damaged file will be moved to {file}.danado when saving.";
                }));
                languageOk &= TextsOf(hub).Contains(recovered)
                              && paths.All(path => System.IO.File.ReadAllText(path) == corrupt);
                observed.Add(hub.Notice);

                for (int i = 0; i < paths.Length; i++)
                {
                    System.IO.File.Delete(paths[i] + PlayerFile.BackupSuffix);
                    System.IO.File.WriteAllText(paths[i], original[i]);
                }

                GD.Print($"HUBTEST aviso idioma={language} ok={languageOk} textos=\"{string.Join(" | ", observed)}\"");
                ok &= languageOk;
            }
        }
        finally
        {
            Localization.SetLanguage(previous);
            for (int i = 0; i < paths.Length; i++)
            {
                System.IO.File.Delete(paths[i] + PlayerFile.BackupSuffix);
                System.IO.File.WriteAllText(paths[i], original[i]);
            }
            hub.Reload();
        }

        return ok;
    }

    /// <summary>
    /// La rama de "sin carrera" en los dos idiomas. Se corre con la siembra ya
    /// borrada por la seccion 5, que es el estado que pinta esa rama.
    /// </summary>
    private static bool ReportHubNoCareer(Hub hub)
    {
        Language previous = Localization.Current;
        bool espanolOk;
        bool englishOk;
        string englishText = string.Empty;

        try
        {
            Localization.SetLanguage(Language.Spanish);
            hub.Reload();
            List<string> espanol = TextsOf(hub);
            espanolOk = espanol.Contains("Sin carrera iniciada")
                        && espanol.Contains("Desafios y mejoras se muestran sin progreso guardado.");

            Localization.SetLanguage(Language.English);
            hub.Reload();
            List<string> english = TextsOf(hub);
            englishOk = english.Contains(Localization.Get("hub.noCareer"))
                        && english.Contains(Localization.Get("hub.noCareer.body"))
                        && !english.Contains("Sin carrera iniciada")
                        && !english.Contains("Desafios y mejoras se muestran sin progreso guardado.");
            englishText = string.Join(" | ", english.Where(text =>
                text == Localization.Get("hub.noCareer")
                || text == Localization.Get("hub.noCareer.body")));
        }
        finally
        {
            Localization.SetLanguage(previous);
            hub.Reload();
        }

        bool ok = espanolOk && englishOk;
        GD.Print($"HUBTEST sin_carrera espanol={espanolOk} ingles={englishOk} ok={ok} textos=\"{englishText}\"");

        return ok;
    }

    /// <summary>Mejora raiz de la rama a la que pertenece una mejora.</summary>
    private static CareerUpgrade HubRootOf(CareerUpgrade upgrade)
    {
        CareerUpgrade current = upgrade;

        while (current.Requires is not null)
        {
            current = UpgradeTree.Find(current.Requires)!;
        }

        return current;
    }
}
