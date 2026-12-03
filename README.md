# In-Memory Database Engine

A learning project in C# and .NET 10 that builds a Redis-like, process-local, in-memory key-value store with append-only file (AOF) persistence.

The goal is a key-value engine that keeps its dataset in memory for fast access while persisting every write to an append-only file, so the dataset survives restarts. The CLI speaks a small, Redis-inspired command set, and the design is intended to grow toward the features Redis users expect — richer value types, key expiry, atomic operations, and eventually a networked protocol.

## Current functionality

- Stores case-sensitive string keys and values in an in-memory `Dictionary<string, string>`.
- Appends every write (`SET`, `DEL`, `FLUSHALL`) to an append-only log before applying it to memory.
- Replays the log at startup to rebuild the dataset, verifying a CRC32 checksum on every record.
- Truncates an incomplete trailing record left behind by a crash before recovery.
- Serves the interactive CLI through a hosted background worker and a bounded channel.

## Architecture

- `DatabaseStore` — the in-memory `Dictionary<string, string>` and its basic operations.
- `DatabaseEngine` — the public engine API; appends writes to the log, applies them to the store, and replays the log on startup.
- `CommandProcessor` — parses a CLI line, validates arguments, and dispatches to the engine.
- `PersistenceEngine` — owns the AOF file: framing, checksums, tail repair, reading, and flushing.
- `PersistenceWorker` — a `BackgroundService` that drains the channel in batches, executes commands, and flushes to disk.
- `Buffer<T>` — a bounded `Channel<T>` (capacity 10,000) connecting the CLI to the worker.
- `CliService` — a `BackgroundService` that reads console input, enqueues requests, and prints results.
- `Program.cs` — wires everything through `Microsoft.Extensions.Hosting` and dependency injection.

A command travels this path:

```text
CLI (Console.In)
  │  CommandRequest + TaskCompletionSource
  ▼
Buffer<CommandRequest>            bounded channel, capacity 10,000
  │
  ▼
PersistenceWorker                 drains up to 100 requests per batch
  │
  ▼
CommandProcessor ──► DatabaseEngine ──► DatabaseStore   in-memory dictionary
                          │
                          └──────────► PersistenceEngine ──► AOF file

  │  Flush(flushToDisk: true)
  ▼
TaskCompletionSource completes ──► CliService prints the result
```

## Persistence (AOF)

Every record in the log has the following layout:

```text
[8 hex CRC32][space][payload][\n]
```

- The checksum is a CRC32 (`System.IO.Hashing.Crc32`) of the payload bytes.
- The payload is the literal UTF-8 command text: `SET key value`, `DEL key`, or `FLUSHALL`.
- A newline terminates the record and acts as the delimiter when reading.

Startup runs these steps in order:

1. **Repair incomplete tail** — scan the file backwards in 4 KB blocks to the last newline and truncate anything after it, discarding a partially written record.
2. **Read records** — stream the file in 4 KB batches, split on newlines, and validate each record's length, separator, and checksum.
3. **Recover** — parse and replay `SET`, `DEL`, and `FLUSHALL` into the in-memory store.
4. **Open for append** — reopen the file so new writes continue at the end.

Durability is controlled by the worker: after each batch of up to 100 commands it calls `Flush(flushToDisk: true)` before replying to the callers.

## Solution structure

- `src/Database.Engine/` — storage, command processing, persistence, and the channel.
- `src/Database.Cli/` — hosting, dependency injection, and the interactive console application.
- `src/Database.Benchmarks/` — BenchmarkDotNet benchmarks for the store, durable writes, and recovery.
- `tests/Database.Engine.Tests/` — xUnit test project.
- `data/database.log` — example AOF file used when running the CLI locally.

## Build, run, test, and benchmark

From this directory:

```sh
dotnet build Database.sln
dotnet run --project src/Database.Cli -- data/database.log
dotnet test Database.sln
dotnet run --project src/Database.Benchmarks -c Release
```

The CLI requires the path to the persistence file as its first argument; it is resolved with `Path.GetFullPath`. The file must already exist, so create it first — for example, `: > data/database.log` on Unix or `New-Item data/database.log -ItemType File` on Windows.

The benchmarks cover in-memory `SET` and `GET`, durable `SET` through the engine, and startup recovery from a 1,000-record log.

## Commands

| Command | Syntax | Category | Description |
| --- | --- | --- | --- |
| `SET` | `SET key value` | Write | Stores or overwrites a value. The value may contain spaces. |
| `GET` | `GET key` | Read | Returns the value, or `(nil)` if the key does not exist. |
| `DEL` | `DEL key` | Write | Deletes a key and returns `1`, or `0` if it did not exist. |
| `EXISTS` | `EXISTS key` | Read | Returns `1` if the key exists, otherwise `0`. |
| `KEYS` | `KEYS` | Read | Lists all keys, one per line. |
| `DBSIZE` | `DBSIZE` | Read | Returns the number of keys. |
| `FLUSHALL` | `FLUSHALL` | Write | Removes all keys. |
| `PING` | `PING` | Server | Returns `PONG`. |
| `HELP` | `HELP` | Client | Lists the available commands and their arguments. |
| `EXIT` | `EXIT` | Client | Exits the CLI. |

Write commands are the ones recorded in the AOF and replayed at startup. Unknown commands return `ERR unknown command`; invalid arguments return `ERR wrong number of arguments`.

## Example session

```text
db> SET message Hello world
OK
db> GET message
Hello world
db> DBSIZE
1
db> EXIT
```

Starting the CLI again with the same file restores the data:

```text
db> GET message
Hello world
```

## Tuning constants

| Setting | Value | Location |
| --- | --- | --- |
| Maximum commands per batch | 100 | `PersistenceWorker` |
| Channel capacity | 10,000 | `Buffer<T>` |
| Tail repair batch size | 4,096 bytes | `PersistenceEngine` |
| Record recovery batch size | 4,096 bytes | `PersistenceEngine` |
| Checksum length | 8 hex characters | `PersistenceEngine` |
| Record delimiter | `\n` | `PersistenceEngine` |
