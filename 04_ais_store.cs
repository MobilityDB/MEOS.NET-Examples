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

// Port of meos/examples/04_ais_store.c: stores the AIS instants of
// data/ais_instants.csv in a MobilityDB database, one row per record with its
// location and its speed over ground, as #AisAssemble makes them.

using System.Diagnostics;

using MEOS.NET.Functions;
using MEOS.NET.Lifecycle;

using Npgsql;

namespace MEOS.NET.Examples
{
    public static class AisStore
    {
        // One '*' marker is printed every NUM_INSTS_BATCH instants
        private const int NUM_INSTS_BATCH = 10000;
        // The number of records stored by one INSERT
        private const int NUM_BULK_INSERT = 20;

        public static int Run(string conninfo)
        {
            var watch = Stopwatch.StartNew();
            MEOSLifecycle.Initialize("UTC");
            using NpgsqlConnection conn = Database.Open(conninfo);
            // One transaction holds the whole program
            using NpgsqlTransaction transaction = conn.BeginTransaction();

            Console.WriteLine("Creating the table in the database");
            Database.Execute(conn, "DROP TABLE IF EXISTS public.AISInstants");
            Database.Execute(conn, "CREATE TABLE public.AISInstants(MMSI integer, " +
                "location public.tgeogpoint, SOG public.tfloat)");

            Console.WriteLine($"Reading the instants (one '*' marker every {NUM_INSTS_BATCH} instants)");
            var ais = new AisReader();
            foreach (AisRecord[] batch in ais.Read().Chunk(NUM_BULK_INSERT))
            {
                // The text MEOS writes for the values holds no quote
                Database.Execute(conn, "INSERT INTO public.AISInstants(MMSI, location, SOG) VALUES " +
                    string.Join(", ", batch.Select(rec => $"({rec.Mmsi}, '{Meos.TemporalOut(rec.Location(), 15)}', " +
                        $"'{Meos.TemporalOut(rec.Speed(), 15)}')")));
                if (ais.Records % NUM_INSTS_BATCH == 0)
                {
                    Console.Write("*");
                }
            }
            Console.Write($"\n{ais.Records} records read.\n{ais.Nulls} incomplete records ignored.\n");

            const string query = "SELECT COUNT(*) FROM public.AISInstants";
            using (var command = new NpgsqlCommand(query, conn))
            {
                Console.WriteLine($"Query '{query}' returned {command.ExecuteScalar()}");
            }
            transaction.Commit();

            Console.WriteLine($"The program took {watch.Elapsed.TotalSeconds:F6} seconds to execute");
            MEOSLifecycle.Terminate();
            return 0;
        }
    }
}
