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

// Port of meos/examples/04_ais_stream_db.c: appends the AIS instants of
// data/ais_instants.csv to one expandable sequence per ship, sent to a
// MobilityDB database each time it is full. #AisAssemble makes the trips at once.

using System.Diagnostics;

using MEOS.NET.Lifecycle;

using Npgsql;

namespace MEOS.NET.Examples
{
    public static class AisStreamDb
    {
        public static int Run(string conninfo)
        {
            var watch = Stopwatch.StartNew();
            MEOSLifecycle.Initialize("UTC");
            using NpgsqlConnection conn = Database.Open(conninfo);

            Console.WriteLine("Creating the table AISTrips in the database");
            Database.Execute(conn, "DROP TABLE IF EXISTS public.AISTrips");
            Database.Execute(conn, "CREATE TABLE public.AISTrips(MMSI integer PRIMARY KEY, trip public.tgeogpoint)");

            Console.WriteLine($"Accumulating {AisStream.NUM_INSTS_BATCH} instants before sending them to the database");
            Console.WriteLine("(one '*' marker every database update)");
            var ais = new AisStream();
            // The text MEOS writes for the trip holds no quote
            if (!ais.Run((mmsi, trip) => Database.Execute(conn,
                $"INSERT INTO public.AISTrips(MMSI, trip) VALUES ({mmsi}, '{trip}') ON CONFLICT (MMSI) DO " +
                "UPDATE SET trip = public.update(AISTrips.trip, EXCLUDED.trip, true)")))
            {
                MEOSLifecycle.Terminate();
                return 1;
            }
            Console.Write($"\n{ais.Records} records read\n{ais.Nulls} incomplete records ignored\n");
            Console.WriteLine($"{ais.Writes} writes to the database");

            const string query = "SELECT MMSI, public.numInstants(trip) FROM public.AISTrips;";
            Console.Write($"Result of the query '{query}'\n\n");
            Console.WriteLine("   mmsi    | numinstants");
            Console.WriteLine("-----------+-------------");
            using (var command = new NpgsqlCommand(query, conn))
            using (NpgsqlDataReader row = command.ExecuteReader())
            {
                while (row.Read())
                {
                    Console.WriteLine($" {row.GetInt32(0)} |     {row.GetInt32(1)}");
                }
            }

            Console.WriteLine($"The program took {watch.Elapsed.TotalSeconds:F6} seconds to execute");
            MEOSLifecycle.Terminate();
            return 0;
        }
    }
}
