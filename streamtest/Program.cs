// A stream ends on a rewind with its cursor and asks again while Bentrix is busy; this computer is dialled past a proxy of the environment's; and a call out
// of time says it may have been carried out (2026-12-24).
//
// Mutations, each red: the page's rewound not read; the busy answer not asked again; Dial answering a plain HttpClient; the time-out left as a cancel.
using System.Net;
using System.Net.Sockets;
using System.Text;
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

// A proxy that would refuse everything it is handed, named in the environment before the first client is made.
var proxy = new TcpListener(IPAddress.Loopback, 0);
proxy.Start();
Environment.SetEnvironmentVariable("NO_PROXY", null);
Environment.SetEnvironmentVariable("no_proxy", null);
Environment.SetEnvironmentVariable("http_proxy", $"http://127.0.0.1:{((IPEndPoint)proxy.LocalEndpoint).Port}");

const string Busy = """{"isError":true,"content":[{"type":"text","text":"later"}],"_meta":{"bentrix/machine":"busy"}}""";
var pages = new Queue<string>(new[]
{
    Busy,
    """{"structuredContent":{"items":[1],"next":"c1"}}""",
    """{"structuredContent":{"items":[2],"next":"c0","rewound":true}}""",
    """{"structuredContent":{"items":[3],"next":"c3"}}""",
});
var port = FreePort();
using var server = new HttpListener();
server.Prefixes.Add($"http://127.0.0.1:{port}/");
server.Start();
_ = Task.Run(async () =>
{
    while (true)
    {
        var x = await server.GetContextAsync();
        var asked = JsonNode.Parse(await new StreamReader(x.Request.InputStream).ReadToEndAsync())!;
        if (asked["params"]!["name"]!.GetValue<string>() == "order_market")
        {
            continue; // never answered
        }
        var data = Encoding.UTF8.GetBytes($$"""{"jsonrpc":"2.0","id":{{asked["id"]}},"result":{{pages.Dequeue()}}}""");
        x.Response.ContentType = "application/json";
        x.Response.OutputStream.Write(data);
        x.Response.Close();
    }
});

var client = new BentrixClient($"http://127.0.0.1:{port}/mcp", "t", TimeSpan.FromSeconds(3));
var got = new List<int>();
try
{
    await foreach (var item in client.Watch("bentrix://x", timeoutMs: 1000))
    {
        got.Add(item!.GetValue<int>());
        if (got.Count == 3)
        {
            break;
        }
    }
    Check(false, "the stream went on after the rewind: " + string.Join(",", got));
}
catch (RewoundException e)
{
    Check(e.Cursor == "c0", "the rewind's cursor: " + e.Cursor);
}
catch (Exception e)
{
    Check(false, "the stream ended with " + e.GetType().Name + ": " + e.Message);
}
Check(got.Count == 2, "the items before the rewind: " + string.Join(",", got));
Check(!proxy.Pending(), "a request for this computer went to the proxy");
try
{
    await new BentrixClient($"http://127.0.0.1:{port}/mcp", "t", TimeSpan.FromMilliseconds(200)).CallAsync("order_market");
    Check(false, "a call nobody answered was answered");
}
catch (TimeoutException e)
{
    Check(e.Message.Contains("may have been carried out"), e.Message);
}
catch (Exception e)
{
    Check(false, "a call out of time ended with " + e.GetType().Name);
}
Console.WriteLine(failed == 0 ? "ok" : failed + " failed");
return failed == 0 ? 0 : 1;

static int FreePort()
{
    var l = new TcpListener(IPAddress.Loopback, 0);
    l.Start();
    var p = ((IPEndPoint)l.LocalEndpoint).Port;
    l.Stop();
    return p;
}
