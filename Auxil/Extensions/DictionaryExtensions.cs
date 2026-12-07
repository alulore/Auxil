namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with dictionaries.</summary>
[PublicAPI]
public static class DictionaryExtensions
{
	/// <typeparam name="TKey">The key type.</typeparam>
	/// <typeparam name="TValue">The value type.</typeparam>
	/// <param name="dictionary">The dictionary to read from.</param>
	extension<TKey, TValue>(IDictionary<TKey, TValue> dictionary)
		where TKey : notnull
	{
		/// <summary>Returns the value for the key, or the default when the key is missing.</summary>
		/// <param name="key">The key to look up.</param>
		/// <param name="defaultValue">The value returned when the key is missing.</param>
		public TValue GetOrDefault(TKey key, TValue defaultValue)
		{
			ArgumentNullException.ThrowIfNull(dictionary);
			ArgumentNullException.ThrowIfNull(key);

			return dictionary.TryGetValue(key, out TValue? value) ? value : defaultValue;
		}

		/// <summary>Returns a new dictionary containing both dictionaries' entries.</summary>
		/// <param name="mergeWith">The dictionary whose entries are merged in.</param>
		/// <param name="overrideKey">Whether the merged dictionary's values replace the receiver's on duplicate keys.</param>
		public IDictionary<TKey, TValue> Merge(
			IDictionary<TKey, TValue> mergeWith,
			bool overrideKey = false
		)
		{
			ArgumentNullException.ThrowIfNull(dictionary);
			ArgumentNullException.ThrowIfNull(mergeWith);

			Dictionary<TKey, TValue> result = [with(dictionary)];

			foreach (KeyValuePair<TKey, TValue> keyValue in mergeWith)
			{
				if (overrideKey)
				{
					result[keyValue.Key] = mergeWith[keyValue.Key];
					continue;
				}

				result.TryAdd(keyValue.Key, keyValue.Value);
			}

			return result;
		}
	}
}
