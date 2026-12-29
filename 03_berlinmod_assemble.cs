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

// Port of meos/examples/03_berlinmod_assemble.c: assembles the instants of
// data/berlinmod_instants.csv, which #BerlinmodDisassemble writes, into trips
// and writes them to data/berlinmod_trips_new.csv.

using System.Diagnostics;

using MEOS.NET.Enums;
using MEOS.NET.Functions;
using MEOS.NET.Lifecycle;

namespace MEOS.NET.Examples
{
    public static class BerlinmodAssemble
    {
        // One '*' marker is printed every NUM_INSTS_BATCH instants
        private const int NUM_INSTS_BATCH = 1000;

        private record Trip(int TripId, int VehId, int Day, int Seq, List<IntPtr> Instants);

        public static int Run()
        {
            var watch = Stopwatch.StartNew();
            // The zone of the process, as meos_initialize takes it
            MEOSLifecycle.Initialize(string.Empty);

            // The trips in the order they first appear, and by identifier
            var trips = new List<Trip>();
            var byId = new Dictionary<int, Trip>();
            int records = 0;
            int nulls = 0;
            Console.WriteLine($"Reading the instants (one '*' marker every {NUM_INSTS_BATCH} instants)");
            foreach (string line in File.ReadLines("data/berlinmod_instants.csv").Skip(1))
            {
                string[] f = line.Split(',');
                if (f.Length != 6 || f.Contains(string.Empty))
                {
                    Console.WriteLine("Record with missing values ignored");
                    nulls++;
                    continue;
                }
                records++;
                if (records % NUM_INSTS_BATCH == 0)
                {
                    Console.Write("*");
                }
                int id = int.Parse(f[0]);
                if (!byId.TryGetValue(id, out Trip? trip))
                {
                    trip = new Trip(id, int.Parse(f[1]), Meos.DateIn(f[2]), int.Parse(f[3]), []);
                    byId[id] = trip;
                    trips.Add(trip);
                }
                trip.Instants.Add(Meos.TpointinstMake(Meos.GeomIn(f[4], -1), Meos.TimestamptzIn(f[5], -1)));
            }
            Console.WriteLine($"\n{records} records read from file 'berlinmod_instants.csv'.");
            Console.WriteLine($"{nulls} incomplete records ignored.");
            Console.WriteLine($"{trips.Count} trips read.");

            Console.WriteLine("Assembled trips written to file 'berlinmod_trips_new.csv'");
            var lines = new List<string> { "tripid,vehid,day,seqno,trip" };
            foreach (Trip trip in trips)
            {
                IntPtr seq = Sequences.Make(trip.Instants, interpType.LINEAR);
                Console.WriteLine($"TripId: {trip.TripId}, Number of input instants: {trip.Instants.Count}, " +
                    $"Distance travelled {Meos.TpointLength(seq, true):F6}");
                lines.Add($"{trip.TripId},{trip.VehId},{Meos.DateOut(trip.Day)},{trip.Seq}," +
                    Meos.TemporalAsHexwkb(seq, Meos.WKB_EXTENDED));
            }
            File.WriteAllText("data/berlinmod_trips_new.csv", string.Join("\n", lines) + "\n");

            Console.WriteLine($"The program took {watch.Elapsed.TotalSeconds:F6} seconds to execute");
            MEOSLifecycle.Terminate();
            return 0;
        }
    }
}
