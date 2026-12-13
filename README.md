# Bentrix SDK for .NET

The .NET client of [Bentrix](https://bentrix.net) — charts, a replay laboratory and trading through your own MetaTrader — for a program or an agent.

It finds the Bentrix running on this computer through the agents folder Bentrix writes at every start, pairs with it under the name you give — the name you see in ☰ › Settings › **Agents**, where the pairing's permissions are set — and calls every tool of Bentrix's capability catalogue over MCP. Nothing is typed: no address, no key.

The client is generated from the catalogue of the Bentrix release it came with, and checks when it connects that the running Bentrix serves the same major version.

## What you need

The .NET SDK 8 or later, and Bentrix open on the same computer.

## Install

Everything is the one package `Bentrix` on NuGet - the client of a running Bentrix and the engine in your own process:

```bash
dotnet new console -o MyAgent
cd MyAgent
dotnet add package Bentrix
```

Or from a clone of this repository, by reference: `dotnet add reference ../bentrix-dotnet/src/Bentrix/Bentrix.csproj`.

## Connect

```csharp
using Bentrix.Mcp;

using var b = await BentrixClient.ConnectAsync("my-agent");
var state = await b.Workspace.GetStateAsync();
var bench = state!["laboratories"]![0]!["benches"]![0]!["uri"]!.GetValue<string>();
var p = bench.Replace("bentrix://", "").Split('/');
var book = await b.Trade.BookAsync(p[0], p[1], p[3]);
Console.WriteLine(book!["positions"]!.AsArray().Count);
```

A workbench as one object: its orders, its book, its clock.

```csharp
var bench = await Bench.OpenAsync(b);
var answer = await bench.BuyAsync(0.1, sl: 2300.0);
Console.WriteLine(answer.Ok ? answer.Outcome : answer.Reason);
await bench.StepAsync(interval: "H1");
Console.WriteLine((await bench.GetPositionsAsync()).Count);
```

`BentrixClient.ConnectAsync(key: "bxk_...")` - or `BENTRIX_AGENT_KEY` - presents a key made on this computer (Settings › Agents › Add an agent, or one made on your account page): the key is the bearer, nothing is paired and `local.secret` is not read. Keep a key in your own secret store, never in a repository; it is the whole of the agent's access, and Settings › Agents lists it, narrows it and revokes it.

A key made on **another** computer (`bxr_...`, from that computer's Settings › Agents › Add an agent) goes through the engine library, `libbentrix`, which Bentrix's installer puts in its folder (`BENTRIX_FFI` names the file and `BENTRIX_FFI_DIR` its folder, if it is elsewhere): the library opens a sealed link to that computer and this client talks to it through a door on this one, so no application needs to run here. The same `key` argument and `BENTRIX_AGENT_KEY` carry it; the link ends with the process.

## The engine in your own process

The same package's `Bentrix.Local` and the Gym's `TradingEnv` run Bentrix's engine inside your program, with no window.

The engine is Bentrix's own library, `libbentrix`, which Bentrix's installer puts in its folder (`%LOCALAPPDATA%\Programs\BENTRIX\libbentrix.dll` on Windows) and the binding finds there; `BENTRIX_FFI` (the file) or `BENTRIX_FFI_DIR` (its folder) names another. It runs for a computer signed in to Bentrix with Plus or Pro; with Free, connect to the running application as above.

## Changes

**0.3.906** - the .NET client follows .NET's own naming and a workbench answers records. Every old name stays for one release as a method marked `[Obsolete]` that names its successor, and compiles with a warning; what does not compile is listed first.

Breaks:

- A workbench's reads answer records, and the old names answer them too: `Positions()` and `GetPositionsAsync()` are `Task<IReadOnlyList<Position>>` (the old one was `Task<JsonArray>`), `Orders`, `Deals` and `Events` (and their `Get...Async` names) are `Task<IReadOnlyList<Order>>`, `Task<IReadOnlyList<Deal>>` and `Task<IReadOnlyList<Event>>`, `Account` `Task<Account>`, `Quote` `Task<Quote?>` (null before the first tick), `Step` `Task<Candle?>` (null where the clock moves no further; it was `Task<JsonObject?>`) and `Bars` `Task<IReadOnlyList<Candle>>` (it was the rows as a `JsonArray`). A caller that held the answer as a `JsonArray` or `JsonNode` stops compiling, and the warning does not help it. A record is a sealed class of read-only properties in .NET's case (`position.PriceOpen`); a field the engine may leave out is nullable, a number it did not answer is `NaN`; an enumerated word is an enum whose first member is `Unknown`, with `ToWire()` back to the engine's text. `Modify` and `Close` take a `Position` or an `Order` as well as a ticket.
- `IDoor.CallAsync` replaces `IDoor.Call`: a door you wrote implements the new name (a default `Call` stays beside it, `[Obsolete]`).
- The application's catalogue is on a new major line (5; it was 4), and a client refuses an application on another major line (`VerifyCatalogueAsync`): install the package that matches the application. In the new line a few arguments of `marketwatch_set_view`, `settings_set` and `settings_get` that served a market view Bentrix no longer offers were removed; the methods this SDK generates follow, and the application refuses a removed argument.

Still works for one release, with a warning:

- Every method that returns a `Task` ends in `Async`: `BuyAsync`, `CallAsync`, `CallJobAsync`, `ReadResourceAsync`, `VerifyCatalogueAsync`, `Bench.OpenAsync`, and `FillsGetAsync` for every generated tool. A workbench's reads are `Get...Async` (`GetPositionsAsync`, `GetAccountAsync`, `GetMarketsAsync`). The scenario, copy, forecast and output builders' `Task` methods too (`CreateAsync`, `PutAsync`, ...). The old name of each is `[Obsolete("Use ...")]`.
- A ticket is a `long`, a `Position` or an `Order`; a moment is a `long` of milliseconds or a `DateTimeOffset`; a pending order's kind and a preview's side are `OrderKind` and `Side` (the old `object` and `string` overloads are the `[Obsolete]` ones).

New: a `Client` is `IAsyncDisposable`; `ConnectAsync` and `Discovery.DiscoverAsync` take a `key` (or read `BENTRIX_AGENT_KEY`): the key is the bearer and nothing is paired, and a key for another computer (`bxr_...`) is carried by the engine library's link; `ConnectAsync` follows the account's agents folder when a signed-in Bentrix points at it (`Discovery.CurrentAgentsDir()`).

## Documentation

Every method, its arguments, the permission it needs and what it answers: **https://bentrix.net/en/docs/sdk/csharp/**

## Licence

MIT — see [LICENSE](https://github.com/bentrixhq/bentrix-dotnet/blob/main/LICENSE). It covers this source code only: Bentrix's engine library (`libbentrix`) and the Bentrix application are Bentrix's own, under their own terms.
