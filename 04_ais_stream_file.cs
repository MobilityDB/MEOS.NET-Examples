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

// Port of meos/examples/04_ais_stream_file.c: appends the AIS instants of
// data/ais_instants.csv to one expandable sequence per ship, sent to
// data/ais_trips_new.csv each time it is full. #AisAssemble makes the trips at once.

using MEOS.NET.Lifecycle;

namespace MEOS.NET.Examples
{
    public static class AisStreamFile
    {
        public static int Run()
        {
            MEOSLifecycle.Initialize("UTC");
            var ais = new AisStream();
            Console.WriteLine($"Accumulating {AisStream.NUM_INSTS_BATCH} instants before sending them to the output file");
            Console.WriteLine("(one '*' marker every output file update)");
            bool read;
            using (var file = new StreamWriter("data/ais_trips_new.csv") { NewLine = "\n" })
            {
                read = ais.Run((mmsi, trip) => file.WriteLine($"{mmsi}, {trip}"));
            }
            if (read)
            {
                Console.Write($"\n{ais.Records} records read\n{ais.Nulls} incomplete records ignored\n");
                Console.WriteLine($"{ais.Writes} writes to the output file");
            }
            MEOSLifecycle.Terminate();
            return read ? 0 : 1;
        }
    }
}
