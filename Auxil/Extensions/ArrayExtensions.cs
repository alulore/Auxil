namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with arrays.</summary>
[PublicAPI]
public static class ArrayExtensions
{
	/// <param name="array">The source array.</param>
	extension<T>(T[] array)
	{
		/// <summary>Returns a new array with the element appended.</summary>
		/// <param name="element">The element to append.</param>
		public T[] Add(T element)
		{
			ArgumentNullException.ThrowIfNull(array);

			return [.. array, element];
		}

		/// <summary>Returns a new array with the elements appended.</summary>
		/// <param name="args">The elements to append.</param>
		public T[] Add(params T[] args)
		{
			ArgumentNullException.ThrowIfNull(array);
			ArgumentNullException.ThrowIfNull(args);

			return [.. array, .. args];
		}

		/// <summary>Returns a new array with the other array's elements appended.</summary>
		/// <param name="otherArray">The array whose elements are appended.</param>
		public T[] AddRange(T[] otherArray)
		{
			ArgumentNullException.ThrowIfNull(array);
			ArgumentNullException.ThrowIfNull(otherArray);

			return [.. array, .. otherArray];
		}
	}

	/// <param name="charArray">The characters to convert.</param>
	extension(char[] charArray)
	{
		/// <summary>Returns the characters as an array of single-character strings.</summary>
		public string[] ToStringArray() => Array.ConvertAll(charArray, c => c.ToString());
	}
}
