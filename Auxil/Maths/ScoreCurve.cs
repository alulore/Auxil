using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Auxil.Maths;

/// <summary>
/// Turns a 0 to 1 situation value (hunger, distance, health) into a 0 to 1 score. This is the response curve of
/// utility AI: an NPC scores each option and picks the best. Pick a preset (<see cref="Logistic(double, double)" />
/// for "ignore until it matters, then jump"), or draw your own with <see cref="FromCurve(Curve)" />. Results are
/// the same on every machine because they use <see cref="ExactMath" />. Immutable and thread-safe.
/// </summary>
/// <remarks>
/// <para>
/// Example, <c>Logistic(0.6, 10)</c>: at 0.2 the score is 0.018, at 0.5 it is 0.269, at 0.6 it is 0.5 and at 0.8
/// it is 0.881. The logistic is not stretched to touch 0 and 1 at the ends of the input range; it is the plain
/// <c>1 / (1 + e^(−steepness · (x − midpoint)))</c> cut to 0 to 1.
/// </para>
/// <para>
/// JSON: <c>{ "type": "logistic", "midpoint": 0.6, "steepness": 10 }</c>,
/// <c>{ "type": "curve", "curve": { "shape": "smooth", "points": [[0, 0], [1, 1]] } }</c>,
/// <c>{ "type": "step", "threshold": 0.6 }</c>, <c>{ "type": "linear", "slope": 1, "offset": 0 }</c>,
/// <c>{ "type": "quadratic", "exponent": 2 }</c> and <c>{ "type": "inverse" }</c>. Add <c>"inverted": true</c> to
/// flip any of them.
/// </para>
/// </remarks>
[PublicAPI]
public sealed class ScoreCurve
{
	private readonly Kind _kind;
	private readonly double _first;
	private readonly double _second;
	private readonly Curve? _curve;
	private readonly bool _inverted;

	private ScoreCurve(Kind kind, double first, double second, Curve? curve, bool inverted)
	{
		_kind = kind;
		_first = first;
		_second = second;
		_curve = curve;
		_inverted = inverted;
	}

	/// <summary>The input as it is: 0 scores 0 and 1 scores 1.</summary>
	public static ScoreCurve Linear() => new(Kind.Linear, 1.0, 0.0, null, false);

	/// <summary>A straight line <c>slope · x + offset</c>, cut to 0 to 1.</summary>
	/// <param name="slope">How steeply the score rises. Finite.</param>
	/// <param name="offset">The score at 0. Finite.</param>
	public static ScoreCurve Linear(double slope, double offset)
	{
		RequireFinite(slope, nameof(slope));
		RequireFinite(offset, nameof(offset));
		return new ScoreCurve(Kind.Linear, slope, offset, null, false);
	}

	/// <summary>The input raised to a power, <c>x^exponent</c>: above 1 it ignores low values, below 1 it favours them.</summary>
	/// <param name="exponent">The power. Finite and greater than 0, 2 by default.</param>
	public static ScoreCurve Quadratic(double exponent = 2.0)
	{
		if (!double.IsFinite(exponent) || exponent <= 0.0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(exponent),
				exponent,
				"exponent must be a finite number greater than 0."
			);
		}

		return new ScoreCurve(Kind.Quadratic, exponent, 0.0, null, false);
	}

	/// <summary>An S shape, <c>1 / (1 + e^(−steepness · (x − midpoint)))</c>: low, then a quick rise around the midpoint, then high.</summary>
	/// <param name="midpoint">Where the score is 0.5. Finite, 0.5 by default.</param>
	/// <param name="steepness">How fast it rises. Finite, 10 by default; negative falls instead.</param>
	public static ScoreCurve Logistic(double midpoint = 0.5, double steepness = 10.0)
	{
		RequireFinite(midpoint, nameof(midpoint));
		RequireFinite(steepness, nameof(steepness));
		return new ScoreCurve(Kind.Logistic, midpoint, steepness, null, false);
	}

	/// <summary>0 below the threshold, 1 at or above it.</summary>
	/// <param name="threshold">Where the score jumps to 1. Finite.</param>
	public static ScoreCurve Step(double threshold)
	{
		RequireFinite(threshold, nameof(threshold));
		return new ScoreCurve(Kind.Step, threshold, 0.0, null, false);
	}

	/// <summary>The opposite of the input, <c>1 − x</c>.</summary>
	public static ScoreCurve Inverse() => new(Kind.Inverse, 0.0, 0.0, null, false);

	/// <summary>A hand drawn curve: the score is the curve's value at the input, cut to 0 to 1.</summary>
	/// <param name="curve">The curve to read.</param>
	public static ScoreCurve FromCurve(Curve curve)
	{
		ArgumentNullException.ThrowIfNull(curve);
		return new ScoreCurve(Kind.Curve, 0.0, 0.0, curve, false);
	}

	/// <summary>The score for <paramref name="x" />. The input is cut to 0 to 1 first and the score is always 0 to 1.</summary>
	/// <param name="x">The situation value. Not NaN.</param>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="x" /> is NaN.</exception>
	public double At(double x)
	{
		if (double.IsNaN(x))
		{
			throw new ArgumentOutOfRangeException(nameof(x), x, "x must not be NaN.");
		}

		double score = Math.Clamp(Raw(Math.Clamp(x, 0.0, 1.0)), 0.0, 1.0);
		return _inverted ? 1.0 - score : score;
	}

	/// <inheritdoc cref="At(double)" />
	public float At(float x) => (float)At((double)x);

	/// <summary>The same curve with the score flipped to <c>1 − score</c>. Inverting twice gives the original back.</summary>
	public ScoreCurve Inverted() => new(_kind, _first, _second, _curve, !_inverted);

	/// <summary>Reads a score curve from JSON, see the type remarks for the format.</summary>
	/// <param name="json">The JSON text.</param>
	/// <exception cref="FormatException">The text is not valid score curve JSON. The message says what is wrong.</exception>
	public static ScoreCurve FromJson(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		try
		{
			using JsonDocument document = JsonDocument.Parse(json);
			return FromElement(document.RootElement);
		}
		catch (JsonException exception)
		{
			throw new FormatException(
				$"Score curve JSON is not valid: {exception.Message}",
				exception
			);
		}
		catch (ArgumentException exception)
		{
			throw new FormatException(
				$"Score curve JSON is not valid: {exception.Message}",
				exception
			);
		}
	}

	/// <summary>Writes the score curve as JSON that <see cref="FromJson(string)" /> reads back to the same curve.</summary>
	public string ToJson()
	{
		ArrayBufferWriter<byte> buffer = new();

		using (Utf8JsonWriter writer = new(buffer))
		{
			writer.WriteStartObject();
			WriteBody(writer);

			if (_inverted)
			{
				writer.WriteBoolean("inverted", true);
			}

			writer.WriteEndObject();
		}

		return Encoding.UTF8.GetString(buffer.WrittenSpan);
	}

	private static ScoreCurve FromElement(JsonElement element)
	{
		if (element.ValueKind != JsonValueKind.Object)
		{
			throw new FormatException("Score curve JSON must be an object with a \"type\".");
		}

		if (
			!element.TryGetProperty("type", out JsonElement typeElement)
			|| typeElement.ValueKind != JsonValueKind.String
		)
		{
			throw new FormatException(
				"Score curve JSON needs a \"type\": linear, quadratic, logistic, step, inverse or curve."
			);
		}

		ScoreCurve curve = typeElement.GetString()?.ToLowerInvariant() switch
		{
			"linear" => Linear(
				ReadNumber(element, "slope", 1.0, "linear"),
				ReadNumber(element, "offset", 0.0, "linear")
			),
			"quadratic" => Quadratic(ReadNumber(element, "exponent", 2.0, "quadratic")),
			"logistic" => Logistic(
				ReadNumber(element, "midpoint", 0.5, "logistic"),
				ReadNumber(element, "steepness", 10.0, "logistic")
			),
			"step" => Step(ReadNumber(element, "threshold", null, "step")),
			"inverse" => Inverse(),
			"curve" => FromCurve(ReadCurve(element)),
			_ => throw new FormatException(
				$"Score curve \"type\" must be linear, quadratic, logistic, step, inverse or curve, not {typeElement.GetRawText()}."
			),
		};

		return ReadInverted(element) ? curve.Inverted() : curve;
	}

	private static double ReadNumber(
		JsonElement element,
		string name,
		double? fallback,
		string type
	)
	{
		if (!element.TryGetProperty(name, out JsonElement value))
		{
			return fallback
				?? throw new FormatException(
					$"Score curve of type \"{type}\" needs a \"{name}\" number."
				);
		}

		if (value.ValueKind != JsonValueKind.Number)
		{
			throw new FormatException(
				$"Score curve \"{name}\" must be a number, not {value.GetRawText()}."
			);
		}

		return value.GetDouble();
	}

	private static Curve ReadCurve(JsonElement element) =>
		element.TryGetProperty("curve", out JsonElement curve)
			? Curve.FromElement(curve)
			: throw new FormatException("Score curve of type \"curve\" needs a \"curve\" object.");

	private static bool ReadInverted(JsonElement element)
	{
		if (!element.TryGetProperty("inverted", out JsonElement value))
		{
			return false;
		}

		return value.ValueKind switch
		{
			JsonValueKind.True => true,
			JsonValueKind.False => false,
			_ => throw new FormatException(
				$"Score curve \"inverted\" must be true or false, not {value.GetRawText()}."
			),
		};
	}

	private static void RequireFinite(double value, string name)
	{
		if (!double.IsFinite(value))
		{
			throw new ArgumentOutOfRangeException(name, value, $"{name} must be a finite number.");
		}
	}

	private double Raw(double x) =>
		_kind switch
		{
			Kind.Linear => (_first * x) + _second,
			Kind.Quadratic => ExactMath.Pow(x, _first),
			Kind.Logistic => 1.0 / (1.0 + ExactMath.Exp(-_second * (x - _first))),
			Kind.Step => x >= _first ? 1.0 : 0.0,
			Kind.Inverse => 1.0 - x,
			_ => _curve?.At(x) ?? 0.0,
		};

	private void WriteBody(Utf8JsonWriter writer)
	{
		writer.WriteString("type", _kind.ToString().ToLowerInvariant());

		switch (_kind)
		{
			case Kind.Linear:
				writer.WriteNumber("slope", _first);
				writer.WriteNumber("offset", _second);
				break;
			case Kind.Quadratic:
				writer.WriteNumber("exponent", _first);
				break;
			case Kind.Logistic:
				writer.WriteNumber("midpoint", _first);
				writer.WriteNumber("steepness", _second);
				break;
			case Kind.Step:
				writer.WriteNumber("threshold", _first);
				break;
			case Kind.Curve:
				writer.WritePropertyName("curve");
				_curve?.WriteTo(writer);
				break;
			case Kind.Inverse:
			default:
				break;
		}
	}

	private enum Kind
	{
		Linear,
		Quadratic,
		Logistic,
		Step,
		Inverse,
		Curve,
	}
}
