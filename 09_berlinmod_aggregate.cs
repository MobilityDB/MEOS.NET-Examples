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

// Port of meos/examples/09_berlinmod_aggregate.c: computes the extent of the
// trips of data/berlinmod_trips.csv, which #BerlinmodSimplify simplifies, and
// their temporal count by hour.

using System.Diagnostics;

using MEOS.NET.Functions;
using MEOS.NET.Lifecycle;

namespace MEOS.NET.Examples
{
    public static class BerlinmodAggregate
    {
        public static int Run()
        {
            var watch = Stopwatch.StartNew();
            // The zone of the process, as meos_initialize takes it
            MEOSLifecycle.Initialize(string.Empty);

            IntPtr interval = Meos.IntervalIn("1 hour", -1);
            long origin = Meos.TimestamptzIn("2020-06-01", -1);
            IntPtr utc = Meos.CstringToText("UTC");
            // The states of the two aggregates, made by the first call of each
            IntPtr extent = IntPtr.Zero;
            IntPtr count = IntPtr.Zero;
            int records = 0;
            foreach (string line in File.ReadLines("data/berlinmod_trips.csv").Skip(1))
            {
                string[] f = line.Split(',', 5);
                if (f.Length != 5 || f.Contains(string.Empty))
                {
                    Console.WriteLine("Trip record with missing values");
                    MEOSLifecycle.Terminate();
                    return 1;
                }
                records++;
                IntPtr trip = Meos.TemporalFromHexwkb(f[4]);
                extent = Meos.TspatialExtentTransfn(extent, trip);
                count = Meos.TstzspansetTcountTransfn(count,
                    Meos.TstzspansetTprecision(Meos.TemporalTime(trip), interval, origin, utc));
            }
            Console.Write($"\n{records} trip records read\n\n");

            Console.Write($"Extent\n------\n\n{Meos.StboxOut(extent, 6)}\n\n");
            Console.Write("Temporal count\n--------------\n\n");
            foreach (IntPtr seq in Meos.TemporalSequences(Meos.TemporalTaggFinalfn(count)))
            {
                Console.WriteLine(Meos.TemporalOut(seq, 0));
            }

            Console.WriteLine($"The program took {watch.Elapsed.TotalSeconds:F6} seconds to execute");
            MEOSLifecycle.Terminate();
            return 0;
        }
    }
}
