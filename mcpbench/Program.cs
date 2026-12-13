// The C# Bench's walk against a running Bentrix (bentrix --serve over a practice tape): the common tasks - a refusal
// read as an answer, a step, a buy with a stop and a target, a modify, a part closed, CloseAll, the account and the
// deals - through Bench.cs, the layer generated from the Bench table. What it saw is printed as JSON for
// sdk/python/tests/test_bench.py, which holds it to the engine's own walk over the same tape.
//
//   LOCALAPPDATA=<the serve's> dotnet run --project sdk/csharp/mcpbench              (a running Bentrix)
//   BENTRIX_PRACTICE=<a practice folder> dotnet run --project sdk/csharp/mcpbench    (the engine in this process)

using System.Text.Json.Nodes;
using Bentrix.Mcp;

static void Check(bool held, string what)
{
    if (!held)
    {
        throw new BentrixException($"FAILED: {what}");
    }
}


try
{
    // One walk, either door: the engine in this process over a practice folder, or the running Bentrix.
    var practice = Environment.GetEnvironmentVariable("BENTRIX_PRACTICE");
    using var local = string.IsNullOrEmpty(practice) ? null : new global::Bentrix.Local(Path.Combine(practice, "ws"), Path.Combine(practice, "store"));
    using var b = local is null ? await BentrixClient.ConnectAsync("dotnet-bench") : null;
    var bench = await Bench.OpenAsync(local is null ? b! : new LocalDoor(local));
    var markets = await bench.GetMarketsAsync();
    Check(markets.Count == 1 && markets[0] == "XAUUSD", $"the markets: {string.Join(",", markets)}");
    var refused = await bench.BuyAsync(0.001);
    Check(!refused.Ok && refused.Kind == "volume_out_of_range", $"the refusal: {refused.Raw}");
    Check(refused.Reason is not null && refused.Remedy!.Contains("volume_min") && refused.Docs!.EndsWith("go/concept.volume/"), $"the refusal's words: {refused.Raw}");
    var first = await bench.StepAsync(interval: "H1");
    Check(first is not null && first.Time > 0 && first.Close > 0, $"the first step: {first?.Time}");
    var group = await bench.GroupAsync("walk");
    Check(group is not null && group.ToString() == "1", $"a group's number: {group}");
    var closed = await bench.GetBarsAsync(interval: "H1", limit: 5);
    Check(closed.Count == 1 && closed[0].Time == first!.Time, $"the closed candles: {closed.Count}");
    var q = await bench.GetQuoteAsync();
    Check(q is not null && q.Ask > q.Bid, $"the quote: {q?.Bid}/{q?.Ask}");
    var sl = Math.Round(q!.Ask - 30.0, MidpointRounding.ToEven);
    var tp = Math.Round(q.Ask + 30.0, MidpointRounding.ToEven);
    Check((await bench.BuyAsync(0.1, sl: sl, tp: tp)).Ok, "the buy");
    await bench.StepAsync(interval: "H1");
    var positions = await bench.GetPositionsAsync();
    Check(positions.Count == 1, $"the positions: {positions.Count}");
    var position = positions[0];
    Check(position.Side == Side.Buy && position.Volume == 0.1 && position.Sl == sl && position.Tp == tp, $"the position: {position.Ticket}");
    Check((await bench.ModifyAsync(position, sl: sl + 5.0)).Ok, "the modify");
    var moved = (await bench.GetPositionsAsync())[0];
    Check(moved.Sl == sl + 5.0 && moved.Tp == tp, $"only what was named changes: {moved.Sl}/{moved.Tp}");
    Check((await bench.CloseAsync(moved, lots: 0.04)).Ok, "the part closed");
    await bench.StepAsync(interval: "H1");
    var rest = (await bench.GetPositionsAsync())[0];
    Check(rest.Volume == 0.06, $"the rest: {rest.Volume}");
    Check((await bench.CloseAllAsync()).Ok, "CloseAll");
    await bench.StepAsync(interval: "H1");
    Check((await bench.GetPositionsAsync()).Count == 0, "a position stayed");
    // A resting order, read typed, then cancelled: the book is empty again.
    Check((await bench.PendingAsync(OrderKind.BuyLimit, Math.Round(q.Bid - 20, MidpointRounding.ToEven), 0.1)).Ok, "the pending order");
    var resting = await bench.GetOrdersAsync();
    Check(resting.Count == 1 && resting[0].Kind == OrderKind.BuyLimit && resting[0].Volume == 0.1 && resting[0].Price == Math.Round(q.Bid - 20, MidpointRounding.ToEven) && resting[0].Ticket > 0, $"the resting order: {resting.Count}");
    Check((await bench.CancelAsync(resting[0])).Ok && (await bench.GetOrdersAsync()).Count == 0, "the order cancelled");
    var nothing = await bench.CloseAllAsync();
    Check(nothing.Ok && nothing.Raw?["closed"]?.GetValue<long>() == 0, $"CloseAll with nothing open: {nothing.Raw}");
    var account = await bench.GetAccountAsync();
    Check(account.Equity == account.Balance && account.Balance != 10000.0, $"the account: {account.Equity}/{account.Balance}");
    var deals = await bench.GetDealsAsync();
    // Every record kind read typed: no field the walk's own state fills is missing (absent reads as NaN or none, never 0).
    Check(!double.IsNaN(account.Balance) && !double.IsNaN(account.Equity) && !double.IsNaN(account.Margin) && !double.IsNaN(account.FreeMargin), "the account's numbers");
    Check(deals.Count > 0 && deals.All(d => d.Ticket > 0 && d.Price > 0 && d.Volume > 0 && d.TimeMs > 0 && !double.IsNaN(d.Profit) && !double.IsNaN(d.Commission) && !double.IsNaN(d.Swap) && d.Symbol == "XAUUSD" && d.Side != Side.Unknown && d.Entry != DealEntry.Unknown), "the deals' fields");
    var log = await bench.GetEventsAsync();
    Check(log.Count > 0 && log.All(e => e.Seq >= 0 && e.TimeMs > 0 && e.Type.Length > 0), "the events' fields");
    Check(position.Ticket > 0 && position.PriceOpen > 0 && position.PriceCurrent > 0 && position.OpenedMs > 0 && !double.IsNaN(position.Commission) && !double.IsNaN(position.Swap) && !double.IsNaN(position.Profit) && position.Symbol == "XAUUSD", "the position's fields");
    Check(q.Bid > 0 && q.Ask > 0 && q.Digits > 0 && q.AtMs > 0 && first!.Volume >= 0 && first.Open > 0 && first.High > 0 && first.Low > 0, "the quote's and the candle's fields");
    var entries = deals.Select(d => d.Entry).ToList();
    Check(entries.Count(e => e == DealEntry.In) == 1 && entries.Count(e => e == DealEntry.Out) == 2, $"the deals: {string.Join(",", entries)}");
    var kept = await bench.KeepAsync("kept");
    Check((await kept.GetPositionsAsync()).Count == 0, "the kept workbench reads");
    // Past the days' end, advance stands at their last moment, by either door.
    var end = await bench.AdvanceAsync(4102444800000L);
    Check(end is > 0 and < 4102444800000L, $"the days' end: {end}");
    if (b is not null)
    {
        // A workbench resource by its address: the same book as by its three parts.
        var p = bench.Uri.Substring("bentrix://".Length).Split('/');
        var byParts = (await b.Trade.BookAsync(p[0], p[1], p[3]))!.ToJsonString();
        Check((await b.Trade.BookAsync(bench))!.ToJsonString() == byParts, "the book by the workbench");
    }
    var seen = new JsonObject
    {
        ["refused"] = new JsonArray(refused.Outcome, refused.Kind, refused.Reason),
        ["first"] = new JsonObject { ["time"] = first!.Time, ["open"] = first.Open, ["high"] = first.High, ["low"] = first.Low, ["close"] = first.Close, ["volume"] = first.Volume },
        ["group"] = JsonNode.Parse(group!.ToString()!),
        ["bars"] = new JsonArray(closed[0].Time),
        ["deals"] = new JsonArray(deals.Select(d => (JsonNode)new JsonArray(d.Entry.ToWire(), d.Side.ToWire(), d.Volume)).ToArray()),
        ["balance"] = account.Balance,
        ["end"] = end,
    };
    Console.WriteLine(seen.ToJsonString());
    Console.WriteLine("PASS");
    return 0;
}
catch (BentrixException e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}
