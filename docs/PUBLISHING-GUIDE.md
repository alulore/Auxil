# Publishing Auxil

Auxil is published to [nuget.org](https://www.nuget.org/packages/Auxil) from
the `alulore/Auxil` repository. The workflow builds and tests the solution for
pushes to `production` and pull requests targeting `production`. It publishes
only when a push to `production` changes `<Version>` to one that has no tag yet.

nuget.org does not let anyone delete a published version, only unlist it, so
every release is permanent.

## Release a version

1. In a pull request, update `<Version>` in `Auxil/Auxil.csproj` and add the
   release notes to `CHANGELOG.md`. The build marks the pull request with a
   warning that merging it publishes that version.
2. Merge it. The workflow builds, tests and publishes `Auxil` with its symbols
   package, then tags the merged commit `v<version>`.

Do not create the tag by hand: a version that already has a tag is not
published. If a run fails, re-run its failed jobs; a later merge does not
publish the version.

## Signing in to nuget.org

The workflow uses
[Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing):
`NuGet/login` exchanges the job's GitHub OIDC token for an API key that lasts
one hour. No long-lived key is stored in the repository.

It needs, once:

- A Trusted Publishing policy on nuget.org for repository owner `alulore`,
  repository `Auxil` and workflow file `publish.yml`, with Environment left
  empty. Its package scope must allow pushing new packages and cover `Auxil`.
  A new policy can start out active for only 7 days; publish once within that
  window, or restart the window on nuget.org.
- A `NUGET_USER` repository secret holding the nuget.org user name (the
  profile name, not the email address) that owns the policy.
