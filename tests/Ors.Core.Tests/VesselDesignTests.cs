using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que un disenio de cohete se pueda guardar y recuperar sin perder
/// piezas, posiciones ni etapas, y que se materialice con los tanques llenos.
/// </summary>
public class VesselDesignTests
{
    [Fact]
    public void PlanoEnDisco_ConservaOrdenDerivadoDeEncendidoYSeparacion()
    {
        Vessel sample = TestVessels.TwoStage();
        var design = new Vessel("Prueba de etapas");
        foreach (PartInstance part in sample.Parts.OrderByDescending(p => p.GridY))
        {
            design.AddPart(part.Definition, part.GridX, part.GridY, part.Rotation);
        }

        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"ors-etapas-{Guid.NewGuid():N}");
        System.IO.Directory.CreateDirectory(root);
        try
        {
            string path = System.IO.Path.Combine(root, "diseno.json");
            VesselDesignStore.Save(design, path);
            Vessel loaded = VesselDesignStore.LoadFile(path);

            Assert.Equal(2, loaded.Stages.Count);
            Assert.Equal(0, loaded.ActiveStageIndex);
            PartInstance lower = Assert.Single(loaded.Parts.Where(p => p.Definition.Id == "engine_hawk"));
            PartInstance upper = Assert.Single(loaded.Parts.Where(p => p.Definition.Id == "engine_kolibri"));
            Assert.Equal(0, lower.StageIndex);
            Assert.Equal(1, upper.StageIndex);
            loaded.SetEngines(true);
            Assert.True(lower.EngineOn);
            Assert.False(upper.EngineOn);
            loaded.SeparateStage();
            Assert.Equal(1, loaded.ActiveStageIndex);
            Assert.False(lower.Attached);
            Assert.True(upper.Attached && upper.EngineOn);
        }
        finally
        {
            System.IO.Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GuardarYCargar_ConservaTodasLasPiezas()
    {
        var original = TestVessels.TwoStage();

        var loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));

        Assert.Equal(original.Parts.Count, loaded.Parts.Count);

        for (int i = 0; i < original.Parts.Count; i++)
        {
            PartInstance a = original.Parts[i];
            PartInstance b = loaded.Parts[i];

            Assert.Equal(a.Definition.Id, b.Definition.Id);
            Assert.Equal(a.GridX, b.GridX, 9);
            Assert.Equal(a.GridY, b.GridY, 9);
            Assert.Equal(a.Rotation, b.Rotation);
        }
    }

    [Fact]
    public void GuardarYCargar_ConservaMasaYEtapas()
    {
        var original = TestVessels.TwoStage();

        var loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));

        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.TotalMass, loaded.TotalMass, 9);
        Assert.Equal(original.DryMass, loaded.DryMass, 9);
        Assert.Equal(original.Stages.Count, loaded.Stages.Count);

        // Un plano se materializa con los motores apagados, igual que en la
        // plataforma de lanzamiento: el delta-v aparece recien al encender.
        Assert.Equal(0.0, loaded.DeltaV, 9);

        loaded.SetEngines(true);
        Assert.Equal(original.DeltaV, loaded.DeltaV, 3);
    }

    [Fact]
    public void ElDisenioEsUnPlano_NoUnEstadoDeVuelo()
    {
        var original = TestVessels.TwoStage();
        original.SetEngines(true);
        original.ConsumeFuel(1.0, 5.0);
        original.AdvanceStage();

        Assert.True(original.FuelMass < original.Parts.Sum(p => p.Definition.FuelCapacity));

        var loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));

        // Al materializar el plano, los tanques vuelven llenos y no hay piezas
        // separadas: se carga la nave que el jugador disenio, no la que quedo.
        Assert.Equal(loaded.Parts.Sum(p => p.Definition.FuelCapacity), loaded.FuelMass, 9);
        Assert.All(loaded.Parts, p => Assert.True(p.Attached));
    }

    [Fact]
    public void GuardarYCargar_ConservaLaValidezEstructural()
    {
        var original = TestVessels.TwoStage();
        Assert.True(original.Validate().IsValid);

        var loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));

        Assert.True(loaded.Validate().IsValid, loaded.Validate().ToString());
    }

    [Fact]
    public void GuardarYCargar_ArchivoReal()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-disenio-{Guid.NewGuid():N}.json");

        try
        {
            VesselDesignStore.Save(TestVessels.SingleStage(), path);
            Assert.True(File.Exists(path));

            var loaded = VesselDesignStore.LoadFile(path);
            Assert.Equal(3, loaded.Parts.Count);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void PiezaDesconocida_ProduceErrorClaro()
    {
        const string json = """
            {
              "Version": 1,
              "Name": "Rota",
              "Parts": [ { "DefinitionId": "motor_que_no_existe", "GridX": 0, "GridY": 0 } ]
            }
            """;

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Contains("motor_que_no_existe", error.Message);
    }

    [Fact]
    public void JsonInvalido_ProduceErrorClaro()
    {
        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson("{ no es json"));

        Assert.Contains("JSON", error.Message);
    }

    [Fact]
    public void DisenioVacio_ProduceErrorClaro()
    {
        var error = Assert.Throws<DesignException>(
            () => VesselDesignStore.FromJson("""{ "Version": 1, "Name": "Vacia", "Parts": [] }"""));

        Assert.Contains("piezas", error.Message);
    }

    [Fact]
    public void VersionNoSoportada_ProduceErrorClaro()
    {
        const string json = """{ "Version": 99, "Name": "Viejo", "Parts": [ { "DefinitionId": "tank_2x4" } ] }""";

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Contains("99", error.Message);
    }

    [Fact]
    public void UnDisenioSinListaDePiezas_ProduceErrorClaro()
    {
        const string json = """{ "Version": 1, "Name": "Rota", "Parts": null }""";

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Contains("piezas", error.Message);
    }

    [Fact]
    public void UnDisenioConPiezaVacia_ProduceErrorClaro()
    {
        const string json = """{ "Version": 1, "Name": "Rota", "Parts": [ null ] }""";

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Contains("vacia", error.Message);
    }

    [Fact]
    public void UnDisenioConPiezaSinIdentificador_ProduceErrorClaro()
    {
        const string json = """{ "Version": 1, "Name": "Rota", "Parts": [ { "DefinitionId": null } ] }""";

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Contains("identificador", error.Message);
    }

    [Fact]
    public void ElArchivoGuardado_EsLegible()
    {
        string json = VesselDesignStore.ToJson(TestVessels.TwoStage());

        Assert.Contains("\n", json);
        Assert.Contains("engine_hawk", json);
        Assert.Contains("Name", json);
    }
}
