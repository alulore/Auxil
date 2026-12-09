namespace Auxil.Maths;

/// <summary>Names every ease in <see cref="Ease" />, so data files can pick one. See <see cref="Ease.Apply(EaseKind, double)" />.</summary>
[PublicAPI]
public enum EaseKind
{
	/// <summary>The <see cref="Ease.Linear(double)" /> ease.</summary>
	Linear,

	/// <summary>The <see cref="Ease.InQuad(double)" /> ease.</summary>
	InQuad,

	/// <summary>The <see cref="Ease.OutQuad(double)" /> ease.</summary>
	OutQuad,

	/// <summary>The <see cref="Ease.InOutQuad(double)" /> ease.</summary>
	InOutQuad,

	/// <summary>The <see cref="Ease.InCubic(double)" /> ease.</summary>
	InCubic,

	/// <summary>The <see cref="Ease.OutCubic(double)" /> ease.</summary>
	OutCubic,

	/// <summary>The <see cref="Ease.InOutCubic(double)" /> ease.</summary>
	InOutCubic,

	/// <summary>The <see cref="Ease.InQuart(double)" /> ease.</summary>
	InQuart,

	/// <summary>The <see cref="Ease.OutQuart(double)" /> ease.</summary>
	OutQuart,

	/// <summary>The <see cref="Ease.InOutQuart(double)" /> ease.</summary>
	InOutQuart,

	/// <summary>The <see cref="Ease.InQuint(double)" /> ease.</summary>
	InQuint,

	/// <summary>The <see cref="Ease.OutQuint(double)" /> ease.</summary>
	OutQuint,

	/// <summary>The <see cref="Ease.InOutQuint(double)" /> ease.</summary>
	InOutQuint,

	/// <summary>The <see cref="Ease.InSine(double)" /> ease.</summary>
	InSine,

	/// <summary>The <see cref="Ease.OutSine(double)" /> ease.</summary>
	OutSine,

	/// <summary>The <see cref="Ease.InOutSine(double)" /> ease.</summary>
	InOutSine,

	/// <summary>The <see cref="Ease.InExpo(double)" /> ease.</summary>
	InExpo,

	/// <summary>The <see cref="Ease.OutExpo(double)" /> ease.</summary>
	OutExpo,

	/// <summary>The <see cref="Ease.InOutExpo(double)" /> ease.</summary>
	InOutExpo,

	/// <summary>The <see cref="Ease.InCirc(double)" /> ease.</summary>
	InCirc,

	/// <summary>The <see cref="Ease.OutCirc(double)" /> ease.</summary>
	OutCirc,

	/// <summary>The <see cref="Ease.InOutCirc(double)" /> ease.</summary>
	InOutCirc,

	/// <summary>The <see cref="Ease.InBack(double)" /> ease.</summary>
	InBack,

	/// <summary>The <see cref="Ease.OutBack(double)" /> ease.</summary>
	OutBack,

	/// <summary>The <see cref="Ease.InOutBack(double)" /> ease.</summary>
	InOutBack,

	/// <summary>The <see cref="Ease.InElastic(double)" /> ease.</summary>
	InElastic,

	/// <summary>The <see cref="Ease.OutElastic(double)" /> ease.</summary>
	OutElastic,

	/// <summary>The <see cref="Ease.InOutElastic(double)" /> ease.</summary>
	InOutElastic,

	/// <summary>The <see cref="Ease.InBounce(double)" /> ease.</summary>
	InBounce,

	/// <summary>The <see cref="Ease.OutBounce(double)" /> ease.</summary>
	OutBounce,

	/// <summary>The <see cref="Ease.InOutBounce(double)" /> ease.</summary>
	InOutBounce,
}
