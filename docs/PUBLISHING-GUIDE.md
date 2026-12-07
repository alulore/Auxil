# Publishing Auxil

Auxil is published to [nuget.org](https://www.nuget.org/packages/Auxil) from
the `alulore/Auxil` repository. The workflow builds and tests the solution for
pushes to `production` and pull requests targeting `production`. Only version
tags publish a package.

nuget.org does not let anyone delete a published version, only unlist it, so
every tag is a permanent release.

## Release a version

1. Update `<Version>` in `Auxil/Auxil.csproj`.
2. Add the release notes to `CHANGELOG.md`.
3. Run `dotnet test Auxil.sln` locally.
4. Create and push a tag with the `v` prefix.

```bash
git tag -a v0.4.0 -m "Release Auxil 0.4.0"
git push origin v0.4.0
```

The tag without the `v` prefix must match `<Version>` in the project file, or
the workflow stops before packing. For example, `v0.4.0` publishes `Auxil`
version `0.4.0`, with its symbols package.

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
