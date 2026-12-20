# TODO

Open items for this repository that are not a ticket yet: steps
initialization could not finish, decisions deferred, manual actions still
owed. Each entry says what would close it, so it can be picked up cold. When
an item becomes real work, open a ticket and remove it from here; when it is
done, remove it. An agent that leaves something unfinished, blocked, or
undecided adds it here rather than mentioning it once in a conversation.

## Initialization

- [ ] **The first project holds a stand-in type and no more.** `Scaffold`
      and `ScaffoldTests`, under `tools/probing/`, exist so that the
      component builds and the test runner has a test to find. Close by:
      removing both in the change that adds the first helper for probes,
      and the paragraph and the note that name them in
      `tools/probing/README.md`.
- [ ] **Secret scanning with push protection is not switched on.** The host
      gives it to a public repository for nothing, and switching it on is
      the owner's to do. Close by: switching on secret scanning and push
      protection in the repository's security settings on the host -
      `agentics/rules/source-control/github.md`, *And once it is public*.

## Decisions pending

- [ ] **Choose a licence.** The repository has no `LICENSE` file, which
      makes it all rights reserved although it is public. The options:
      `Apache-2.0` (patent grant, trademark clause, contribution terms -
      the default for anything shared) or `MIT` (shorter; attribution
      only); anything else is the owner's own choice. Either needs the
      copyright holder named. Close by: adding the verbatim text as
      `LICENSE`, and a `NOTICE` beside it for Apache, setting
      `repository.licence` and `repository.copyright-holder` in
      `.agentics.yaml`, and adding a *Licence* section to `README.md` from
      `agentics/templates/root-README.md`.
- [ ] **The repository has no version of its own and no pipeline.** It
      builds as the SDK's default `1.0.0`, and nothing builds it but its
      developers. Offered at initialization and left for later. Close
      by: `agentics/rules/delivery/delivery.md`, *Adopting it*, when
      there is something to publish or a build worth checking on every
      change - the `dev` pipeline alone for the second, and versioning
      first for the first, since the pipeline that publishes needs it.
- [ ] **The convenience libraries of the test stack were kept without
      being confirmed.** `AutoFixture`, `Shouldly` and `DeepEqual` are
      referenced by every test project through `Tests.props`, as shipped.
      Close by: keeping them, or removing from `Tests.props` and
      `Directory.Packages.props` any that is not wanted; the first test
      uses `Shouldly`.
