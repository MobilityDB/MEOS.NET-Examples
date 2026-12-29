/*****************************************************************************
 *
 * This MobilityDB code is provided under The PostgreSQL License.
 * Copyright (c) 2020-2026, Université libre de Bruxelles and MobilityDB
 * contributors
 *
 * Permission to use, copy, modify, and distribute this software and its
 * documentation for any purpose, without fee, and without a written
 * agreement is hereby granted, provided that the above copyright notice and
 * this paragraph and the following two paragraphs appear in all copies.
 *
 * IN NO EVENT SHALL UNIVERSITE LIBRE DE BRUXELLES BE LIABLE TO ANY PARTY FOR
 * DIRECT, INDIRECT, SPECIAL, INCIDENTAL, OR CONSEQUENTIAL DAMAGES, INCLUDING
 * LOST PROFITS, ARISING OUT OF THE USE OF THIS SOFTWARE AND ITS DOCUMENTATION,
 * EVEN IF UNIVERSITE LIBRE DE BRUXELLES HAS BEEN ADVISED OF THE POSSIBILITY
 * OF SUCH DAMAGE.
 *
 * UNIVERSITE LIBRE DE BRUXELLES SPECIFICALLY DISCLAIMS ANY WARRANTIES,
 * INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY
 * AND FITNESS FOR A PARTICULAR PURPOSE. THE SOFTWARE PROVIDED HEREUNDER IS ON
 * AN "AS IS" BASIS, AND UNIVERSITE LIBRE DE BRUXELLES HAS NO OBLIGATIONS TO
 * PROVIDE MAINTENANCE, SUPPORT, UPDATES, ENHANCEMENTS, OR MODIFICATIONS.
 *
 *****************************************************************************/

// Port of meos/examples/07_berlinmod_tile.c: splits the trips of
// data/berlinmod_trips.csv, which #BerlinmodClip clips, by spatial tiles and
// their speed by value and time tiles, and prints the count, the duration and
// the distance of each tile.

using System.Diagnostics;

using MEOS.NET.Functions;
using MEOS.NET.Lifecycle;

namespace MEOS.NET.Examples
{
    public static class BerlinmodTile
    {
        /// <summary>The aggregate values of the parts of the trips in a tile.</summary>
        private class Split(IntPtr zero)
        {
            public int Count { get; private set; }

            public IntPtr Duration { get; private set; } = zero;

            public double Distance { get; set; }

            public void Add(IntPtr part)
            {
                Count++;
                Duration = Meos.AddIntervalInterval(Meos.TemporalDuration(part, false), Duration);
            }
        }

        public static int Run()
        {
            var watch = Stopwatch.StartNew();
            // The zone of the process, as meos_initialize takes it
            MEOSLifecycle.Initialize(string.Empty);

            // The spatial tiles of the trips
            IntPtr tripExtent = Meos.StboxIn(
                "SRID=3857;STBOX X((473212.810151,6578740.528027),(499152.544688,6607165.513683))");
            IntPtr[] tripTiles = Meos.StboxSpaceTiles(tripExtent, 5e3, 5e3, 0,
                Meos.GeomIn("SRID=3857;Point(0 0)", -1), true);
            // The value and time tiles of the speed of the trips
            IntPtr speedExtent = Meos.TboxIn("TBox XT([0, 35),[2020-06-01, 2020-06-05))");
            IntPtr[] speedTiles = Meos.TfloatboxValueTimeTiles(speedExtent, 10.0, Meos.IntervalIn("1 day", -1),
                0.0, Meos.TimestamptzIn("2020-06-01", -1), true, Meos.CstringToText("UTC"));

            IntPtr zero = Meos.IntervalIn("0", -1);
            Split[] tripSplits = [.. tripTiles.Select(_ => new Split(zero))];
            Split[] speedSplits = [.. speedTiles.Select(_ => new Split(zero))];

            int records = 0;
            int nulls = 0;
            Console.WriteLine("Processing records (one marker per trip)");
            foreach (string line in File.ReadLines("data/berlinmod_trips.csv").Skip(1))
            {
                string[] f = line.Split(',', 5);
                if (f.Length != 5 || f.Contains(string.Empty))
                {
                    Console.WriteLine("Record with missing values ignored");
                    nulls++;
                    continue;
                }
                records++;
                Console.Write("*");
                IntPtr trip = Meos.TemporalFromHexwkb(f[4]);
                for (int i = 0; i < tripTiles.Length; i++)
                {
                    IntPtr part = Meos.TgeoAtStbox(trip, tripTiles[i], false);
                    if (part != IntPtr.Zero)
                    {
                        tripSplits[i].Add(part);
                        tripSplits[i].Distance += Meos.TpointLength(part, true) / 1e3;
                    }
                }
                IntPtr speed = Meos.TpointSpeed(trip, true);
                for (int i = 0; i < speedTiles.Length; i++)
                {
                    IntPtr part = Meos.TnumberAtTbox(speed, speedTiles[i]);
                    if (part != IntPtr.Zero)
                    {
                        speedSplits[i].Add(part);
                    }
                }
            }
            Console.Write($"\n{records} records read.\n{nulls} incomplete records ignored.\n");

            Console.Write("-------------\n Trip tiles\n-------------\n");
            for (int i = 0; i < tripTiles.Length; i++)
            {
                Split split = tripSplits[i];
                if (Meos.IntervalCmp(split.Duration, zero) != 0)
                {
                    Console.WriteLine($"Tile: {i}, Box: {Meos.StboxOut(tripTiles[i], 0)}, Count: {split.Count}, " +
                        $"Duration: {Meos.IntervalOut(split.Duration)}, Distance: {split.Distance:F6}");
                }
            }
            Console.Write("\n-------------\n Speed tiles\n-------------\n");
            for (int i = 0; i < speedTiles.Length; i++)
            {
                Split split = speedSplits[i];
                Console.WriteLine($"Tile: {i}, Span: {Meos.SpanOut(Meos.TboxToFloatspan(speedTiles[i]), 0)}, " +
                    $"Period: {Meos.SpanOut(Meos.TboxToTstzspan(speedTiles[i]), 0)}, Count: {split.Count}, " +
                    $"Duration: {Meos.IntervalOut(split.Duration)}");
            }

            Console.WriteLine($"The program took {watch.Elapsed.TotalSeconds:F6} seconds to execute");
            MEOSLifecycle.Terminate();
            return 0;
        }
    }
}
