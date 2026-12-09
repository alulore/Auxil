using System.Text;

namespace Auxil.Templates;

internal sealed class TextRun
{
	private readonly StringBuilder _text = new();
	private readonly Diagnostics _diagnostics;
	private int _start;

	internal TextRun(Diagnostics diagnostics)
	{
		_diagnostics = diagnostics;
	}

	internal void Add(char c, int index)
	{
		if (_text.Length == 0)
		{
			_start = index;
		}

		_text.Append(c);
	}

	internal void Flush(List<Node> nodes)
	{
		if (_text.Length == 0)
		{
			return;
		}

		(int line, int column) = _diagnostics.Locate(_start);
		nodes.Add(Node.Literal(_text.ToString(), line, column));
		_text.Clear();
	}
}
