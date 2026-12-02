using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Prueba de escena del clic con Alt (item 350).
///
/// Alt + clic es la interaccion central del vuelo: es la unica forma de activar
/// una zona (paracaidas, globo, anillo, torre, carenado, puerto) con el raton.
/// El autotest recorre el camino del jugador de punta a punta: mueve el puntero,
/// aprieta Alt, aprieta y suelta el boton izquierdo y deja que el motor de
/// entrada reparta los eventos, que es el mismo camino de una ventana real. Lo
/// que se afirma es lo que ve el jugador —el aviso del HUD— y el estado de la
/// pieza, no un metodo interno del nucleo.
///
/// Vive como parte del nodo <see cref="Main"/> y no como un metodo de
/// <c>SelfTest</c> por una razon concreta: la prueba necesita la vista de vuelo
/// ya construida (renderer, HUD y flota) y reemplazar la nave por una de una
/// sola pieza, y eso son campos privados de la escena. El archivo lleva el
/// prefijo <c>SelfTest</c> porque es una verificacion, no una parte del juego.
/// </summary>
public partial class Main
{
    /// <summary>
    /// Aviso literal del Alt + clic sobre el paracaidas. Se escribe entero para
    /// que la prueba falle si el texto que ve el jugador cambia: la escena lo
    /// arma con <c>DisplayName</c> y el nombre de la zona, y aca se afirma el
    /// resultado, no la formula.
    /// </summary>
    private const string DeployNotice = "Paracaídas 2×1: Desplegar paracaídas.";

    /// <summary>Aviso literal del clic que no cae sobre ninguna pieza de la nave.</summary>
    private const string MissNotice = "No hay ninguna pieza de la nave en ese punto.";

    /// <summary>
    /// Arranca la prueba desde <see cref="SelfTest.TryRun"/> sin cortar el
    /// arranque de la escena: la vista de vuelo recien existe despues de
    /// <see cref="Main._Ready"/>, y el marco de proyeccion del renderer recien
    /// despues del primer dibujo.
    /// </summary>
    internal static async void StartClickSelfTest()
    {
        try
        {
            await ClickSelfTestBody();
        }
        catch (System.Exception error)
        {
            // Igual que el autotest del editor: una excepcion despues de un
            // await no tiene quien la reciba, la escena seguiria girando y el
            // lanzador la cortaria sin veredicto y con codigo 0.
            GD.Print($"CLICTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    private static async System.Threading.Tasks.Task ClickSelfTestBody()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        // La escena termina de armarse despues de _Ready. Se espera un cuadro
        // antes de buscar la escena y el renderer.
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        if (tree.CurrentScene is not Main scene)
        {
            GD.Print("CLICTEST FALLIDO: se necesita la escena Main.tscn.");
            SelfTest.Quit(1);
            return;
        }

        // Nave de la prueba: una sola pieza con paracaidas. Con una sola pieza
        // el centro de masa cae exactamente en su centro, y la vista de vuelo
        // dibuja el origen de la nave en el centro del viewport; asi el centro
        // del lienzo apunta a la zona sin despejar la proyeccion a mano. El
        // sistema es el de fabrica para que un sistema propio del jugador no
        // cambie la atmosfera que la regla del paracaidas consulta.
        var vessel = new Vessel("Clic");
        PartInstance parachute = vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 0);

        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        Vec2d position = Vec2d.FromAngle(0.0, earth.Radius + 1000.0);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, position, WindAt(earth, position) + new Vec2d(10.0, 0.0)));

        Vessel previousVessel = scene._vessel;
        FlightSimulator previousSim = scene._sim;
        FlightSimulator previousShown = scene._renderer.Sim;
        FlightSimulator previousHudSim = scene._hud.Sim;
        Vessel previousHudVessel = scene._hud.Vessel;

        bool ok = false;
        try
        {
            scene._vessel = vessel;
            scene._sim = sim;
            scene._renderer.Sim = sim;
            scene._hud.Sim = sim;
            scene._hud.Vessel = vessel;

            // El centro del lienzo, en las coordenadas del dibujo: es el mismo
            // numero que usa DrawFlight para el centro de la vista.
            Vector2 canvas = scene._renderer.GetViewportRect().Size * 0.5f;

            // El marco (centro, escala y referencia) lo escribe _Draw. Se pide
            // un dibujo y se espera a que la inversa devuelva la posicion de la
            // nave nueva: si el marco fuera el de la nave anterior, el clic
            // caeria en otro punto del mundo y la prueba mediria otra cosa.
            bool framed = false;
            double frameError = double.PositiveInfinity;
            for (int i = 0; i < 4 && !framed; i++)
            {
                scene._renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

                if (scene._renderer.TryToWorld(canvas, out Vec2d probe))
                {
                    frameError = (probe - sim.RigidBody.Position).Magnitude;
                    framed = frameError < 1e-3;
                }
            }

            if (!framed)
            {
                // El punto exacto donde se pierde el clic: sin marco, la escena
                // rechaza el toque antes de mirar ninguna pieza.
                GD.Print($"CLICTEST FALLIDO marco de vuelo sin dibujar: TryToWorld=False " +
                         $"centro={canvas.X:0},{canvas.Y:0} error={frameError:0.000} m");
                SelfTest.Quit(1);
                return;
            }

            // 1. Control negativo: el mismo clic sin Alt no activa nada. El HUD
            //    conserva el aviso que tuviera, asi que tampoco hay rechazo: el
            //    evento no llega a mirar la zona.
            string before = scene._hud.MessageText;
            scene.ClickCanvas(canvas, alt: false);
            bool noAltDeployed = parachute.ParachuteDeployed;
            string noAltNotice = scene._hud.MessageText;

            // 2. Control negativo: con Alt, pero 200 px corrido, el clic no
            //    encuentra pieza y lo dice. Prueba que el evento si llega y que
            //    la distancia al centro de la pieza cuenta.
            scene.ClickCanvas(canvas + new Vector2(200, 0), alt: true);
            bool offTargetDeployed = parachute.ParachuteDeployed;
            string offTargetNotice = scene._hud.MessageText;

            // 3. El camino del jugador: Alt + clic sobre la pieza despliega el
            //    paracaidas y deja el aviso literal.
            scene.ClickCanvas(canvas, alt: true);
            bool activated = parachute.ParachuteDeployed;
            string activatedNotice = scene._hud.MessageText;

            bool noAlt = !noAltDeployed && noAltNotice == before;
            bool offTarget = !offTargetDeployed && offTargetNotice == MissNotice;
            bool clicked = activated && activatedNotice == DeployNotice;
            ok = noAlt && offTarget && clicked;

            GD.Print($"CLICTEST marco centro={canvas.X:0},{canvas.Y:0} " +
                     $"nave={sim.RigidBody.Position.X:0}/{sim.RigidBody.Position.Y:0} m " +
                     $"error={frameError:0.0000} m");
            GD.Print($"CLICTEST 1 sin_alt desplegado={noAltDeployed} " +
                     $"aviso=\"{noAltNotice}\" ok={noAlt}");
            GD.Print($"CLICTEST 2 desvio_200 desplegado={offTargetDeployed} " +
                     $"aviso=\"{offTargetNotice}\" ok={offTarget}");
            GD.Print($"CLICTEST 3 alt_clic desplegado={activated} " +
                     $"aviso=\"{activatedNotice}\" ok={clicked}");
        }
        finally
        {
            scene._vessel = previousVessel;
            scene._sim = previousSim;
            scene._renderer.Sim = previousShown;
            scene._hud.Sim = previousHudSim;
            scene._hud.Vessel = previousHudVessel;
        }

        GD.Print(ok ? "CLICTEST OK" : "CLICTEST FALLIDO");
        SelfTest.Quit(ok ? 0 : 1);
    }

    /// <summary>
    /// Un clic completo —mover, apretar, soltar— por el mismo singleton que
    /// reparte los eventos de la ventana. La posicion se recibe en coordenadas
    /// del lienzo y se convierte a las de la ventana: con el estiramiento
    /// <c>canvas_items</c> el motor divide por la transformacion final del
    /// viewport, y en headless la ventana es mas chica que el lienzo, asi que un
    /// clic sin convertir cae lejos del punto que se quiere tocar.
    ///
    /// Con <paramref name="alt"/> se aprieta y suelta Alt alrededor del boton,
    /// igual que el jugador: el evento del boton lleva ademas la bandera de Alt
    /// apretado, que es la que mira <see cref="Main._UnhandledInput"/>.
    /// </summary>
    private void ClickCanvas(Vector2 canvas, bool alt)
    {
        Vector2 position = GetViewport().GetFinalTransform() * canvas;

        if (alt)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, Pressed = true });
        }

        Input.ParseInputEvent(new InputEventMouseMotion
        {
            Position = position,
            GlobalPosition = position,
            AltPressed = alt,
        });

        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = MouseButton.Left,
            Pressed = true,
            AltPressed = alt,
        });

        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = MouseButton.Left,
            Pressed = false,
            AltPressed = alt,
        });

        if (alt)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, Pressed = false });
        }

        // Sin el flush los eventos quedan en el buffer y el clic no llega, igual
        // que pasa con las teclas de SelfTest.Flight.
        Input.FlushBufferedEvents();
    }

    /// <summary>
    /// Velocidad del aire en el punto: la atmósfera gira con el cuerpo. Es la
    /// misma cuenta que usa la regla del paracaídas
    /// (<c>ParachuteRules</c> → <see cref="CoRotation.AirRelativeVelocity"/>) y
    /// la que mide el choque; antes cada lector tenía su copia (item 568).
    /// Sin ella una nave quieta respecto del suelo ya lleva cientos de m/s
    /// relativos al aire en el ecuador, y el paracaídas rechaza el despliegue
    /// por velocidad.
    /// </summary>
    private static Vec2d WindAt(CelestialBody body, Vec2d position)
        => CoRotation.VelocityAt(body, position);
}
