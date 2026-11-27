using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace Visionright
{
    // Remember the neighbouring monitor and edge, not its volatile DISPLAYn name or absolute desktop coordinates.
    internal sealed class DeckPlacement
    {
        internal enum Edge { Bottom, Right, Left, Top }
        private static readonly Edge[] Edges = { Edge.Bottom, Edge.Right, Edge.Left, Edge.Top };
        private const string PrimaryRole = "@primary";
        internal readonly string Anchor;
        internal readonly Edge Side;
        internal readonly int Offset;

        internal DeckPlacement(string anchor, Edge side, int offset)
        {
            Anchor = anchor; Side = side; Offset = offset;
        }

        internal static List<StandaloneDisplay> Desktop(string excludeSource)
        {
            var identities = StandaloneDisplay.Query(false);
            var desktop = new List<StandaloneDisplay>();
            foreach (Screen screen in Screen.AllScreens)
            {
                if (String.Equals(screen.DeviceName, excludeSource, StringComparison.OrdinalIgnoreCase)) continue;
                var match = identities.Find(d => d.Source == screen.DeviceName && d.Bounds == screen.Bounds);
                // Cloned or unidentified screens still occupy space, even if they cannot be remembered by ID.
                desktop.Add(new StandaloneDisplay { Source = screen.DeviceName, Bounds = screen.Bounds, Primary = screen.Primary,
                    Target = match == null ? "" : match.Target });
            }
            desktop.Sort((a, b) => a.Primary != b.Primary ? b.Primary.CompareTo(a.Primary) : String.CompareOrdinal(a.Source, b.Source));
            return desktop;
        }

        private static bool Horizontal(Edge side) { return side == Edge.Bottom || side == Edge.Top; }
        private static int Start(Rectangle r, Edge side) { return Horizontal(side) ? r.Left : r.Top; }
        private static int End(Rectangle r, Edge side) { return Horizontal(side) ? r.Right : r.Bottom; }
        private static int Span(Edge side) { return Horizontal(side) ? FrameCodec.Width : FrameCodec.Height; }
        private static long Centered(Rectangle r, Edge side)
        {
            return Start(r, side) + ((long)End(r, side) - Start(r, side) - Span(side)) / 2;
        }
        private static Rectangle At(Rectangle anchor, Edge side, long along)
        {
            long x = Horizontal(side) ? along : side == Edge.Right ? anchor.Right : (long)anchor.Left - FrameCodec.Width;
            long y = !Horizontal(side) ? along : side == Edge.Bottom ? anchor.Bottom : (long)anchor.Top - FrameCodec.Height;
            if (x < Int32.MinValue || x + FrameCodec.Width > Int32.MaxValue ||
                y < Int32.MinValue || y + FrameCodec.Height > Int32.MaxValue) return Rectangle.Empty;
            return new Rectangle((int)x, (int)y, FrameCodec.Width, FrameCodec.Height);
        }

        private static int Shared(Rectangle anchor, Rectangle deck, Edge side)
        {
            bool touches = side == Edge.Bottom ? anchor.Bottom == deck.Top : side == Edge.Top ? anchor.Top == deck.Bottom :
                side == Edge.Right ? anchor.Right == deck.Left : anchor.Left == deck.Right;
            return !touches ? 0 : (int)Math.Max(0L, (long)Math.Min(End(anchor, side), End(deck, side)) - Math.Max(Start(anchor, side), Start(deck, side)));
        }

        private static bool Free(List<StandaloneDisplay> desktop, Rectangle candidate)
        {
            return !candidate.IsEmpty && !desktop.Exists(d => d.Bounds.IntersectsWith(candidate));
        }

        private static List<StandaloneDisplay> Reachable(List<StandaloneDisplay> desktop)
        {
            var primary = desktop.Find(d => d.Primary);
            if (primary == null) throw new IOException("No primary desktop is available. Check Windows Display settings.");
            var connected = new List<StandaloneDisplay> { primary };
            for (int i = 0; i < connected.Count; i++)
                foreach (var other in desktop)
                    if (!connected.Contains(other) && Array.Exists(Edges, side => Shared(connected[i].Bounds, other.Bounds, side) > 0))
                        connected.Add(other);
            return connected;
        }

        private static Rectangle FitEdge(List<StandaloneDisplay> desktop, Rectangle anchor, Edge side, long preferred)
        {
            // A free interval starts or ends at a monitor boundary. Check those, not each desktop pixel.
            int span = Span(side);
            long first = Start(anchor, side), last = (long)End(anchor, side) - span;
            var positions = new List<long> { preferred, first, last };
            foreach (var display in desktop)
            {
                positions.Add(End(display.Bounds, side));
                positions.Add((long)Start(display.Bounds, side) - span);
            }
            long best = Int64.MaxValue;
            int overlap = 0;
            Rectangle result = Rectangle.Empty;
            foreach (long along in positions)
            {
                Rectangle candidate = At(anchor, side, along);
                if (!Free(desktop, candidate)) continue;
                int shared = Shared(anchor, candidate, side);
                long distance = Math.Abs(along - preferred);
                if (shared > 0 && (shared > overlap || (shared == overlap && distance < best)))
                { overlap = shared; best = distance; result = candidate; }
            }
            return result;
        }

        internal static Rectangle Choose(List<StandaloneDisplay> desktop, DeckPlacement saved)
        {
            var connected = Reachable(desktop);
            if (saved != null)
            {
                var anchor = saved.Anchor == PrimaryRole ? connected[0] : StandaloneDisplay.Select(desktop, saved.Anchor);
                if (anchor != null && connected.Contains(anchor))
                {
                    long along = Centered(anchor.Bounds, saved.Side) + saved.Offset;
                    Rectangle exact = At(anchor.Bounds, saved.Side, along);
                    if (Free(desktop, exact) && Shared(anchor.Bounds, exact, saved.Side) > 0) return exact;
                    Rectangle nearby = FitEdge(desktop, anchor.Bounds, saved.Side, along);
                    if (!nearby.IsEmpty) return nearby;
                }
            }
            Rectangle fallback = Rectangle.Empty;
            int widest = 0;
            foreach (var display in connected)
                foreach (Edge side in Edges)
                {
                    Rectangle candidate = FitEdge(desktop, display.Bounds, side, Centered(display.Bounds, side));
                    if (candidate.IsEmpty) continue;
                    int shared = Shared(display.Bounds, candidate, side);
                    if (shared == Math.Min(Span(side), End(display.Bounds, side) - Start(display.Bounds, side))) return candidate;
                    if (shared > widest) { widest = shared; fallback = candidate; }
                }
            if (!fallback.IsEmpty) return fallback;
            throw new IOException("No free edge was found for the Deck monitor. Check Windows Display settings.");
        }

        internal static DeckPlacement Observe(List<StandaloneDisplay> desktop, StandaloneDisplay deck, out string directions)
        {
            StandaloneDisplay anchor = null;
            Edge edge = Edge.Bottom;
            int longest = 0;
            foreach (var display in Reachable(desktop))
                foreach (Edge side in Edges)
                {
                    int shared = Shared(display.Bounds, deck.Bounds, side);
                    if (shared > 0 && (anchor == null || shared > longest || (shared == longest && display.Primary && !anchor.Primary)))
                    { longest = shared; anchor = display; edge = side; }
                }
            if (anchor == null || !Free(desktop, deck.Bounds))
            {
                directions = "No shared mouse edge from the main desktop. In Windows Settings > System > Display, place " +
                    deck.WindowsName + " (Deck) against a reachable display.";
                return null;
            }
            string name = anchor.WindowsName;
            if (anchor.Primary) name = "your main display (" + name + ")";
            int start = Start(anchor.Bounds, edge), length = End(anchor.Bounds, edge) - start;
            double middle = Math.Max(start, Start(deck.Bounds, edge)) - (double)start + longest / 2.0;
            string where = longest == length ? "" : Math.Abs(middle - length / 2.0) <= .5 ? " at its midpoint" :
                String.Format(CultureInfo.CurrentCulture, ", about {0:0}% from the {1}",
                middle * 100 / length, Horizontal(edge) ? "left" : "top");
            string sideName = edge.ToString().ToLowerInvariant();
            directions = "From " + name + ", move across its " + sideName + " edge" + where + " to reach the Deck (" + deck.WindowsName + ").";
            string key = anchor.Target;
            if (String.IsNullOrEmpty(key) || StandaloneDisplay.Select(desktop, key) != anchor)
            {
                if (!anchor.Primary) return null;
                key = PrimaryRole;
            }
            return new DeckPlacement(key, edge, (int)(Start(deck.Bounds, edge) - Centered(anchor.Bounds, edge)));
        }
    }
}
