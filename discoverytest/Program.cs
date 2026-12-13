// A signed-in Bentrix is found with no argument (F-1, 2026-12-03): the pointer at the well-known folder names the account's folder;
// CurrentAgentsDir follows it only while its process lives and the folder holds an endpoint file.
//
// Mutation: CurrentAgentsDir returning its argument -> the second check red.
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

var d = Path.Combine(Path.GetTempPath(), "bx-cs-disc-" + Environment.ProcessId);
var wellKnown = Path.Combine(d, "BENTRIX", "agents");
var account = Path.Combine(d, "BENTRIX", "workspace", "accounts", "c2474b6b928b71f5", "agents");
Directory.CreateDirectory(wellKnown);
Directory.CreateDirectory(account);
var pointer = Path.Combine(wellKnown, Discovery.PointerFile);
string Pointer(string folder, int pid) => System.Text.Json.JsonSerializer.Serialize(new { folder, pid });
File.WriteAllText(pointer, Pointer(account, Environment.ProcessId));
Check(Discovery.CurrentAgentsDir(wellKnown) == wellKnown, "the folder holds no endpoint file");
File.WriteAllText(Path.Combine(account, Discovery.EndpointFile), "{}");
Check(Discovery.CurrentAgentsDir(wellKnown) == account, "the pointer was not followed");
File.WriteAllText(pointer, "not json");
Check(Discovery.CurrentAgentsDir(wellKnown) == wellKnown, "a pointer that does not read");
File.Delete(pointer);
Check(Discovery.CurrentAgentsDir(wellKnown) == wellKnown, "no pointer");
// A key is the bearer and pairs with nothing: with an endpoint file and NO local.secret, DiscoverAsync answers the key (BENTRIX_AGENT_KEY) as the token; a blank one
// is none, and then it pairs - and there is no secret here.
//
// Mutation: DiscoverAsync pairing though it holds a key -> the first check red (it throws for the missing local.secret).
{
    var keyed = Path.Combine(d, "keyed");
    Directory.CreateDirectory(keyed);
    File.WriteAllText(Path.Combine(keyed, Discovery.EndpointFile), System.Text.Json.JsonSerializer.Serialize(new { url = "http://127.0.0.1:1/mcp", pid = Environment.ProcessId }));
    Environment.SetEnvironmentVariable("BENTRIX_AGENT_KEY", "bxk_env");
    var (url, token) = await Discovery.DiscoverAsync(keyed);
    Check(url == "http://127.0.0.1:1/mcp" && token == "bxk_env", "the environment's key was not the token");
    var (_, explicitToken) = await Discovery.DiscoverAsync(keyed, null, default, "bxk_7_given");
    Check(explicitToken == "bxk_7_given", "an explicit key did not win over the environment");
    Environment.SetEnvironmentVariable("BENTRIX_AGENT_KEY", "   ");
    var threw = false;
    try { await Discovery.DiscoverAsync(keyed); } catch (Exception) { threw = true; }
    Check(threw, "a blank key paired (it should have asked for the missing local.secret)");
    Environment.SetEnvironmentVariable("BENTRIX_AGENT_KEY", null);
}
// A key for another computer goes to the engine library's link and never becomes a bearer: there is no application on this computer here (no endpoint file), and the door the library
// answers is what comes back. **Written for a stand-in, run against it and nothing else**: sdk/c/linkstub.c (the library's two link doors, a fixed door, a log of what it was told),
// which DiscoveryTest.csproj builds beside this program; a REAL libbentrix refuses the fake key. Whatever BENTRIX_FFI and BENTRIX_FFI_DIR the caller has set, they are replaced here by the
// stand-in's, or - where it could not be built (Windows, no C compiler) - emptied, and the checks say they were not run: a library of the machine's own never gets in.
//
// Mutation: DiscoverAsync reading the endpoint before it looks at the key's kind -> the first check red (NotRunningException). And the pin below taken out (the caller's variable read again)
// with a real libbentrix named -> the checks of a key for another computer red.
var stubFile = OperatingSystem.IsMacOS() ? "libbentrix.dylib" : "libbentrix.so";
var stubFolder = Path.Combine(AppContext.BaseDirectory, "linkstub");
var stubbed = !OperatingSystem.IsWindows() && File.Exists(Path.Combine(stubFolder, stubFile));
var stubLog = Path.Combine(d, "stub.log");
Environment.SetEnvironmentVariable("BENTRIX_FFI", null);
Environment.SetEnvironmentVariable("BENTRIX_FFI_DIR", stubbed ? stubFolder : null);
Environment.SetEnvironmentVariable("BX_STUB_LOG", stubbed ? stubLog : null);
if (stubbed)
{
    // .NET keeps its own copy of the environment: the stand-in's native `getenv` sees only what the C library was told.
    Libc.SetEnv("BX_STUB_LOG", stubLog, 1);
    var rk = "bxr_" + new string('A', 135);
    Environment.SetEnvironmentVariable("BENTRIX_AGENT_KEY", "");
    var door = await Discovery.DiscoverAsync(Path.Combine(d, "nowhere"), null, default, "  " + rk);
    Check(door.Url == "http://127.0.0.1:9/mcp" && door.Token == "door-token", "a key for another computer was not carried by the link");
    Environment.SetEnvironmentVariable("BENTRIX_AGENT_KEY", rk);
    var envDoor = await Discovery.DiscoverAsync(Path.Combine(d, "nowhere"));
    Check(envDoor.Url == "http://127.0.0.1:9/mcp" && envDoor.Token == "door-token", "the environment's key for another computer was not carried by the link");
    Check(File.Exists(stubLog), "the stand-in wrote no log: the library it stood in for was not the one loaded");
    if (File.Exists(stubLog))
    {
        var text = File.ReadAllText(stubLog);
        Check(text.Split("opened " + rk).Length == 3, "the key did not reach the link whole, twice");
    }
    Environment.SetEnvironmentVariable("BENTRIX_AGENT_KEY", null);
}
else
{
    Console.WriteLine("note: the stand-in for the engine library was not built (Windows, or no C compiler), the checks of a key for another computer were not run");
}
Directory.Delete(d, true);
Console.WriteLine(failed == 0 ? "ok" : failed + " failed");
return failed == 0 ? 0 : 1;

static class Libc
{
    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "setenv")]
    public static extern int SetEnv(string name, string value, int overwrite);
}
