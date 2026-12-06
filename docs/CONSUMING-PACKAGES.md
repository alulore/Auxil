# Consuming Auxil

Auxil is published on [nuget.org](https://www.nuget.org/packages/Auxil). It
restores from the default NuGet source, with no extra feed or credentials.

## Package Reference

```xml
<PackageReference Include="Auxil" Version="0.3.1" />
```

Or install it from the command line:

```powershell
dotnet add package Auxil
```

## Moving off GitHub Packages

Versions up to 0.3.0 were published only to the `alulore` GitHub Packages
feed. Projects that used it can remove that source and its credentials from
their `NuGet.Config` once they reference a version published to nuget.org.
