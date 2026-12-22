# Probes

Applies when writing a probe, running one, keeping or retiring one, or reading
what one found. It extends [`agentics/rules/layout.md`](../../agentics/rules/layout.md)
for one folder, `tools/probes/`; where they differ there, this one holds.

## What a probe is for

A probe is a small program that answers one question about how code behaves
on a machine nobody working here has: another make of processor, another
architecture, another operating system. Hosted runners are such machines, and
a public repository may use them freely, which is why this one is public.

- **A probe asks what a runner can answer.** Whether two machines give the
  same bits. Whether an instruction exists and is fast. What the platform
  reports of the processor. A ratio of two ways of doing one thing, measured
  in one process.
- **It does not ask how long something takes.** A hosted runner is shared and
  its speed changes from one minute to the next: an absolute time means
  nothing, and neither does a ratio taken across two runs. Two things are
  compared by running them in turn, in pairs, in one process, and reporting
  the ratio of each pair;
  [`agentics/rules/coding/measuring-speed.md`](../../agentics/rules/coding/measuring-speed.md)
  has the method.
- **It is thrown away once it has answered.** What it found is written where
  it will be read: the design or plan document of the project the question
  came from. This repository is never the record of a finding.
- **Most probes are tried once and never kept.** The few that answer a
  question asked again and again are kept on the default branch, and may be
  retired from it later, or moved into the project they test as one of its
  own tests.

## Everything here is public

A branch pushed here can be read by anyone while it exists, and what a run
writes to its log for as long as the log is kept. A probe branch is as
public as the default branch.

- **Nothing private goes in**, on any branch: no path, name, address or
  account of a person or a machine, no credential, nothing of a project or a
  library that is not public, no text of another party's. The toolkit's
  [`agentics/rules/security-reminders.md`](../../agentics/rules/security-reminders.md)
  holds for a probe branch as for any other.
- **A probe reads no secret, with one exception.** It builds what it probes
  from public source. The exception is `PACKAGES_READ_TOKEN`, a token that
  can read packages and do nothing else, for a probe that is quicker written
  against a package already built than against its source:
  - it is given to the step that restores packages and to no other, under
    the name the restore reads,
    [`agentics/rules/delivery/github.md`](../../agentics/rules/delivery/github.md),
    *Reading a package*;
  - the probe's program never sees it, and nothing writes it, or a file that
    holds it, to a log or a result;
  - a probe that uses it says so in its first lines, with the package it
    reads.

  Any other secret is not used until whoever owns the repository has agreed
  to it.
- **A probe writes to its log only what it was written to find.** Never the
  environment, a folder's contents, or what a command printed unread.

## Where a probe lives

    tools/probes/
      plan.sh  build.sh  run.sh  compare.sh    what every probe is run by
      <probe>/                       one folder a probe, named in kebab-case
        probe.json                   what a run of it is
        <Prefix>.Probes.<Name>.csproj
        Program.cs

A probe is one console project and has no tests, no solution and no folder
of its own in a category: it is not a component, and
[`tools/probes/README.md`](../../tools/probes/README.md) lists those kept. The
workflow alone builds it, since it needs the library it probes checked out
beside it, or a package read from a registry. The build is the repository's all the same: the analyzers and
warnings as errors hold for a probe as for anything else.

`probe.json` says what a run is:

| Key | Says | Default |
|---|---|---|
| `library` | the public repository probed, as `owner/name`, checked out beside this one | none; a probe has this, or `packages`, or both |
| `library-ref` | its commit, branch or tag | `main` |
| `packages` | a registry packages are read from: its `owner`, and the `pattern` of the packages that come from it, `Contoso.*` | none: *Reading a package*, below |
| `assembly` | the name of the probe's assembly | required |
| `runners` | the runners, a list of their names | one of each of Linux on x64 and on Arm64, Windows on x64 and on Arm64 |
| `optional-runners` | the runners a run takes only where it is asked to, by the workflow's `optional-runners` | macOS on Arm64 |
| `emulated` | machines no runner is, each emulated on one: `s390x`, which keeps the most significant byte first | none |
| `timeout-minutes` | how long one runner may take | 10 |
| `runs` | each run of the program: its `name`, and the `environment` variables it is given | required |

The project reaches a library checked out beside it by `$(LibraryRoot)`, which
the workflow gives the build. A probe uses what the library offers its own callers. One that
needs what the library keeps to itself says so in its first lines, with what
it would take for the library to offer it.

### Reading a package

A probe may be written against a package already built, where that is
quicker than building the library from its source in every run. Where the
registry asks a token of whoever reads it, this is the one use of a secret
a probe has, under *Everything here is public*, above.

- **`packages` in `probe.json` is all it takes**: the registry's `owner` and
  the `pattern` of its packages. `build.sh` then makes a restore
  configuration from the repository's `nuget.config` with that registry
  added, holding the variable's name and never the token, and the workflow
  gives the token to the step that builds and to no other.
- **The project names the package with its version**, as
  `<PackageReference Include="..." VersionOverride="..." />`: versions are
  central in this repository, and a probe's is its own. The lock file the
  first build writes beside the project is committed with it.
- **The secret is `PACKAGES_READ_TOKEN`**, a repository secret: a classic
  token that can read packages and nothing else, since the registry takes no
  other kind. A host may refuse a secret a name its own variables begin
  with, which is why it is not named for the variable the restore reads; the
  workflow gives it to the build under that variable's name.
- **Tried, by the probe `package-read`**, on a runner of each of Linux,
  Windows and macOS: the package was restored and ran on all three; the log
  shows the token as asterisks where the step's environment is listed; and
  the program, which asks, found no token in its own environment.
- **A probe of a public library still builds it from source.** A package is
  what was published, and a probe usually asks about a commit.

## What a probe writes

Lines of text, to standard output.

- **A line that begins with `same` is a claim**: that every runner that
  writes it writes that very line. Its last word is the value, and what
  stands before it says what the value is of: `same fingerprint strict
  3F9A...`. The comparison fails the run where a claim differs between two
  runners, and shows which; it says how many claims every runner made, and
  how many one runner made alone, which nothing was held against. A runner
  that stops early fails its own job.
- **Every other line is for reading**: what the runner is, a table of
  ratios, a note.
- **A probe that finds its own answer wrong exits with a failure**, a value
  that differs between two ways of working it out on one machine, say.
- **The runner's name is not the machine.** One name is given processors of
  several makes from run to run, so `run.sh` writes the processor at the top
  of every result, and a probe about a processor is run again until the one
  asked about has been met.

### An emulated machine

A probe that lists `emulated` machines is also run on each of them: built on
a runner, and its program run in a container of that machine under QEMU,
with the workspace at the path it has on the runner.

- **It is many times slower**, and the limit on a runner's time holds for it
  as for any. The program is told by `PROBE_EMULATED=1`, and takes less
  there: the part of its work that still answers the question. What it
  leaves out it leaves out of its claims too, so that what it does claim is
  held against every other runner's.
- **It answers what a machine of that kind computes, and nothing of time.**
- **The platform there is not the runners'**: on `s390x` it is the build an
  operating system ships, on another runtime. A difference found there is
  first asked of that, before it is asked of the probe's subject.

## Running one

Two ways, and no third: a probe is never run on a schedule.

- **By a push to a branch named `probe/<probe>`.** The workflow runs the
  probe the branch is named for, as that branch has it, workflow and scripts
  included. This is how a probe is tried: write it on such a branch, push,
  read the run, push again, and delete the branch when the question is
  answered. Nothing has to be on the default branch first. A change to a
  probe that exists goes on `probe/<probe>/<what changes>`, which runs the
  same probe; a branch under `probe/` named for no probe starts a run that
  fails at its plan.
- **By hand**, for a probe on any branch, the default one among them: the
  *Probe* workflow, given the probe, and where they are to differ from the
  probe's own, the library's commit and the runners.
- **A runner whose queue is long is taken only where it is asked for.**
  A run gives every runner's lines when its last runner has ended, so one
  runner waiting for a machine keeps back what the others found; and one
  that never gets a machine is cancelled at the limit and leaves the run
  failed, though nothing that ran did. Such runners are a probe's
  `optional-runners`, macOS unless it says other: a run started by hand
  with the workflow's `optional-runners` takes them too, and a run
  started by a push never does. Whether macOS is still such a runner is
  to be looked at again from time to time.

What a run gives is its summary: the runners with their processors, what
agreed, what did not, and each runner's lines; and the same lines as files
kept two weeks.

### Long runs

A runner may take 15 minutes and no more; `plan.sh` refuses a probe that asks
for longer. A question that would take longer is put to whoever owns the
repository before anything is run, with what it would cost and why a shorter
probe would not answer it.

## Keeping one, and retiring one

- **A probe is kept only when its question comes back.** Say so to whoever
  owns the repository; if they agree it becomes a pull request to the default
  branch, with its row in `tools/probes/README.md`: what it asks, and of
  which library.
- **A kept probe is retired by a pull request too**, which removes its folder
  and its row: when its question is settled, or when it has become a test of
  the project it probes, which is where a check that must keep passing
  belongs.
- **The workflow, its scripts and this rule change by pull request**, like
  everything on the default branch. A probe branch may change them to try a
  change, and nothing of that reaches the default branch but by a pull
  request of its own.
