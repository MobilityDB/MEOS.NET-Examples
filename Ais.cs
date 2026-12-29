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

// The reader of data/ais_instants.csv and the expandable sequences that the
// AIS programs share, beside #Sequences of Program.cs.

using MEOS.NET.Enums;
using MEOS.NET.Functions;

namespace MEOS.NET.Examples
{
    /// <summary>One AIS record, its coordinates WGS84 and its timestamp in UTC.</summary>
    public record AisRecord(long T, int Mmsi, double Latitude, double Longitude, double Sog)
    {
        /// <summary>The temporal instant holding the location of the ship.</summary>
        public IntPtr Location() => Meos.TpointinstMake(Meos.GeogpointMake2d(4326, Longitude, Latitude), T);

        /// <summary>The temporal instant holding the speed over ground of the ship.</summary>
        public IntPtr Speed() => Meos.TfloatinstMake(Sog, T);
    }

    /// <summary>
    /// The records of data/ais_instants.csv, and the number of those read and
    /// of those ignored because a value is missing.
    /// </summary>
    public class AisReader
    {
        public int Records { get; private set; }

        public int Nulls { get; private set; }

        public IEnumerable<AisRecord> Read()
        {
            foreach (string line in File.ReadLines("data/ais_instants.csv").Skip(1))
            {
                string[] f = line.Split(',');
                if (f.Length != 5 || f.Contains(string.Empty))
                {
                    Console.WriteLine("Record with missing values ignored");
                    Nulls++;
                    continue;
                }
                Records++;
                yield return new AisRecord(Meos.TimestampIn(f[0], -1), int.Parse(f[1]),
                    double.Parse(f[2]), double.Parse(f[3]), double.Parse(f[4]));
            }
        }
    }

    /// <summary>
    /// Appends each AIS record to the expandable sequence of its ship. Each time
    /// a sequence holds NUM_INSTS_BATCH instants it is sent and restarted with
    /// its last NUM_INSTS_KEEP instants.
    /// </summary>
    public class AisStream : AisReader
    {
        public const int NUM_INSTS_BATCH = 1000;
        private const int NUM_INSTS_KEEP = 2;
        private const int MAX_TRIPS = 5;

        /// <summary>The number of sequences sent.</summary>
        public int Writes { get; private set; }

        /// <summary>
        /// Reads the file, calling send with the ship and the text of each full
        /// sequence. It answers false when the file holds too many ships.
        /// </summary>
        public bool Run(Action<int, string> send)
        {
            var trips = new Dictionary<int, IntPtr>();
            foreach (AisRecord rec in Read())
            {
                IntPtr inst = rec.Location();
                if (!trips.TryGetValue(rec.Mmsi, out IntPtr trip))
                {
                    if (trips.Count == MAX_TRIPS)
                    {
                        Console.Write($"The maximum number of ships in the input file is bigger than {MAX_TRIPS}");
                        return false;
                    }
                    trips[rec.Mmsi] = Sequences.MakeExp(inst, NUM_INSTS_BATCH);
                    continue;
                }
                if (Meos.TemporalNumInstants(trip) == NUM_INSTS_BATCH)
                {
                    send(rec.Mmsi, Meos.TsequenceOut(trip, 15));
                    Writes++;
                    Console.Write("*");
                    Meos.TsequenceRestart(trip, NUM_INSTS_KEEP);
                }
                // The result replaces the sequence, which it extends in place
                trips[rec.Mmsi] = Meos.TemporalAppendTinstant(trip, inst, (int)interpType.LINEAR, 0.0,
                    IntPtr.Zero, true);
            }
            return true;
        }
    }
}
