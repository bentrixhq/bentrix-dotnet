// The C# client's names (the review's X-5 and the Async guard): every public method that returns a Task ends in Async, unless it is the old spelling kept for one release, which is marked
// [Obsolete("Use X.")] and names a method that exists; a workbench takes a ticket, a moment and an enumerated word in their own types; and an old name calls what its successor calls and answers
// what it answers. Reflection reads the built assembly, so the census cannot disagree with the code.
//
// Mutations, each red: BuyAsync's "order_market" left as another tool (the calls part); the [Obsolete] removed from Bench.Buy (the census); a forwarder naming a method that does not exist;
// (2026-12-12) Operations 353 -> 352 (the generated half names its three numbers), and Bench's expected (48, 34) -> (48, 35) (the hand-written half names the type).
#pragma warning disable CS0618
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bentrix.Mcp;

var failed = 0;
void Check(bool c, string what)
{
    if (!c)
    {
        Console.WriteLine("FAIL: " + what);
        failed++;
    }
}

const string Uri = "bentrix://lab/x/bench/y";

// A door that answers what a workbench's walk asks, and keeps what it was asked.
var door = new Door();
Bench Fresh() => new(door, Uri, "walk", false);

// ---- an old name calls what its successor calls and answers what it answers ----
async Task<(string Calls, string Answer)> Run(Func<Task<object?>> act)
{
    door.Asked.Clear();
    var answer = await act();
    return (string.Join("\n", door.Asked), answer switch { null => "null", Answer a => a.Raw?.ToJsonString() ?? "", JsonNode n => n.ToJsonString(), System.Collections.IEnumerable e and not string => string.Join(",", e.Cast<object?>().Select(x => x?.ToString())), var o => o.ToString() ?? "" });
}

async Task Same(string what, Func<Task<object?>> old, Func<Task<object?>> now)
{
    var a = await Run(old);
    var b = await Run(now);
    Check(a.Calls.Length > 0 && a == b, $"{what}: the old name and the new one differ:\n{a}\n--\n{b}");
}

await Same("buy", async () => await Fresh().Buy(0.1, sl: 1.5), async () => await Fresh().BuyAsync(0.1, sl: 1.5));
await Same("sell", async () => await Fresh().Sell(0.2, tp: 9.0), async () => await Fresh().SellAsync(0.2, tp: 9.0));
await Same("modify by a ticket", async () => await Fresh().Modify(7L, sl: 2.5), async () => await Fresh().ModifyAsync(7L, sl: 2.5));
var position = Position.From(JsonNode.Parse("""{"ticket":7,"symbol":"XAUUSD","side":"buy","volume":0.1}"""));
var order = Order.From(JsonNode.Parse("""{"ticket":7,"kind":"buy_limit","volume":0.1}"""));
await Same("modify by a position", async () => await Fresh().Modify(position, sl: 2.5), async () => await Fresh().ModifyAsync(position, sl: 2.5));
await Same("modify by an order", async () => await Fresh().Modify(order, sl: 2.5), async () => await Fresh().ModifyAsync(order, sl: 2.5));
await Same("close", async () => await Fresh().Close(7L), async () => await Fresh().CloseAsync(7L));
await Same("cancel", async () => await Fresh().Cancel(order), async () => await Fresh().CancelAsync(order));
await Same("advance by a number", async () => await Fresh().Advance(5L), async () => await Fresh().AdvanceAsync(5L));
await Same("advance by a moment", async () => await Fresh().Advance(DateTimeOffset.FromUnixTimeMilliseconds(5)), async () => await Fresh().AdvanceAsync(DateTimeOffset.FromUnixTimeMilliseconds(5)));
await Same("rewind", async () => await Fresh().Rewind(3L, undoDeals: true), async () => await Fresh().RewindAsync(3L, undoDeals: true));
await Same("pending by a word", async () => await Fresh().Pending("buy_limit", 1.0, 0.1), async () => await Fresh().PendingAsync(OrderKind.BuyLimit, 1.0, 0.1));
await Same("preview by a word", async () => await Fresh().Preview("sell", 0.1), async () => await Fresh().PreviewAsync(Side.Sell, 0.1));
await Same("positions", async () => await Fresh().Positions(), async () => await Fresh().GetPositionsAsync());
await Same("orders", async () => await Fresh().Orders(), async () => await Fresh().GetOrdersAsync());
await Same("account", async () => await Fresh().Account(), async () => await Fresh().GetAccountAsync());
await Same("markets", async () => await Fresh().Markets(), async () => await Fresh().GetMarketsAsync());
await Same("open", async () => await Bench.Open(door), async () => await Bench.OpenAsync(door));

// The new names call the tools the table names, with the arguments it says.
var bought = await Run(async () => await Fresh().BuyAsync(0.1, sl: 1.5));
Check(bought.Calls.Contains("order_market {") && bought.Calls.Contains("\"side\":\"buy\"") && bought.Calls.Contains("\"volume\":0.1") && bought.Calls.Contains("\"sl\":1.5"), "BuyAsync sends a market buy: " + bought.Calls);
var pending = await Run(async () => await Fresh().PendingAsync(OrderKind.BuyLimit, 1.0, 0.1));
Check(pending.Calls.Contains("order_pending {") && pending.Calls.Contains("\"kind\":\"buy_limit\""), "PendingAsync sends the word: " + pending.Calls);
var moved = await Run(async () => await Fresh().AdvanceAsync(DateTimeOffset.FromUnixTimeMilliseconds(5)));
Check(moved.Calls.Contains("replay_seek {") && moved.Calls.Contains("\"to_ms\":5") && moved.Answer == "5", "AdvanceAsync seeks to the moment: " + moved.Calls + " / " + moved.Answer);

// A typed ticket is the same call as a number; a moment is its milliseconds; a word is its wire text.
var byNumber = await Run(async () => await Fresh().ModifyAsync(7L, sl: 2.5));
var byRecord = await Run(async () => await Fresh().ModifyAsync(position, sl: 2.5));
Check(byNumber.Calls == byRecord.Calls && byNumber.Calls.Contains("\"ticket\":7"), "a position stands in for its ticket: " + byRecord.Calls);
var sold = await Run(async () => await Fresh().PreviewAsync(Side.Sell, 0.1));
Check(sold.Calls.Contains("\"side\":\"sell\""), "an enumerated word is written as the engine writes it: " + sold.Calls);

// The door's own old name: an implementation of CallAsync answers a call to Call.
door.Asked.Clear();
var viaOld = await ((IDoor)door).Call("get_state");
Check(viaOld?["engine"]?.GetValue<string>() == "mounted" && door.Asked.Count == 1 && door.Asked[0].StartsWith("get_state "), "IDoor.Call answers through CallAsync");

// ---- the client's own old names, over a server that echoes what it was asked ----
using var listener = new System.Net.HttpListener();
var port = System.Net.Sockets.TcpListener.Create(0);
port.Start();
var free = ((System.Net.IPEndPoint)port.LocalEndpoint).Port;
port.Stop();
listener.Prefixes.Add($"http://127.0.0.1:{free}/");
listener.Start();
var served = Task.Run(async () =>
{
    while (listener.IsListening)
    {
        System.Net.HttpListenerContext c;
        try { c = await listener.GetContextAsync(); } catch { return; }
        using var reader = new StreamReader(c.Request.InputStream);
        var rpc = JsonNode.Parse(await reader.ReadToEndAsync())!;
        var method = rpc["method"]!.GetValue<string>();
        var asked = rpc["params"]!["name"]?.GetValue<string>() ?? rpc["params"]!["uri"]?.GetValue<string>() ?? "";
        JsonNode result = method == "resources/read"
            ? new JsonObject { ["contents"] = new JsonArray(new JsonObject { ["text"] = new JsonObject { ["read"] = asked }.ToJsonString() }) }
            : new JsonObject { ["structuredContent"] = new JsonObject { ["tool"] = asked, ["catalogue_version"] = GeneratedCatalogue.Version } };
        var body = System.Text.Encoding.UTF8.GetBytes(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = rpc["id"]!.DeepClone(), ["result"] = result }.ToJsonString());
        c.Response.ContentType = "application/json";
        await c.Response.OutputStream.WriteAsync(body);
        c.Response.Close();
    }
});
using (var client = new BentrixClient($"http://127.0.0.1:{free}/", "tok"))
{
    var oldCall = await client.Call("some_tool");
    var newCall = await client.CallAsync("some_tool");
    Check(oldCall?["tool"]?.GetValue<string>() == "some_tool" && newCall?["tool"]?.GetValue<string>() == "some_tool", "Client.Call and CallAsync ask the same tool: " + oldCall?.ToJsonString() + " / " + newCall?.ToJsonString());
    var oldRead = await client.ReadResource("bentrix://a/b");
    Check(oldRead?["read"]?.GetValue<string>() == "bentrix://a/b" && (await client.ReadResourceAsync("bentrix://a/b"))?["read"]?.GetValue<string>() == "bentrix://a/b", "Client.ReadResource and ReadResourceAsync read the same resource");
    var oldJob = await client.CallJob("long_tool");
    Check(oldJob.Handle is null, "Client.CallJob answers a Job");
    Check(await client.VerifyCatalogue() == GeneratedCatalogue.Version && await client.VerifyCatalogueAsync() == GeneratedCatalogue.Version, "Client.VerifyCatalogue and VerifyCatalogueAsync");
    // A generated tool: the old name and the new one ask the same.
    var oldGen = await client.Workspace.GetState();
    var newGen = await client.Workspace.GetStateAsync();
    Check(oldGen?["tool"]?.GetValue<string>() == "get_state" && newGen?["tool"]?.GetValue<string>() == "get_state", "a generated tool: the old name and the new one");
    await using var scoped = new BentrixClient($"http://127.0.0.1:{free}/", "tok");
}
listener.Stop();
await served;

// ---- the census, by reflection ----
// **What the two numbers are made of.** A method that returns a Task and is not an old spelling is an *Async* method; an old spelling is a [Obsolete] forwarder. The generated half (the
// *Api classes of Generated.cs, written from the catalogue by bentrix-capabilities) gives every catalogue operation, every resource and every resource that also reads a workbench object its
// Async method and its old spelling, one each. The hand-written half is listed type by type below. When a number moves, the failure names the type or the half that moved.
const int Operations = 353; // the catalogue's operations (Generated.cs: the CallAsync and CallJobAsync methods), catalogue 5.0.0
const int Resources = 20; // its resources, read with ReadResourceAsync
const int WorkbenchReads = 9; // the resources that name a workbench, each read a second time of a workbench object
var assembly = typeof(Bench).Assembly;
var types = assembly.GetExportedTypes().Where(t => t.Namespace == "Bentrix.Mcp" && !typeof(Delegate).IsAssignableFrom(t)).ToList();
var counted = new SortedDictionary<string, (int Asked, int Obsolete)>();
foreach (var t in types)
{
    var asked = 0;
    var obsolete = 0;
    var methods = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName).ToList();
    foreach (var m in methods)
    {
        var returnsTask = m.ReturnType == typeof(Task) || (m.ReturnType.IsGenericType && m.ReturnType.GetGenericTypeDefinition() == typeof(Task<>));
        var attribute = m.GetCustomAttribute<ObsoleteAttribute>();
        if (attribute is not null)
        {
            obsolete++;
            // The old spelling names the method that replaces it, and that method exists on the same type.
            var named = attribute.Message?.Replace("Use ", "").TrimEnd('.') ?? "";
            Check(methods.Any(x => x.Name == named && x.GetCustomAttribute<ObsoleteAttribute>() is null), $"{t.Name}.{m.Name} says use {named}, which does not exist");
            continue;
        }
        if (returnsTask)
        {
            asked++;
            Check(m.Name.EndsWith("Async", StringComparison.Ordinal), $"{t.Name}.{m.Name} returns a Task and does not end in Async");
        }
        if (t == typeof(Bench) && m.Name != "Equals")
        {
            Check(!m.GetParameters().Any(p => p.ParameterType == typeof(object)), $"Bench.{m.Name} takes an object");
        }
    }
    if (asked + obsolete > 0)
    {
        counted[t.Name] = (asked, obsolete);
    }
}

// The generated half: one Async method and one old spelling for each of the catalogue's operations, resources and workbench reads.
var generated = counted.Where(k => k.Key.EndsWith("Api", StringComparison.Ordinal)).ToList();
foreach (var k in generated)
{
    Check(k.Value.Asked == k.Value.Obsolete, $"{k.Key} has {k.Value.Asked} Async methods and {k.Value.Obsolete} old spellings: each generated method keeps its old name");
}
var generatedAsked = generated.Sum(k => k.Value.Asked);
var generatedObsolete = generated.Sum(k => k.Value.Obsolete);
const int Expected = Operations + Resources + WorkbenchReads;
Check(generatedAsked == Expected && generatedObsolete == Expected, $"the generated half has {generatedAsked} Async methods and {generatedObsolete} old spellings; the catalogue's {Operations} operations + {Resources} resources + {WorkbenchReads} workbench reads make {Expected} of each (catalogue {GeneratedCatalogue.Version}: a catalogue that gained or lost a capability moves this)");

// The hand-written half, type by type (Bench's are written from the Bench table; the rest by hand or from the registries of forecasts, outputs and scenarios).
var handWritten = new SortedDictionary<string, (int Asked, int Obsolete)>
{
    ["Bench"] = (48, 34),
    ["BentrixClient"] = (1, 0),
    ["Client"] = (4, 4),
    ["Copy"] = (3, 3),
    ["Discovery"] = (2, 0),
    ["Forecast"] = (3, 3),
    ["IDoor"] = (1, 1),
    ["Job"] = (3, 0),
    ["LocalDoor"] = (1, 0),
    ["Output"] = (3, 3),
    ["Scenario"] = (2, 2),
    ["ScenarioSet"] = (2, 2),
    ["Space"] = (2, 2),
};
var read = counted.Where(k => !k.Key.EndsWith("Api", StringComparison.Ordinal)).ToDictionary(k => k.Key, k => k.Value);
var differ = handWritten.Keys.Union(read.Keys).Where(n => !(handWritten.GetValueOrDefault(n) == read.GetValueOrDefault(n))).OrderBy(n => n).Select(n => $"{n} read {read.GetValueOrDefault(n)} expected {handWritten.GetValueOrDefault(n)}").ToList();
Check(differ.Count == 0, "the hand-written types' (Async, old spellings) differ: " + string.Join("; ", differ));
// The Client's own, by name.
foreach (var pair in new[] { ("Call", "CallAsync"), ("CallJob", "CallJobAsync"), ("ReadResource", "ReadResourceAsync"), ("VerifyCatalogue", "VerifyCatalogueAsync") })
{
    var old = typeof(Client).GetMethod(pair.Item1);
    Check(old?.GetCustomAttribute<ObsoleteAttribute>()?.Message == $"Use {pair.Item2}." && typeof(Client).GetMethod(pair.Item2) is not null, $"Client.{pair.Item1} is not the old spelling of {pair.Item2}");
}
Check(typeof(IAsyncDisposable).IsAssignableFrom(typeof(Client)), "a Client is IAsyncDisposable");

Console.WriteLine(failed == 0 ? "PASS" : $"{failed} failed");
return failed == 0 ? 0 : 1;

sealed class Door : IDoor
{
    public List<string> Asked { get; } = new();

    public Task<JsonNode?> CallAsync(string name, IDictionary<string, object?>? args = null, CancellationToken ct = default)
    {
        Asked.Add(name + " " + JsonSerializer.Serialize(args?.Where(kv => kv.Value is not null).OrderBy(kv => kv.Key, StringComparer.Ordinal).ToDictionary(kv => kv.Key, kv => kv.Value)));
        JsonNode? answer = name switch
        {
            "get_state" => JsonNode.Parse("""{"engine":"mounted","laboratories":[{"benches":[{"uri":"bentrix://lab/x/bench/y","name":"walk"}]}]}"""),
            "resource_read" when args is not null && args["uri"] is string u && u.EndsWith("/book") => JsonNode.Parse("""{"positions":[{"ticket":7,"side":"buy","volume":0.1}],"orders":[{"ticket":8,"kind":"buy_limit","volume":0.1}]}"""),
            "resource_read" when args is not null && args["uri"] is string u && u.EndsWith("/account") => JsonNode.Parse("""{"balance":10000,"equity":10000}"""),
            "resource_read" => JsonNode.Parse("""{"engine":"mounted","markets":["XAUUSD"]}"""),
            "replay_seek" => JsonNode.Parse("""{"cursor_ms":5}"""),
            _ => JsonNode.Parse("""{"outcome":"sent"}"""),
        };
        return Task.FromResult(answer);
    }
}
