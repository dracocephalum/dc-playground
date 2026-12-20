# probing

The class library that probes share.

| | |
|---|---|
| Category | `tools/` |
| Kind | tool: a class library, never packed |
| Solution | `Dracocephalum.Playground.Probing.slnx` |
| Projects | `src/Dracocephalum.Playground.Probing`, `test/Dracocephalum.Playground.Probing.Tests` |

## What it does

It is to hold what the probes of this repository have in common: paired
in-process timing, identifying the runner's processor, and writing a results
table. None of that is written yet: the project holds one stand-in type,
`Scaffold`, and its test, so that the component builds and the test runner has
a test to find.

## Run it

    dotnet build Dracocephalum.Playground.Probing.slnx --nologo -v:q
    dotnet test  Dracocephalum.Playground.Probing.slnx

Nothing beyond build and test: it is a library and has no entry point.

## Configuration

None.

## Notes

`Scaffold` and `ScaffoldTests` are removed in the change that adds the first
helper for probes; [`TODO.md`](../../TODO.md) at the root has the entry.
