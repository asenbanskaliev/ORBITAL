using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length != 1) throw new ArgumentException("Indica la carpeta con los cuatro controles.");
string Read(string name) => File.ReadAllText(Path.Combine(args[0],name));
string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
var world = DefaultSolarSystem.Create();
var facts = new List<object>();
foreach (var name in new[] {"save-v6.json","save-v7.json"})
{
    var raw=Read(name);
    var save=SaveGameService.Load(raw, world);
    var canonical=SaveGameService.ToJson(SaveGameService.Capture(save));
    var second=SaveGameService.Load(canonical, world);
    if (Hash(SaveGameService.ToJson(SaveGameService.Capture(second)))!=Hash(canonical)) throw new InvalidOperationException(name);
    using var parsed=JsonDocument.Parse(raw);
    facts.Add(new {name,version=parsed.RootElement.GetProperty("Version").GetInt32(), save.Time,mode=save.Mode.ToString(),body=save.CurrentBody.CodeName, pieces=save.Vessel.Parts.Count,input=Hash(raw),normalized=Hash(canonical)});
}
var fleetRaw=Read("fleet-v6.json");
var fleet=FleetSaveService.FromJson(fleetRaw);
var simulators=FleetSaveService.Restore(fleet,world);
if(simulators.Count!=fleet.Vessels.Count) throw new InvalidOperationException("flota incompleta");
facts.Add(new {name="fleet-v6.json",naves=simulators.Count, input=Hash(fleetRaw), normalized=simulators.Select(v=>Hash(SaveGameService.ToJson(SaveGameService.Capture(v)))).ToArray()});
var planRaw=Read("design-windows.json");
var plan=VesselDesignStore.FromJson(planRaw);
var planOut=VesselDesignStore.ToJson(plan);
if (VesselDesignStore.ToJson(VesselDesignStore.FromJson(planOut))!=planOut) throw new InvalidOperationException("plano inestable");
facts.Add(new {name="design-windows.json",ids=plan.Parts.Select(p=>p.Definition.Id).ToArray(),input=Hash(planRaw),normalized=Hash(planOut)});
Console.Error.WriteLine($"Runtime ejecutado: {Environment.Version}");
Console.WriteLine(JsonSerializer.Serialize(facts));
