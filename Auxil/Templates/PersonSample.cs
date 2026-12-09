using Auxil.Language;

namespace Auxil.Templates;

internal sealed record PersonSample(
	string Name,
	PronounSet? Set,
	PronounForms? Forms,
	string Label
);
