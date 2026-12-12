# Maths

`Auxil.Maths` has curves, easing, fading and smoothing for animation, scoring and simulation, plus `ExactMath`, which gives the same bits for trigonometry, exponentials, logarithms and powers on every machine. Reach for it when a number feeds saved or shared state, or when you want to read a value off a hand-drawn curve.

Everything here uses only exactly rounded operations (`+ - * /` and `Math.Sqrt`) or `ExactMath`, so results are identical across platforms. For linear interpolation and clamping use `double.Lerp` and `Math.Clamp`, which .NET already has. See also [Randomness](randomness.md) and [Procedural](procedural.md).

## Curve

A `Curve` is defined by keyframe points and read with `At(x)`. Outside the points, the end values are held. The points may be given in any order, every value must be finite, and no two points may share an X, or the constructor throws `ArgumentException`. A curve is immutable and thread-safe.

```csharp
using Auxil.Maths;

Curve falloff = new(CurveShape.Smooth, (0, 1), (7, 1), (17, 0.6), (50, 0));
double a = falloff.At(12);      // 0.8363636363636364
double b = falloff.At(0);       // 1
double c = falloff.At(100);     // 0, the last value is held
```

`CurveShape.Linear` draws straight lines. `CurveShape.Smooth` is a monotone cubic spline that never overshoots between points. `CurveShape.Step` holds each value until the next point:

```csharp
Curve steps = new(CurveShape.Step, (0, 0), (10, 5), (20, 9));
double before = steps.At(9.9);     // 0
double at = steps.At(10);          // 5
```

Curves read and write JSON, so designers or config files can draw them. The shape is `linear` (the default), `smooth` or `step`.

```csharp
string json = falloff.ToJson();         // {"shape":"smooth","points":[[0,1],[7,1],[17,0.6],[50,0]]}
Curve back = Curve.FromJson(json);
double same = back.At(12);              // 0.8363636363636364
```

`FromJson` throws `FormatException` with a message that says what is wrong, for example `Curve JSON needs a "points" array of [x, y] pairs.`

## Curves

`Curves` has small helpers for mapping a number between ranges and for smooth steps. None of them clamps, except `RemapClamped`.

```csharp
double t = Curves.InverseLerp(10, 20, 15);          // 0.5
double beyond = Curves.InverseLerp(10, 20, 30);     // 2, not clamped
double mapped = Curves.Remap(5, 0, 10, 100, 200);   // 150
double out1 = Curves.Remap(15, 0, 10, 100, 200);    // 250
double out2 = Curves.RemapClamped(15, 0, 10, 100, 200);   // 200
double s1 = Curves.SmoothStep(0, 1, 0.25);          // 0.15625
double s2 = Curves.SmootherStep(0, 1, 0.25);        // 0.103515625
```

## ScoreCurve

A `ScoreCurve` turns a 0 to 1 value into a 0 to 1 score. The input is cut to 0 to 1 first, and the output is always 0 to 1. Use it for ranking and prioritising: how urgent is a task, how relevant is a result, how much should a stale item count.

```csharp
ScoreCurve urgency = ScoreCurve.Logistic(0.6, 10);
double low = urgency.At(0.2);       // 0.017986209962091566
double mid = urgency.At(0.6);       // 0.5
double high = urgency.At(0.8);      // 0.8807970779778825
double flipped = urgency.Inverted().At(0.8);    // 0.11920292202211746
```

The presets are `Linear(slope, offset)`, `Quadratic(exponent)`, `Logistic(midpoint, steepness)`, `Step(threshold)` and `Inverse()`. `FromCurve(curve)` uses a [`Curve`](#curve) you drew:

```csharp
double quad = ScoreCurve.Quadratic().At(0.5);           // 0.25
double drawn = ScoreCurve.FromCurve(new Curve(CurveShape.Smooth, (0, 0), (0.5, 0.2), (1, 1))).At(0.75);   // 0.5625
string spec = urgency.ToJson();        // {"type":"logistic","midpoint":0.6,"steepness":10}
double cube = ScoreCurve.FromJson("""{ "type": "quadratic", "exponent": 3 }""").At(0.5);   // 0.125
```

`At(double.NaN)` throws `ArgumentOutOfRangeException`. `FromJson` throws `FormatException` for bad input.

## Ease

`Ease` has the standard easing functions that reshape a progress value from 0 to 1: `Quad`, `Cubic`, `Quart`, `Quint`, `Sine`, `Expo`, `Circ`, `Back`, `Elastic` and `Bounce`, each as `In`, `Out` and `InOut`, plus `Linear`. Each maps 0 to 0 and 1 to 1 exactly. Input outside 0 to 1 is not clamped, so `Back` and `Elastic` overshoot by design, and the `Circ` eases give `NaN` out of range.

```csharp
double a = Ease.OutCubic(0.5);          // 0.875
double b = Ease.InOutQuad(0.25);        // 0.125
double c = Ease.OutBack(0.8);           // 1.04645056, overshoots 1
double mixed = double.Lerp(10, 20, Ease.OutCubic(0.5));   // 18.75
```

`EaseKind` names every ease, so a data file can pick one:

```csharp
EaseKind kind = Enum.Parse<EaseKind>("inoutsine", ignoreCase: true);
double bounce = Ease.Apply(EaseKind.OutBounce, 0.5);      // 0.765625
```

## Fade

`Fade` reduces a value over time. Use the same time unit for `halfLife`, `duration` and `elapsed`. Time arguments must be finite and not negative, and half-lives and durations must be above 0.

```csharp
double half = Fade.Factor(30, 30);          // 0.5, what is left after one half-life
double quarter = Fade.Factor(30, 60);       // 0.25
double score = Fade.HalfLife(80, 10, 25);   // 14.142135623730951
double toward = Fade.Toward(0, 100, 5, 5);  // 50, halves the gap each half-life
double line = Fade.Linear(10, 4, 1);        // 7.5, straight down to 0 over 4
```

`Toward` does not depend on the step size: one step of 1 gives 12.944943670387588, and two steps of 0.5 give the same value.

## Smooth

`Smooth.Damp` moves a value toward a moving target with a critically damped spring. Call it every frame or tick, and keep the velocity between calls, starting at 0. It does not overshoot a fixed target. There are overloads for `Vector2` and `Vector3`, where `maxSpeed` limits the length of the movement.

```csharp
double position = 0;
double velocity = 0;
position = Smooth.Damp(position, 10, ref velocity, smoothTime: 0.5, deltaTime: 0.1);
// position 0.6155193555010499, velocity 10.72512073657023
position = Smooth.Damp(position, 10, ref velocity, smoothTime: 0.5, deltaTime: 0.1);
// position 1.912078645890011, velocity 14.378526851751092
```

`smoothTime` must be above 0 and `deltaTime` must not be negative, or the call throws `ArgumentOutOfRangeException`.

## ExactMath

`Math.Sin` and its relatives call the platform's maths library, whose last bit can differ between machines and .NET versions. `ExactMath` computes `Sin`, `Cos`, `Tan`, `Atan`, `Atan2`, `Exp`, `Exp2`, `Log`, `Log2`, `Pow` and `Sqrt` with plain arithmetic, so the bits are the same everywhere. Results are accurate to about 1 ulp (2 for `Tan`). Special values follow `Math`: `Log(-1)` is `NaN`, and `Pow(x, 0)` is 1. There are only `double` overloads.

```csharp
double sin = ExactMath.Sin(1.0);        // 0.8414709848078965
long bits = BitConverter.DoubleToInt64Bits(sin);    // 0x3FEAED548F090CEE on every machine
double e = ExactMath.Exp(1);            // 2.718281828459045
double ln = ExactMath.Log(10);          // 2.302585092994046
double p = ExactMath.Pow(10, 0.5);      // 3.1622776601683795
double angle = ExactMath.Atan2(1, -1);  // 2.356194490192345
double huge = ExactMath.Sin(1e22);      // -0.8522008497671888, huge arguments are handled exactly
```

It is slower than `Math.Sin`. Use it where a result feeds a save file, a replay, a lock-step simulation or a test that compares exact values, and keep `Math` for everything else. `Ease`, `Fade`, `ScoreCurve` and `Smooth` already use it.
