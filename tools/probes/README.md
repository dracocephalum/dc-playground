# probes

The probes kept in this repository, and what runs them:
[`docs/rules/probes.md`](../../docs/rules/probes.md) has what a probe is, its
folder, how one is run and what it may write.

| Probe | Asks | Of |
|---|---|---|
| [`kernel-bits`](kernel-bits/Program.cs) | whether a product of matrices comes to the same bits on every machine, at every level of fused arithmetic and every width of vector | `fortrania/dc-fortrania` |

It is no component: a probe is one console project, built by the workflow
alone with the library it probes checked out beside it.

    bash tools/probes/run.sh <probe> <the library's folder> <the file to write>

runs one on this machine, given `jq` and the library's source.
