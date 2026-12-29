# MEOS.NET Examples

.NET ports, on [MEOS.NET](https://github.com/MobilityDB/MEOS.NET), of the C programs in
[meos/examples](https://github.com/MobilityDB/MobilityDB/tree/master/meos/examples) of MobilityDB,
which the [tutorial programs of MEOS](https://www.libmeos.org/tutorialprograms/) explain. Each file
has the name of its C program, and its program prints and writes the same output:

| Program | What it does |
|---|---|
| [01_hello_world](./01_hello_world.cs), [01_hello_world_geodetic](./01_hello_world_geodetic.cs) | Prints temporal points as WKT and MF-JSON |
| [02_ais_read](./02_ais_read.cs) | Reads AIS records from a CSV file |
| [03_ais_assemble](./03_ais_assemble.cs), [03_berlinmod_assemble](./03_berlinmod_assemble.cs) | Assembles instants into trips |
| [04_ais_store](./04_ais_store.cs) | Stores AIS records in a MobilityDB database |
| [04_ais_stream_db](./04_ais_stream_db.cs), [04_ais_stream_file](./04_ais_stream_file.cs) | Streams AIS records to a database or a file through expandable sequences |
| [05_berlinmod_disassemble](./05_berlinmod_disassemble.cs) | Disassembles trips into instants |
| [06_berlinmod_clip](./06_berlinmod_clip.cs) | Clips trips to the communes of Brussels |
| [07_berlinmod_tile](./07_berlinmod_tile.cs) | Splits trips and their speed by tiles |
| [08_berlinmod_simplify](./08_berlinmod_simplify.cs) | Simplifies trips |
| [09_berlinmod_aggregate](./09_berlinmod_aggregate.cs) | Computes the extent and the temporal count of trips |
| [ais_transform](./ais_transform.cs), [floatspanset_agg](./floatspanset_agg.cs), [geo_inout](./geo_inout.cs) | Transforms coordinates, aggregates span sets, reads and writes geometries |

`Program.cs` runs the program its argument names. It, `Ais.cs` and `Database.cs` hold what several
programs share.

## Running a program

The programs use the main branch of MEOS.NET, whose checkout is beside this one, the .NET 8 SDK, and
MEOS built with every type family from the master branch of MobilityDB:

```shell
git clone https://github.com/MobilityDB/MobilityDB.git
cmake -S MobilityDB -B MobilityDB/build -DMEOS=on -DALL=on
cmake --build MobilityDB/build --parallel
sudo cmake --install MobilityDB/build
```

They read the data of MobilityDB, so they run from its folder `meos/examples`:

```shell
git clone https://github.com/MobilityDB/MEOS.NET.git
git clone https://github.com/MobilityDB/MEOS.NET-Examples.git
cd MobilityDB/meos/examples
export LD_LIBRARY_PATH=/usr/local/lib
dotnet run --project ../../../MEOS.NET-Examples -- 02_ais_read
```

`04_ais_store` and `04_ais_stream_db` store their data in a database with the MobilityDB
extension, whose connection string is their second argument, such as
`"host=localhost user=postgres dbname=test"`. They create the tables `AISInstants` and `AISTrips`
again.

## Comparing the programs with their C programs

`tools/compare_examples.py` runs each C program and its .NET port and fails when their output
differs. The CI runs it on every pull request and every day, over the master branch of MobilityDB
and the main branch of MEOS.NET:

```shell
python3 tools/compare_examples.py --conninfo "<connection string>" ../MobilityDB
```

## License

The programs are provided under the [PostgreSQL License](./LICENSE).
