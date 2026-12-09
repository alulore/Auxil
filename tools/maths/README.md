# Maths tools

- `bun tools/maths/reference.ts` prints exact result bits from an independent TypeScript implementation of `ExactMath` (the same algorithms on plain JavaScript numbers). `Auxil.Tests/Maths/ExactMathCrossLanguageTests.cs` asserts the same lines, so C# and TypeScript must agree bit for bit.
- `dotnet run -c Release tools/maths/accuracy.cs` prints the worst error of each `ExactMath` function against `Math.*` over a million random samples (in ulps and as relative error).
- `dotnet run -c Release tools/maths/bench.cs` prints nanoseconds per call for `ExactMath` and `Math.*`. Use `-c Release`: the default Debug build is far slower.
