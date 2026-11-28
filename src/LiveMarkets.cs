using System;
using System.Collections.Generic;
using System.Globalization;

namespace Visionright
{
    // The symbol or request was understood but Yahoo has nothing for it.
    internal sealed class QuoteMissing : FormatException
    {
        internal QuoteMissing(string message) : base(message) { }
    }

    // Parser for Yahoo Finance's unofficial chart endpoint. Every field is optional except a usable price.
    internal static class Yahoo
    {
        internal static string ChartUrl(string symbol)
        {
            return "https://query1.finance.yahoo.com/v8/finance/chart/" + Uri.EscapeDataString(symbol) + "?range=1d&interval=5m&includePrePost=false";
        }

        internal static Quote ParseChart(byte[] json, string requested)
        {
            object chart = LiveJson.Get(LiveJson.Parse(json), "chart");
            object[] results = LiveJson.Items(LiveJson.Get(chart, "result"));
            if (results.Length == 0)
            {
                string why = LiveJson.Text(LiveJson.Dig(chart, "error", "description"));
                throw new QuoteMissing(String.IsNullOrEmpty(why) ? "No data for " + requested + "." : why);
            }
            object result = results[0], meta = LiveJson.Get(result, "meta");
            if (meta == null) throw new FormatException("Unexpected data format.");
            var q = new Quote { Symbol = requested };
            q.Name = LiveJson.Text(LiveJson.Get(meta, "longName")) ?? LiveJson.Text(LiveJson.Get(meta, "shortName")) ?? requested;
            q.Currency = LiveJson.Text(LiveJson.Get(meta, "currency")) ?? "";
            q.Exchange = LiveJson.Text(LiveJson.Get(meta, "exchangeName")) ?? "";
            q.Kind = LiveJson.Text(LiveJson.Get(meta, "instrumentType")) ?? "";
            q.Price = LiveJson.Number(LiveJson.Get(meta, "regularMarketPrice"));
            q.PreviousClose = LiveJson.Number(LiveJson.Get(meta, "previousClose"));
            if (Double.IsNaN(q.PreviousClose)) q.PreviousClose = LiveJson.Number(LiveJson.Get(meta, "chartPreviousClose"));
            q.DayHigh = LiveJson.Number(LiveJson.Get(meta, "regularMarketDayHigh"));
            q.DayLow = LiveJson.Number(LiveJson.Get(meta, "regularMarketDayLow"));
            q.Volume = LiveJson.Number(LiveJson.Get(meta, "regularMarketVolume"));
            q.High52 = LiveJson.Number(LiveJson.Get(meta, "fiftyTwoWeekHigh"));
            q.Low52 = LiveJson.Number(LiveJson.Get(meta, "fiftyTwoWeekLow"));
            q.MarketTime = Seconds(LiveJson.Get(meta, "regularMarketTime"));
            object period = LiveJson.Get(meta, "currentTradingPeriod");
            q.SessionStart = Seconds(LiveJson.Dig(period, "regular", "start"));
            q.SessionEnd = Seconds(LiveJson.Dig(period, "regular", "end"));
            q.PreStart = Seconds(LiveJson.Dig(period, "pre", "start"));
            q.PostEnd = Seconds(LiveJson.Dig(period, "post", "end"));

            object[] stamps = LiveJson.Items(LiveJson.Get(result, "timestamp"));
            object[] quotes = LiveJson.Items(LiveJson.Dig(result, "indicators", "quote"));
            object[] closes = LiveJson.Items(quotes.Length > 0 ? LiveJson.Get(quotes[0], "close") : null);
            var values = new List<double>();
            var times = new List<long>();
            for (int i = 0; i < Math.Min(stamps.Length, closes.Length); i++)
            {
                double v = LiveJson.Number(closes[i]);
                long t = Seconds(stamps[i]);
                if (Double.IsNaN(v) || t <= 0 || (times.Count > 0 && t <= times[times.Count - 1])) continue;
                values.Add(v); times.Add(t);
            }
            if (values.Count > 400) { values.RemoveRange(0, values.Count - 400); times.RemoveRange(0, times.Count - 400); }
            q.Series = values.ToArray(); q.Times = times.ToArray();
            if (Double.IsNaN(q.Price) && values.Count > 0) q.Price = values[values.Count - 1];
            if (Double.IsNaN(q.Price) || q.Price < 0) throw new FormatException("Unexpected data format.");
            if (Double.IsNaN(q.PreviousClose) && values.Count > 0) q.PreviousClose = values[0];
            return q;
        }

        private static long Seconds(object value)
        {
            double n = LiveJson.Number(value);
            return Double.IsNaN(n) || n < 0 || n > 4102444800.0 ? 0 : (long)n;
        }
    }
}
