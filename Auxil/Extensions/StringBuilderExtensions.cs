using System.Text;
using Auxil.Common.Text;

namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with <see cref="StringBuilder"/> instances.</summary>
[PublicAPI]
public static class StringBuilderExtensions
{
	/// <param name="sb">The builder to append to.</param>
	extension(StringBuilder sb)
	{
		/// <summary>Appends the character sequence for the given newline style.</summary>
		/// <param name="newLineCharacter">The newline style to append.</param>
		public StringBuilder NewLine(
			NewLineCharacter newLineCharacter = NewLineCharacter.LineFeed
		) => sb.Append(Utilities.NewLine.GetCharacterByType(newLineCharacter));

		/// <summary>Appends the value followed by a newline.</summary>
		/// <param name="value">The value to append.</param>
		/// <param name="newLineCharacter">The newline style to append.</param>
		public StringBuilder AppendWithNewLine(
			string? value,
			NewLineCharacter newLineCharacter = NewLineCharacter.LineFeed
		) => sb.Append(value).Append(Utilities.NewLine.GetCharacterByType(newLineCharacter));

		/// <summary>Removes the last user-visible characters (grapheme clusters), treating a CRLF pair as a single character when requested.</summary>
		/// <param name="count">The number of characters to remove.</param>
		/// <param name="treatEndCharacterAsOne">Whether a trailing CRLF pair counts as a single character.</param>
		public StringBuilder RemoveLast(int count = 1, bool treatEndCharacterAsOne = true)
		{
			if (count < 1)
			{
				return sb;
			}

			long window = 4L * count + 8;

			while (true)
			{
				int cut = TailCutLength(sb, count, window, treatEndCharacterAsOne);
				bool isWholeBuilder = window >= sb.Length;

				if (
					isWholeBuilder
					|| cut == TailCutLength(sb, count, window * 2, treatEndCharacterAsOne)
				)
				{
					sb.Length -= cut;

					return sb;
				}

				window *= 2;
			}
		}

		/// <summary>Appends the given number of tab characters.</summary>
		/// <param name="level">The number of tabs to append.</param>
		public StringBuilder Tab(int level = 1) => sb.Append("\t".Repeat(level));

		/// <summary>Inserts the value at the start of the builder.</summary>
		/// <param name="value">The value to insert.</param>
		public StringBuilder Prepend(string? value) => sb.Insert(0, value);

		/// <summary>Returns a new builder containing a copy of the current content.</summary>
		public StringBuilder Duplicate() => new(sb.ToString());

		/// <summary>Returns the last characters without removing them.</summary>
		/// <param name="count">The number of characters to peek; values out of range produce an empty string.</param>
		public string PeekBack(int count = 1)
		{
			ArgumentNullException.ThrowIfNull(sb);

			if (count < 1 || count > sb.Length)
			{
				return string.Empty;
			}

			return sb.ToString(sb.Length - count, count);
		}
	}

	extension(StringBuilder sb)
	{
		/// <summary>Whether the builder contains no characters.</summary>
		public bool IsEmpty => sb.Length == 0;
	}

	/// <summary>Returns how many UTF-16 units the last graphemes take, measured on a tail window of the builder.</summary>
	/// <param name="sb">The builder.</param>
	/// <param name="count">The number of graphemes to cut.</param>
	/// <param name="window">The number of trailing units to look at.</param>
	/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as one character.</param>
	private static int TailCutLength(
		StringBuilder sb,
		int count,
		long window,
		bool treatNewLineAsSingle
	)
	{
		int tailLength = (int)Math.Min(sb.Length, window);

		return TextCuts.RightCutLength(
			sb.ToString(sb.Length - tailLength, tailLength),
			count,
			treatNewLineAsSingle
		);
	}
}
