using Auxil.Language;

namespace Auxil.Templates;

internal delegate string PersonTransform(
	PronounSet? person,
	string value,
	ReadOnlySpan<string> args
);
