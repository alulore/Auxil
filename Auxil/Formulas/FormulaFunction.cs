namespace Auxil.Formulas;

/// <summary>A function of your own that a formula can call, such as <c>price_of(3)</c>.</summary>
/// <param name="arguments">The worked out arguments, as many as were declared.</param>
/// <returns>The result. It must not throw.</returns>
[PublicAPI]
public delegate double FormulaFunction(ReadOnlySpan<double> arguments);
