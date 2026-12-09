using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Auxil.Maths;

/// <summary>
/// A curve defined by keyframe points, read with <see cref="At(double)" />: how grief fades over days, how a
/// price rises with demand, how loud a sound is at a distance. Results are the same on every machine: only
/// <c>+ - * /</c> and <c>Math.Sqrt</c> are used. Immutable and thread-safe.
/// </summary>
/// <remarks>
/// <para>
/// Outside the range of the points the end values are held: <c>At(x)</c> for <c>x</c> before the first point is
/// the first point's Y, after the last point it is the last point's Y. <see cref="CurveShape.Smooth" /> is a
/// monotone cubic Hermite spline (Fritsch and Carlson, 1980, "Monotone piecewise cubic interpolation"): between
/// two points it never goes above or below them, and it is flat where neighbouring segments change direction.
/// The last bit of rounding could push a value about 1 ulp past a neighbouring point, so each segment's result is
/// cut to the range of its two end values.
/// </para>
/// <para>
/// JSON is <c>{ "shape": "smooth", "points": [[0, 1], [7, 1], [17, 0.6], [50, 0]] }</c>. The shape is
/// <c>linear</c> (the default when left out), <c>smooth</c> or <c>step</c>, case-insensitive.
/// </para>
/// </remarks>
[PublicAPI]
public sealed class Curve
{
	private readonly double[] _xs;
	private readonly double[] _ys;
	private readonly double[] _slopes;

	/// <summary>Creates a curve. The points may be in any order and are sorted by X.</summary>
	/// <param name="shape">How the points are joined.</param>
	/// <param name="points">At least one point. Every X and Y must be finite, and no two X may be equal.</param>
	/// <exception cref="ArgumentException">There are no points, a value is not finite, or two points share an X.</exception>
	public Curve(CurveShape shape, params ReadOnlySpan<(double X, double Y)> points)
		: this(shape, (IEnumerable<(double X, double Y)>)points.ToArray()) { }

	/// <summary>Creates a curve from a sequence of points. See <see cref="Curve(CurveShape, ReadOnlySpan{ValueTuple{double, double}})" />.</summary>
	/// <param name="shape">How the points are joined.</param>
	/// <param name="points">At least one point. Every X and Y must be finite, and no two X may be equal.</param>
	/// <exception cref="ArgumentException">There are no points, a value is not finite, or two points share an X.</exception>
	public Curve(CurveShape shape, IEnumerable<(double X, double Y)> points)
	{
		ArgumentNullException.ThrowIfNull(points);

		if (!Enum.IsDefined(shape))
		{
			throw new ArgumentOutOfRangeException(nameof(shape), shape, "Unknown curve shape.");
		}

		(double X, double Y)[] sorted = [.. points.OrderBy(point => point.X)];
		Validate(sorted);
		Shape = shape;
		Points = sorted;
		_xs = [.. sorted.Select(point => point.X)];
		_ys = [.. sorted.Select(point => point.Y)];
		_slopes = shape == CurveShape.Smooth ? MonotoneSlopes(_xs, _ys) : [];
	}

	/// <summary>How the points are joined.</summary>
	public CurveShape Shape { get; }

	/// <summary>The points, sorted by X.</summary>
	public IReadOnlyList<(double X, double Y)> Points { get; }

	/// <summary>The value of the curve at <paramref name="x" />. Before the first point and after the last point the end values are held.</summary>
	/// <param name="x">Where to read the curve. NaN gives NaN.</param>
	public double At(double x)
	{
		if (double.IsNaN(x))
		{
			return x;
		}

		int last = _xs.Length - 1;

		if (x <= _xs[0])
		{
			return _ys[0];
		}

		if (x >= _xs[last])
		{
			return _ys[last];
		}

		int index = SegmentOf(x);

		return Shape switch
		{
			CurveShape.Step => _ys[index],
			CurveShape.Smooth => Hermite(index, x),
			_ => Line(index, x),
		};
	}

	/// <inheritdoc cref="At(double)" />
	public float At(float x) => (float)At((double)x);

	/// <summary>Reads a curve from JSON such as <c>{ "shape": "smooth", "points": [[0, 1], [7, 1], [17, 0.6], [50, 0]] }</c>.</summary>
	/// <param name="json">The JSON text.</param>
	/// <exception cref="FormatException">The text is not valid curve JSON. The message says what is wrong.</exception>
	public static Curve FromJson(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		try
		{
			using JsonDocument document = JsonDocument.Parse(json);
			return FromElement(document.RootElement);
		}
		catch (JsonException exception)
		{
			throw new FormatException($"Curve JSON is not valid: {exception.Message}", exception);
		}
		catch (ArgumentException exception)
		{
			throw new FormatException($"Curve JSON is not valid: {exception.Message}", exception);
		}
	}

	/// <summary>Writes the curve as JSON that <see cref="FromJson(string)" /> reads back to the same curve. Numbers use the invariant culture.</summary>
	public string ToJson()
	{
		ArrayBufferWriter<byte> buffer = new();

		using (Utf8JsonWriter writer = new(buffer))
		{
			WriteTo(writer);
		}

		return Encoding.UTF8.GetString(buffer.WrittenSpan);
	}

	internal static Curve FromElement(JsonElement element)
	{
		if (element.ValueKind != JsonValueKind.Object)
		{
			throw new FormatException(
				"Curve JSON must be an object with \"shape\" and \"points\"."
			);
		}

		CurveShape shape = CurveShape.Linear;

		if (element.TryGetProperty("shape", out JsonElement shapeElement))
		{
			shape = ReadShape(shapeElement);
		}

		if (!element.TryGetProperty("points", out JsonElement pointsElement))
		{
			throw new FormatException("Curve JSON needs a \"points\" array of [x, y] pairs.");
		}

		return new Curve(shape, ReadPoints(pointsElement));
	}

	internal void WriteTo(Utf8JsonWriter writer)
	{
		writer.WriteStartObject();
		writer.WriteString("shape", Shape.ToString().ToLowerInvariant());
		writer.WriteStartArray("points");

		foreach ((double x, double y) in Points)
		{
			writer.WriteStartArray();
			writer.WriteNumberValue(x);
			writer.WriteNumberValue(y);
			writer.WriteEndArray();
		}

		writer.WriteEndArray();
		writer.WriteEndObject();
	}

	private static CurveShape ReadShape(JsonElement element)
	{
		string? text = element.ValueKind == JsonValueKind.String ? element.GetString() : null;

		return text?.ToLowerInvariant() switch
		{
			"linear" => CurveShape.Linear,
			"smooth" => CurveShape.Smooth,
			"step" => CurveShape.Step,
			_ => throw new FormatException(
				$"Curve \"shape\" must be \"linear\", \"smooth\" or \"step\", not {element.GetRawText()}."
			),
		};
	}

	private static List<(double X, double Y)> ReadPoints(JsonElement element)
	{
		if (element.ValueKind != JsonValueKind.Array)
		{
			throw new FormatException("Curve \"points\" must be an array of [x, y] pairs.");
		}

		List<(double X, double Y)> points = [];
		int index = 0;

		foreach (JsonElement pair in element.EnumerateArray())
		{
			if (
				pair.ValueKind != JsonValueKind.Array
				|| pair.GetArrayLength() != 2
				|| pair.EnumerateArray().Any(value => value.ValueKind != JsonValueKind.Number)
			)
			{
				throw new FormatException(
					$"Curve point {index} must be a pair of numbers [x, y], not {pair.GetRawText()}."
				);
			}

			points.Add((pair[0].GetDouble(), pair[1].GetDouble()));
			index++;
		}

		return points;
	}

	private static void Validate((double X, double Y)[] points)
	{
		if (points.Length == 0)
		{
			throw new ArgumentException("A curve needs at least one point.", nameof(points));
		}

		for (int i = 0; i < points.Length; i++)
		{
			if (!double.IsFinite(points[i].X) || !double.IsFinite(points[i].Y))
			{
				throw new ArgumentException(
					$"Curve point {i} ({points[i].X}, {points[i].Y}) must have finite X and Y.",
					nameof(points)
				);
			}

			if (i > 0 && points[i].X == points[i - 1].X)
			{
				throw new ArgumentException(
					$"Curve points must have different X values, but two points are at X = {points[i].X}.",
					nameof(points)
				);
			}
		}
	}

	private static double[] MonotoneSlopes(double[] xs, double[] ys)
	{
		int count = xs.Length;
		double[] slopes = new double[count];

		if (count < 2)
		{
			return slopes;
		}

		double[] secants = new double[count - 1];

		for (int i = 0; i < count - 1; i++)
		{
			secants[i] = (ys[i + 1] - ys[i]) / (xs[i + 1] - xs[i]);
		}

		slopes[0] = secants[0];
		slopes[count - 1] = secants[count - 2];

		for (int i = 1; i < count - 1; i++)
		{
			slopes[i] =
				secants[i - 1] * secants[i] <= 0.0 ? 0.0 : (secants[i - 1] + secants[i]) / 2.0;
		}

		for (int i = 0; i < count - 1; i++)
		{
			LimitSegment(slopes, secants[i], i);
		}

		return slopes;
	}

	private static void LimitSegment(double[] slopes, double secant, int index)
	{
		if (secant == 0.0)
		{
			slopes[index] = 0.0;
			slopes[index + 1] = 0.0;
			return;
		}

		double alpha = slopes[index] / secant;
		double beta = slopes[index + 1] / secant;
		double squares = (alpha * alpha) + (beta * beta);

		if (squares > 9.0)
		{
			double scale = 3.0 / Math.Sqrt(squares);
			slopes[index] = scale * alpha * secant;
			slopes[index + 1] = scale * beta * secant;
		}
	}

	private int SegmentOf(double x)
	{
		int low = 0;
		int high = _xs.Length - 1;

		while (high - low > 1)
		{
			int middle = low + ((high - low) / 2);

			if (_xs[middle] <= x)
			{
				low = middle;
			}
			else
			{
				high = middle;
			}
		}

		return low;
	}

	private double Line(int index, double x)
	{
		double t = (x - _xs[index]) / (_xs[index + 1] - _xs[index]);
		return _ys[index] + ((_ys[index + 1] - _ys[index]) * t);
	}

	private double Hermite(int index, double x)
	{
		double width = _xs[index + 1] - _xs[index];
		double t = (x - _xs[index]) / width;
		double t2 = t * t;
		double t3 = t2 * t;
		double startWeight = (2.0 * t3) - (3.0 * t2) + 1.0;
		double startSlopeWeight = t3 - (2.0 * t2) + t;
		double endWeight = (-2.0 * t3) + (3.0 * t2);
		double endSlopeWeight = t3 - t2;
		double value =
			(startWeight * _ys[index])
			+ (startSlopeWeight * width * _slopes[index])
			+ (endWeight * _ys[index + 1])
			+ (endSlopeWeight * width * _slopes[index + 1]);
		return Math.Clamp(
			value,
			Math.Min(_ys[index], _ys[index + 1]),
			Math.Max(_ys[index], _ys[index + 1])
		);
	}
}
