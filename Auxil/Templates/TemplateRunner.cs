using System.Text;
using Auxil.Language;
using Auxil.Randomness;

namespace Auxil.Templates;

internal static class TemplateRunner
{
	internal static void Run(
		TemplateProgram program,
		TemplateValues values,
		StringBuilder builder,
		Dice? dice,
		BagSet<string, int>? bags,
		int[]? forced,
		bool[]? hits
	)
	{
		Op[] ops = program.Ops;
		int pc = 0;

		while (pc < ops.Length)
		{
			Op op = ops[pc];
			pc = op.Code switch
			{
				OpCode.Text => AppendText(program, op, builder, pc),
				OpCode.Slot => AppendSlot(program, op, values, builder, pc),
				OpCode.Jump => op.A,
				OpCode.IfNot => Branch(program, op, values, hits, pc),
				OpCode.Mark => Mark(hits, op.A, pc),
				OpCode.Choice => Pick(program.Choices[op.A], op.A, dice, bags, forced),
				_ => AllFilled(program.Optionals[op.A], values) ? pc + 1 : op.B,
			};
		}
	}

	private static int AppendText(TemplateProgram program, Op op, StringBuilder builder, int pc)
	{
		builder.Append(program.Texts[op.A]);

		return pc + 1;
	}

	private static int AppendSlot(
		TemplateProgram program,
		Op op,
		TemplateValues values,
		StringBuilder builder,
		int pc
	)
	{
		SlotRef reference = program.Refs[op.A];
		int slot = reference.Slot.Id;
		string value =
			reference.Member == PersonMember.None
				? values.Display(slot, reference.Property)
				: values.PersonForm(slot, reference.Member);

		foreach (TransformCall call in reference.Calls)
		{
			string? changed = Apply(call, value, values, reference);
			value = changed ?? string.Empty;
		}

		builder.Append(value);

		return pc + 1;
	}

	private static string? Apply(
		TransformCall call,
		string value,
		TemplateValues values,
		SlotRef reference
	)
	{
		if (call.Transform.Grammar is not GrammarCall grammar)
		{
			return call.Transform.Function(value, Arguments(call, values));
		}

		int slot = reference.Slot.Id;
		GrammarContext context = new(
			values.PronounsOf(slot),
			values.FormsOf(slot),
			values.NounOf(slot),
			ArgumentNoun(call, values)
		);
		string? changed = grammar(context, value, Arguments(call, values));

		if (changed is null)
		{
			values.NoteGap($"{{{reference.Slot.Name}.{call.Transform.Name}}}");
		}

		return changed;
	}

	private static Noun? ArgumentNoun(TransformCall call, TemplateValues values)
	{
		foreach (TransformArg arg in call.Args)
		{
			if (arg.Slot >= 0 && values.NounOf(arg.Slot) is Noun noun)
			{
				return noun;
			}
		}

		return null;
	}

	private static string[] Arguments(TransformCall call, TemplateValues values)
	{
		if (call.Args.Length == 0)
		{
			return [];
		}

		string[] args = new string[call.Args.Length];

		for (int i = 0; i < args.Length; i++)
		{
			TransformArg arg = call.Args[i];
			args[i] = arg.Slot >= 0 ? values.Display(arg.Slot, -1) : arg.Literal;
		}

		return args;
	}

	private static int Branch(
		TemplateProgram program,
		Op op,
		TemplateValues values,
		bool[]? hits,
		int pc
	)
	{
		if (!program.Exprs[op.A].Eval(values))
		{
			return op.B;
		}

		return Mark(hits, op.C, pc);
	}

	private static int Mark(bool[]? hits, int branch, int pc)
	{
		hits?[branch] = true;

		return pc + 1;
	}

	private static int Pick(
		ChoiceInfo choice,
		int index,
		Dice? dice,
		BagSet<string, int>? bags,
		int[]? forced
	)
	{
		int option;

		if (forced is not null)
		{
			option = forced[index];
		}
		else if (bags is not null)
		{
			option = bags.Next(choice.Key, choice.Candidates);
		}
		else
		{
			option = dice?.Range(0, choice.Starts.Length) ?? 0;
		}

		return choice.Starts[option];
	}

	private static bool AllFilled(DimKey[] keys, TemplateValues values)
	{
		foreach (DimKey key in keys)
		{
			if (!values.IsFilled(key))
			{
				return false;
			}
		}

		return true;
	}
}
