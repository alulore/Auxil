using System.Globalization;

namespace Auxil.Tests.Extensions;

internal static class CultureScope
{
	/// <summary>Runs the action with the current culture set to the named culture, then restores the original.</summary>
	/// <param name="cultureName">The culture to use, for example <c>tr-TR</c>.</param>
	/// <param name="action">The code to run.</param>
	public static void Run(string cultureName, Action action)
	{
		CultureInfo original = CultureInfo.CurrentCulture;

		try
		{
			CultureInfo.CurrentCulture = new CultureInfo(cultureName);
			action();
		}
		finally
		{
			CultureInfo.CurrentCulture = original;
		}
	}
}
