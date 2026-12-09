using System.Globalization;

namespace Auxil.Tests.Language;

/// <summary>Runs code with another current culture and puts the old one back.</summary>
internal static class CultureScope
{
	public static T Run<T>(string cultureName, Func<T> action)
	{
		CultureInfo previous = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

		try
		{
			return action();
		}
		finally
		{
			CultureInfo.CurrentCulture = previous;
		}
	}
}
