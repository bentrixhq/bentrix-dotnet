// The workbench's records, read as a C# user reads them: a position's typed properties and its short name, an absent field as
// null, an enumerated word and one this SDK does not know, a candle from a row of bars_get, a list read as a typed list.
//
// Mutations, each red: Wire.Num returning 0 for an absent number (the NaN check); ReadSide mapping "sell" to Buy (the side
// check); the candle row's volume read from index 4 (the row check).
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

var p = Position.From(JsonNode.Parse("""{"ticket":7,"symbol":"XAUUSD","side":"buy","volume":0.5,"price_open":2000.5,"sl":0,"tp":0,"tag":"t","group":3}"""));
Check(p.Ticket == 7 && p.Symbol == "XAUUSD" && p.Side == Side.Buy && p.Volume == 0.5 && p.PriceOpen == 2000.5, "a position's typed fields");
Check(p.Lots == 0.5 && p.Entry == 2000.5, "a position's short names read the fields they name");
Check(p.Tag == "t" && p.Group == 3 && p.Trail is null && p.Best is null, "a field the engine answered is read, one it did not is null");
Check(double.IsNaN(p.Profit), "a number the engine did not answer is NaN, never a made-up zero");
Check(Position.FromOrNone(null) is null, "no answer is none");
var d = Deal.From(JsonNode.Parse("""{"ticket":1,"side":"sell","entry":"out_by","reason":"stop_out"}"""));
Check(d.Side == Side.Sell && d.Entry == DealEntry.OutBy && d.Reason == DealReason.StopOut, "enumerated words");
Check(DealEntry.OutBy.ToWire() == "out_by" && Side.Buy.ToWire() == "buy", "a word is written back as the engine writes it");
var future = Deal.From(JsonNode.Parse("""{"side":"sideways","entry":"in"}"""));
Check(future.Side == Side.Unknown && future.Entry == DealEntry.In && future.Reason is null, "a word this SDK does not know reads as Unknown, an absent one as null");
var c = Candle.FromRow(JsonNode.Parse("[1700000000000, 1.5, 2.5, 1.0, 2.0, 40]"));
Check(c.Time == 1700000000000L && c.Open == 1.5 && c.High == 2.5 && c.Low == 1.0 && c.Close == 2.0 && c.Volume == 40 && c.TimeMs == c.Time, "a candle from a bars_get row");
var q = Quote.From(JsonNode.Parse("""{"symbol":"EURUSD","bid":1.1,"ask":1.2,"digits":5}"""));
Check(q.AtMs is null && q.Time is null && q.Ask > q.Bid, "a quote before the first tick has no moment");
var account = Account.From(JsonNode.Parse("""{"bench":"b","balance":10000,"equity":10050.5,"free_margin":9000,"leverage":500}"""));
Check(account.Free == 9000 && account.Equity == 10050.5 && account.Leverage == 500 && account.Peak is null, "the account");
Check(new[] { typeof(Position), typeof(Order), typeof(Account), typeof(Deal), typeof(Event), typeof(Quote), typeof(Tick), typeof(Candle) }.All(t => t.IsSealed), "the eight records are sealed classes");

Console.WriteLine(failed == 0 ? "PASS" : $"{failed} failed");
return failed == 0 ? 0 : 1;
