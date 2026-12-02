using Ors.Core.Parts;
using Ors.Core.Text;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// La coleccion corre sola porque cambia el idioma activo de la tabla. En
/// paralelo con otra clase que fije el idioma, el resultado depende del orden y
/// la prueba miente.
/// </summary>
[CollectionDefinition("TextosLocalizados", DisableParallelization = true)]
public sealed class TextosLocalizadosCollection
{
}

/// <summary>
/// Item 450: un solo dueno por texto visible.
///
/// Las tres pruebas atan la clave canonica de la tabla y no el texto literal: si
/// la redaccion cambia, la guarda sigue a la tabla en vez de quedar vigilando una
/// cadena vieja. Es la leccion del item 428, donde `waiting` pasaba la guarda
/// porque ya vivia dentro de `waiting for the window`.
/// </summary>
[Collection("TextosLocalizados")]
public class TextosConUnSoloDuenoTests
{
    /// <summary>
    /// El aviso de vuelo del aborto no puede tener una copia en el nucleo: la
    /// frase que se imprime sale de `hud.telemetry.tower.reason.*`, la misma
    /// clave que el HUD elige con <see cref="AbortRejection"/>. Se comprueba en
    /// los dos idiomas y sobre las cuatro guardas del rechazo, para que una copia
    /// en castellano dentro del nucleo se vea en el acto.
    /// </summary>
    [Fact]
    public void ElAvisoDeAborto_SaleDeLaTablaEnLosDosIdiomas()
    {
        try
        {
            foreach (Language idioma in new[] { Language.Spanish, Language.English })
            {
                Localization.SetLanguage(idioma);

                string claveSinTorre = ClaveDeMotivo(AbortRejection.EscapeMissing);
                Assert.True(Localization.Has(claveSinTorre), $"falta {claveSinTorre}");
                Assert.Equal(
                    Localization.Get(claveSinTorre),
                    AbortRules.Abort(TestVessels.SingleStage()).Rejection);

                Vessel sinControl = WithEscapeTower();
                sinControl.HasControl = false;
                string claveSinControl = ClaveDeMotivo(AbortRejection.NoControl);
                Assert.Equal(
                    Localization.Get(claveSinControl),
                    AbortRules.Abort(sinControl).Rejection);

                var sinCapsula = new Vessel("sin capsula");
                sinCapsula.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
                sinCapsula.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
                sinCapsula.AddPart(PartCatalog.Require("escape_tower_1x2"), 0, 6);
                string claveSinCapsula = ClaveDeMotivo(AbortRejection.NoCapsule);
                Assert.Equal(
                    Localization.Get(claveSinCapsula),
                    AbortRules.Abort(sinCapsula).Rejection);

                Vessel gastada = WithEscapeTower();
                Assert.True(AbortRules.Abort(gastada).Aborted);
                string claveGastada = ClaveDeMotivo(AbortRejection.EscapeLost);
                string avisoGastada = AbortRules.Abort(gastada).Rejection ?? string.Empty;
                Assert.Equal(Localization.Get(claveGastada), avisoGastada);

                // Texto de pantalla sin acentos: la copia del nucleo era la que
                // los tenia ("está", "usó", "perdió").
                Assert.False(
                    avisoGastada.Any(c => "áéíóúÁÉÍÓÚüÜñÑ".Contains(c)),
                    $"el aviso sigue con acentos: {avisoGastada}");
            }
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// La fila del paracaidas de la pantalla de ajustes pide su propia clave
    /// (`settings.parachute`) y no prestada del nombre de la accion de vuelo
    /// (`keys.action.parachute`): la clave existe, se traduce y no lleva acentos.
    ///
    /// Acá se mide la tabla y no la pantalla: `game/` es Godot y este proyecto no
    /// lo referencia. Lo que la fila **muestra** lo mide `MENUTEST ajustes_fila`
    /// en `SelfTest.Screens.cs`, que monta el panel, cambia de idioma y lee la
    /// etiqueta del control en los dos.
    ///
    /// Antes esta prueba leia el texto de `SettingsPanel.cs` y exigia la llamada
    /// literal a `Localization.Get("settings.parachute")` (hallazgo 9 de
    /// `analisis/REVISION-466.md`): un refactor inocente la ponia roja y una
    /// copia escondida del texto —la fila con la clave en otro lado del archivo y
    /// un literal en la etiqueta— la pasaba verde.
    /// </summary>
    [Fact]
    public void LaFilaDelParacaidas_TieneSuPropiaClaveDeAjuste()
    {
        try
        {
            Assert.True(
                Localization.Has("settings.parachute"),
                "la fila del paracaidas necesita una clave de ajuste propia");

            Localization.SetLanguage(Language.Spanish);
            string espanol = Localization.Get("settings.parachute");
            Localization.SetLanguage(Language.English);
            string ingles = Localization.Get("settings.parachute");

            Assert.NotEqual("settings.parachute", espanol);
            Assert.NotEqual(espanol, ingles);
            Assert.False(
                espanol.Any(c => "áéíóúÁÉÍÓÚüÜñÑ".Contains(c)),
                $"la etiqueta castellana tiene acentos: {espanol}");
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// La franja de controles nombra el EVA con una clave de su propia familia
    /// (`hud.controls.eva`). Antes leia `keys.action.eva`, el nombre de la accion
    /// que escribe la lista de ajustes: renombrar una cambiaba la otra.
    /// </summary>
    [Fact]
    public void LaFranjaDeControles_UsaUnaSolaFamiliaDeClaves()
    {
        try
        {
            Assert.True(
                Localization.Has("hud.controls.eva"),
                "la franja de controles necesita su propia clave de EVA");

            Localization.SetLanguage(Language.Spanish);
            string espanol = Localization.Get("hud.controls.eva");
            Localization.SetLanguage(Language.English);
            string ingles = Localization.Get("hud.controls.eva");

            // EVA es una sigla: se escribe igual en los dos idiomas, como ya lo
            // declara la tabla para `keys.action.eva`.
            Assert.NotEqual("hud.controls.eva", espanol);
            Assert.Equal(espanol, ingles);

            string fuente = File.ReadAllText(RutaDelRepositorio("game", "Scripts", "Hud.cs"));

            Assert.Contains("Localized(\"hud.controls.eva\")", fuente);
            Assert.DoesNotContain("\"keys.action.eva\"", fuente);
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// Item 555: los datos del desafio y del tutorial salen de la tabla y no se
    /// escriben a mano en el nucleo.
    ///
    /// Se mira la fuente y no la pantalla porque un literal copiado en el catalogo
    /// sale igual en los dos idiomas y ninguna medida de pantalla lo distingue de
    /// una traduccion: lo que se prohibe es la copia. La lista de textos no se
    /// escribe aca: son los valores espanoles de las claves <c>challenge.*</c> y
    /// <c>tutorial.*</c>, asi que si la redaccion cambia la guarda sigue a la
    /// tabla en vez de vigilar una cadena vieja. Las dos ultimas lineas exigen que
    /// la clave se derive y no se copie: un literal que hoy coincide con la tabla
    /// sigue estando prohibido.
    /// </summary>
    [Fact]
    public void LosDatosDelDesafioYDelTutorial_NoSeEscribenAMano()
    {
        var rutas = new[]
        {
            new[] { "src", "Ors.Core", "Challenges", "ChallengeCatalog.cs" },
            new[] { "src", "Ors.Core", "Challenges", "Challenge.cs" },
            new[] { "src", "Ors.Core", "Challenges", "ChallengeStep.cs" },
            new[] { "src", "Ors.Core", "Tutorials", "FlightTutorial.cs" },
            new[] { "src", "Ors.Core", "Tutorials", "BuildTutorial.cs" },
            new[] { "src", "Ors.Core", "Tutorials", "TutorialStep.cs" },
        };

        try
        {
            Localization.SetLanguage(Language.Spanish);

            string[] claves = Localization.Keys
                .Where(clave => clave.StartsWith("challenge.", StringComparison.Ordinal)
                                || clave.StartsWith("tutorial.", StringComparison.Ordinal))
                .ToArray();

            Assert.NotEmpty(claves);

            foreach (string[] partes in rutas)
            {
                string texto = File.ReadAllText(RutaDelRepositorio(partes));

                foreach (string clave in claves)
                {
                    Assert.DoesNotContain(
                        $"\"{Localization.Get(clave)}\"", texto, StringComparison.Ordinal);
                }
            }

            Assert.Contains(
                "challenge.",
                File.ReadAllText(
                    RutaDelRepositorio("src", "Ors.Core", "Challenges", "ChallengeCatalog.cs")),
                StringComparison.Ordinal);
            Assert.Contains(
                "tutorial.",
                File.ReadAllText(
                    RutaDelRepositorio("src", "Ors.Core", "Tutorials", "TutorialStep.cs")),
                StringComparison.Ordinal);
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// Item 572, fila V13 de <c>C08-VENTANA-RESULTADO.md</c>: el boton de carrera
    /// del menu, la bitacora entera y el motivo de la nave vacia del editor
    /// seguian en castellano con la interfaz en ingles.
    ///
    /// En espanol se fija la frase que la ventana real mostro —`Carrera`,
    /// `Bitacora: 8 de 30 muestras`, `t 22 s   altura 1,59 km   vel 47 m/s
    /// comb 4,50 t` y `La nave no tiene piezas.`—, para que cablear la tabla no
    /// cambie ni una letra; en ingles se exige otro texto y sin acentos.
    /// </summary>
    [Fact]
    public void LaCarreraLaBitacoraYElMotivoDeLaNaveVacia_SalenDeLaTabla()
    {
        var claves = new (string Clave, string Texto)[]
        {
            ("menu.career", "Carrera"),
            ("hud.log.header", "Bitacora: "),
            ("hud.log.count", "{0} de {1} muestras"),
            ("hud.log.empty", "sin muestras"),
            ("hud.log.trimmed", "se descartan las muestras viejas"),
            ("hud.log.row", "t {0} s   altura {1}   vel {2} m/s   comb {3:0.00} t"),
            ("editor.structure.empty", "La nave no tiene piezas."),
            ("editor.structure.noCommand",
             "Falta un modulo de mando: la nave no se puede pilotar."),
            ("editor.structure.overlap",
             "Hay {0} par(es) de piezas ocupando el mismo espacio."),
            ("editor.structure.disconnected",
             "{0} pieza(s) no estan unidas al resto de la nave."),
        };

        try
        {
            Localization.SetLanguage(Language.Spanish);

            foreach ((string clave, string texto) in claves)
            {
                Assert.True(Localization.Has(clave), $"falta {clave} en alguna de las dos tablas");
                Assert.Equal(texto, Localization.Get(clave));
            }

            Localization.SetLanguage(Language.English);

            foreach ((string clave, string textoEspanol) in claves)
            {
                string enIngles = Localization.Get(clave);

                // Una clave ausente devuelve la clave: eso no es una traduccion.
                Assert.NotEqual(clave, enIngles);
                Assert.NotEqual(textoEspanol, enIngles);
                Assert.False(
                    enIngles.Any(c => "áéíóúÁÉÍÓÚüÜñÑ".Contains(c)),
                    $"{clave} lleva acentos en ingles: {enIngles}");
            }
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// Item 572: el motivo de la validacion estructural nace en el nucleo
    /// (<c>PartStructure</c>) y lo imprime la barra del editor, asi que tiene
    /// que seguir el idioma activo como los motivos del aborto.
    ///
    /// Se piden los cuatro motivos —nave vacia, sin modulo de mando, piezas
    /// solapadas y piezas sueltas— en los dos idiomas. La ultima mitad mira la
    /// fuente: una copia de la frase en el nucleo es justo lo que el item
    /// prohibe, y una copia que hoy coincide con la tabla ninguna medida de
    /// pantalla la distingue de una traduccion.
    /// </summary>
    [Fact]
    public void ElMotivoDeLaEstructura_SaleDeLaTablaEnLosDosIdiomas()
    {
        var vacia = new Vessel("vacia");

        var sinMando = new Vessel("sin mando");
        sinMando.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        sinMando.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);

        var solapada = new Vessel("solapada");
        solapada.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        solapada.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        var suelta = TestVessels.SingleStage();
        suelta.AddPart(PartCatalog.Require("tank_1x2"), 8, 0);

        try
        {
            foreach (Language idioma in new[] { Language.Spanish, Language.English })
            {
                Localization.SetLanguage(idioma);

                Assert.Equal(
                    Localization.Get("editor.structure.empty"),
                    vacia.Validate().Errors.Single());

                Assert.Contains(
                    Localization.Get("editor.structure.noCommand"),
                    sinMando.Validate().Errors);

                Assert.Contains(
                    string.Format(Localization.Get("editor.structure.overlap"), 1),
                    solapada.Validate().Errors);

                Assert.Contains(
                    string.Format(Localization.Get("editor.structure.disconnected"), 1),
                    suelta.Validate().Errors);
            }

            Localization.SetLanguage(Language.Spanish);

            string fuente = File.ReadAllText(
                RutaDelRepositorio("src", "Ors.Core", "Parts", "PartStructure.cs"));

            foreach (string clave in new[] { "editor.structure.empty", "editor.structure.noCommand" })
            {
                Assert.DoesNotContain(
                    $"\"{Localization.Get(clave)}\"", fuente, StringComparison.Ordinal);
            }

            Assert.Contains("\"editor.structure.", fuente, StringComparison.Ordinal);
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// Cohete de una etapa con la torre de escape sobre la capsula, igual que el
    /// de <c>AbortTests</c>: el aborto se puede ordenar y despues se agota.
    /// </summary>
    private static Vessel WithEscapeTower()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 8);
        return vessel;
    }

    /// <summary>
    /// Misma derivacion que <c>Hud.Telemetry</c>: `EscapeLost` pide
    /// `hud.telemetry.tower.reason.escapeLost`. Si las dos se separan, la tabla
    /// devuelve la clave y la prueba lo dice.
    /// </summary>
    private static string ClaveDeMotivo(AbortRejection rejection)
    {
        string nombre = rejection.ToString();
        return $"hud.telemetry.tower.reason.{char.ToLowerInvariant(nombre[0])}{nombre[1..]}";
    }

    /// <summary>Sube desde el binario hasta la raiz del repositorio.</summary>
    private static string RutaDelRepositorio(params string[] partes)
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());
            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {AppContext.BaseDirectory}");
    }
}
