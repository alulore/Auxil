namespace Auxil.Tests.Common;

/// <summary>Cases for tag matching against a collection holding guard, armed and tired.</summary>
internal sealed class TagMatchCases : TheoryData<string[], string[], string[], bool>
{
	public TagMatchCases()
	{
		Add([], [], [], true);
		Add(["guard"], [], [], true);
		Add(["guard", "armed"], [], [], true);
		Add(["guard", "mounted"], [], [], false);
		Add([], ["mounted", "tired"], [], true);
		Add([], ["mounted", "wounded"], [], false);
		Add([], [], ["asleep"], true);
		Add([], [], ["asleep", "tired"], false);
		Add(["guard"], ["tired"], ["asleep"], true);
		Add(["guard"], ["tired"], ["armed"], false);
		Add(["guard", "armed"], ["mounted"], [], false);
		Add(["guard"], [], ["guard"], false);
	}
}
