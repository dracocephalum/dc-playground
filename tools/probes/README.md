# probes

The probes kept in this repository, and what runs them:
[`docs/rules/probes.md`](../../docs/rules/probes.md) has what a probe is, its
folder, how one is run and what it may write.

| Probe | Asks | Of |
|---|---|---|
| [`package-read`](package-read/Program.cs) | whether a probe can read a package of a registry that asks a token, and that the token stays with the step that builds: the worked example of reading a package | `Fortrania.Runtime`, a package |
| [`kernel-bits`](kernel-bits/Program.cs) | whether a product of matrices comes to the same bits on every machine, at every level of fused arithmetic and every width of vector, with rows together and apart | `dracocephalum/dc-numerics` |
| [`kernel-lines`](kernel-lines/Program.cs) | what it costs a product of matrices that the columns of its first matrix start within a line of the cache, on each machine: the same product with them on lines over the product as an array lies | `dracocephalum/dc-numerics` |
| [`topology`](topology/Program.cs) | what a machine reports of its processor, of what the kernel plans by: its vectors and which the platform prefers, its caches, its cores, the size of a page, and the family, model and name a list of processors is matched by | the platform; `dracocephalum/dc-numerics` is checked out beside it and not yet read |

It is no component: a probe is one console project, built by the workflow
alone, with the library it probes checked out beside it or its packages
read from a registry.

    bash tools/probes/build.sh <probe> [<the library's folder>]
    bash tools/probes/run.sh <probe> <the file to write> [<the library's folder>]

build and run one on this machine, given `jq`, and the library's source or
the token that reads its packages in `GITHUB_PACKAGES_TOKEN`.
