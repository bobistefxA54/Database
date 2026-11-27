# In-Memory Database Engine

A small C# and .NET 10 learning project implementing a process-local, in-memory key-value store.

## Current functionality

The engine stores case-sensitive string keys and values in a `Dictionary<string, string>`. The CLI supports basic Redis-inspired commands. Data is lost when the process exits.

## Solution structure

- `src/Database.Engine/` — storage and command processing
- `src/Database.Cli/` — interactive console application
- `tests/Database.Engine.Tests/` — xUnit unit tests
- `docs/` — project documentation

## Build, run, and test

From this directory:

```sh
dotnet build Database.sln
dotnet run --project src/Database.Cli
dotnet test Database.sln
```

## Commands

`SET key value`, `GET key`, `DEL key`, `EXISTS key`, `KEYS`, `DBSIZE`, `FLUSHALL`, `PING`, `HELP`, and `EXIT`.

Example:

```text
db> SET message Hello world
OK
db> GET message
Hello world
db> EXIT
```
