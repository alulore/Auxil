using Auxil.Common;
using Auxil.Common.Text;

namespace Auxil.Data;

/// <summary>
/// Several registries that point at each other, such as NPCs that live in places. <see cref="Validate" />
/// checks that every id one definition holds for another kind exists in the registry of that kind.
/// </summary>
/// <remarks>
/// Ids are found while the files are read, not by looking at the definition types afterwards: every
/// <c>Id&lt;U&gt;</c> that the JSON serializer reads inside a definition counts, wherever it sits (a property, a
/// list, a dictionary key or value, a nested object), and each is remembered with the line and column
/// where it was written. A registry is a snapshot: after a <see cref="RegistryWatcher{T}" /> reloads, make
/// a new set from the new registries.
/// </remarks>
[PublicAPI]
public sealed class RegistrySet
{
	private readonly Dictionary<Type, IRegistry> _registries = [];
	private readonly List<IRegistry> _ordered;

	/// <summary>Makes a set of registries, one for each definition type.</summary>
	/// <param name="registries">The registries.</param>
	public RegistrySet(params IEnumerable<IRegistry> registries)
	{
		ArgumentNullException.ThrowIfNull(registries);

		_ordered = [.. registries];

		foreach (IRegistry registry in _ordered)
		{
			if (!_registries.TryAdd(registry.DefinitionType, registry))
			{
				throw new ArgumentException(
					$"The set has two registries for {registry.DefinitionType.Name}.",
					nameof(registries)
				);
			}
		}
	}

	/// <summary>Gets the registry for a definition type, or throws if the set has none.</summary>
	/// <typeparam name="T">The definition type.</typeparam>
	public Registry<T> Get<T>()
		where T : notnull =>
		_registries.TryGetValue(typeof(T), out IRegistry? registry) && registry is Registry<T> typed
			? typed
			: throw new KeyNotFoundException($"The set has no registry for {typeof(T).Name}.");

	/// <summary>
	/// Checks every id that points at another definition. Each one that points at nothing is an error at
	/// the place it was written, with a suggestion when a similar id exists, such as
	/// <c>unknown place 'markt' in npcs/maren.json:12:15. Did you mean 'market'?</c>. Errors come in the
	/// order the registries were given and then the order of their files.
	/// </summary>
	public IReadOnlyList<RegistryError> Validate()
	{
		List<RegistryError> errors = [];

		foreach (IRegistry registry in _ordered)
		{
			foreach (RegistryReference reference in registry.References)
			{
				RegistryError? error = Check(reference);

				if (error is not null)
				{
					errors.Add(error);
				}
			}
		}

		return errors;
	}

	private RegistryError? Check(RegistryReference reference)
	{
		string kind = IdKinds.NameOf(reference.Target);
		string message = $"unknown {kind} '{reference.Key}'";

		if (!_registries.TryGetValue(reference.Target, out IRegistry? target))
		{
			return new RegistryError(
				reference.Location,
				message,
				$"This set has no registry of {kind} definitions."
			);
		}

		return target.ContainsKey(reference.Key)
			? null
			: new RegistryError(
				reference.Location,
				message,
				Suggest.Hint(reference.Key, target.Keys)
			);
	}
}
