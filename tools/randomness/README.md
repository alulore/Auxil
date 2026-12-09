# Randomness tools

- `bun tools/randomness/reference.ts` prints the reference values from an independent TypeScript implementation. `Auxil.Tests/Randomness/CrossLanguageTests.cs` asserts the same lines, so C# and TypeScript must agree.
- `dotnet run tools/randomness/report.cs` runs the statistical battery with fixed seeds, prints one PASS or FAIL line per check, then speeds, and exits 1 if any check fails.
