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

// Port of meos/examples/02_ais_read.c: reads the AIS instants of
// data/ais_instants.csv and prints the location and the speed over ground of
// one out of 1000, as #AisAssemble makes them.

using MEOS.NET.Functions;
using MEOS.NET.Lifecycle;

namespace MEOS.NET.Examples
{
    public static class AisRead
    {
        public static int Run()
        {
            MEOSLifecycle.Initialize("UTC");
            var ais = new AisReader();
            foreach (AisRecord rec in ais.Read())
            {
                if (ais.Records % 1000 == 0)
                {
                    Console.WriteLine($"MMSI: {rec.Mmsi}, Location: {Meos.TspatialAsText(rec.Location(), 2)} " +
                        $"SOG : {Meos.TemporalOut(rec.Speed(), 2)}");
                }
            }
            Console.Write($"\n{ais.Records} records read.\n{ais.Nulls} incomplete records ignored.\n");
            MEOSLifecycle.Terminate();
            return 0;
        }
    }
}
