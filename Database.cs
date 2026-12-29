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

// The connection to PostgreSQL that the programs storing their data in a
// database share, beside #Sequences of Program.cs.

using Npgsql;

namespace MEOS.NET.Examples
{
    public static class Database
    {
        /// <summary>
        /// Opens the database of a connection string, reading only the names of
        /// the system catalog without their schema, as the C programs do. The
        /// string is that of libpq, key=value pairs separated by spaces, or
        /// that of Npgsql, separated by semicolons.
        /// </summary>
        public static NpgsqlConnection Open(string conninfo)
        {
            var settings = new NpgsqlConnectionStringBuilder();
            foreach (string pair in conninfo.Split(new[] { ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] setting = pair.Split('=', 2);
                string key = setting[0] switch
                {
                    "dbname" => "Database",
                    "user" => "Username",
                    _ => setting[0],
                };
                settings[key] = setting[1];
            }
            var conn = new NpgsqlConnection(settings.ConnectionString);
            conn.Open();
            Execute(conn, "SELECT pg_catalog.set_config('search_path', '', false)");
            return conn;
        }

        public static void Execute(NpgsqlConnection conn, string sql)
        {
            using var command = new NpgsqlCommand(sql, conn);
            command.ExecuteNonQuery();
        }
    }
}
