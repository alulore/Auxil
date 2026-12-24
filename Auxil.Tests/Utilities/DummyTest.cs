using Auxil.Language;
using Auxil.Randomness;
using Auxil.Utilities.DummyUtility;
using JetBrains.Annotations;

namespace Auxil.Tests.Utilities;

[TestSubject(typeof(Dummy))]
public sealed class DummyTest
{
	[Fact]
	public void Word()
	{
		StaticDummyData.LoremWords.ShouldContain(Dummy.Word(DummyDataType.LoremIpsum));
		StaticDummyData.RandomEnglishWords.ShouldContain(
			Dummy.Word(DummyDataType.EnglishGibberish)
		);
		Should.Throw<ArgumentException>(() => Dummy.Word((DummyDataType)99));
	}

	[Fact]
	public void Words_ReturnsRequestedCount() =>
		Dummy.Words(DummyDataType.LoremIpsum, 5).Count.ShouldBe(5);

	[Fact]
	public void Sentence()
	{
		string sentence = Dummy.Sentence(DummyDataType.LoremIpsum, 5, 5);

		Languages.English.CountWords(sentence).ShouldBe(5);

		string sentence2 = Dummy.Sentence(DummyDataType.LoremIpsum, 3, 3);

		char.IsUpper(sentence2[0]).ShouldBeTrue();
		sentence2.ShouldEndWith(".");

		string sentence3 = Dummy.Sentence(DummyDataType.LoremIpsum, 6, 5);

		sentence3.Split(' ').Length.ShouldBe(6);

		Should.Throw<ArgumentOutOfRangeException>(() =>
			Dummy.Sentence(DummyDataType.LoremIpsum, 9, 5)
		);
	}

	[Fact]
	public void Sentences_ReturnsRequestedCountWithSeparator()
	{
		string sentences = Dummy.Sentences(DummyDataType.LoremIpsum, 4, " | ");

		sentences.Split(" | ").Length.ShouldBe(4);
	}

	[Fact]
	public void Paragraph()
	{
		string paragraph = Dummy.Paragraph(DummyDataType.LoremIpsum, 2, 2);

		Languages.English.CountSentences(paragraph).ShouldBe(2);

		string paragraph2 = Dummy.Paragraph(DummyDataType.LoremIpsum, 2, 2);

		paragraph2.Count(character => character == (char)10).ShouldBe(1);
	}

	[Fact]
	public void Paragraphs()
	{
		Dummy
			.Paragraphs(DummyDataType.LoremIpsum, dice: new Seed(5).Dice())
			.ShouldBe(Dummy.Paragraphs(DummyDataType.LoremIpsum, dice: new Seed(5).Dice()));
		Dummy
			.Paragraphs(DummyDataType.EnglishGibberish, dice: new Seed(5).Dice())
			.ShouldNotBe(
				Dummy.Paragraphs(DummyDataType.EnglishGibberish, dice: new Seed(6).Dice())
			);
	}
}
