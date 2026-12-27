namespace Auxil.Common;

/// <summary>
/// A group of changes that all happen or none do, such as a trade: the gold goes one way and the sword the other. Each
/// change says how to take it back. Unless you call <see cref="Keep" />, leaving the <c>using</c> block takes all of
/// them back, the newest first, also when something throws.
/// </summary>
/// <remarks>
/// It only takes back what you tell it about. To let several methods take part in one group, pass the same
/// <see cref="Changes" /> to each of them. Not thread-safe.
/// </remarks>
/// <example>
/// <code>
/// using Changes trade = new();
///
/// trade.Remember(gold, old =&gt; gold = old);
/// gold -= 50;
///
/// trade.Do(() =&gt; shop.Remove(sword), undo: () =&gt; shop.Add(sword));
///
/// if (!bag.TryAdd(sword))
/// {
///     return false;   // the gold and the sword go back
/// }
///
/// trade.Keep();
///
/// return true;
/// </code>
/// </example>
[PublicAPI]
public sealed class Changes : IDisposable
{
	private readonly Stack<Action> _undos = [];
	private bool _isFinished;

	/// <summary>Remembers a value before you change it.</summary>
	/// <param name="value">The value as it is now. For a class that you change inside, pass a copy or its <c>ToState()</c>.</param>
	/// <param name="restore">Puts the remembered value back.</param>
	/// <typeparam name="T">The type of the value.</typeparam>
	/// <exception cref="InvalidOperationException">The changes were kept or taken back already.</exception>
	public void Remember<T>(T value, Action<T> restore)
	{
		ArgumentNullException.ThrowIfNull(restore);
		ThrowIfFinished();

		_undos.Push(() => restore(value));
	}

	/// <summary>Makes a change now and remembers how to take it back.</summary>
	/// <param name="change">Makes the change. When it throws, it counts as not done and its undo is not used.</param>
	/// <param name="undo">Takes the change back.</param>
	/// <exception cref="InvalidOperationException">The changes were kept or taken back already.</exception>
	public void Do(Action change, Action undo)
	{
		ArgumentNullException.ThrowIfNull(change);
		ArgumentNullException.ThrowIfNull(undo);
		ThrowIfFinished();

		change();
		_undos.Push(undo);
	}

	/// <summary>Keeps every change. Call it last, when everything worked.</summary>
	/// <exception cref="InvalidOperationException">The changes were kept or taken back already.</exception>
	public void Keep()
	{
		ThrowIfFinished();

		_isFinished = true;
		_undos.Clear();
	}

	/// <summary>Takes back every change, the newest first, unless they were kept. If one cannot be taken back, the others still are, and its exception comes out.</summary>
	public void Dispose()
	{
		_isFinished = true;

		try
		{
			while (_undos.TryPop(out Action? undo))
			{
				undo();
			}
		}
		finally
		{
			if (_undos.Count > 0)
			{
				Dispose();
			}
		}
	}

	private void ThrowIfFinished()
	{
		if (_isFinished)
		{
			throw new InvalidOperationException("These changes were kept or taken back already.");
		}
	}
}
