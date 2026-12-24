using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>The third-person pronoun sets of the languages other than English.</summary>
public sealed class PronounCatalogTests
{
	[Fact]
	public void HasAllSets()
	{
		PronounCatalog pronouns = Languages.French.Pronouns;
		pronouns.He.ShouldBe(
			new PronounForms("il", "lui", null, null, "se", Gender.Masculine, false)
		);
		pronouns.She.ShouldBe(
			new PronounForms("elle", "elle", null, null, "se", Gender.Feminine, false)
		);
		pronouns.They.ShouldBe(
			new PronounForms("ils", "eux", null, null, "se", Gender.Masculine, true)
		);
		pronouns.TheyFeminine.ShouldBe(
			new PronounForms("elles", "elles", null, null, "se", Gender.Feminine, true)
		);
		pronouns.Neutral.ShouldBe(
			new PronounForms("iel", "ellui", null, null, "se", Gender.None, false)
		);
		pronouns.It.ShouldBeNull();

		PronounCatalog pronouns2 = Languages.German.Pronouns;
		pronouns2.He.ShouldBe(
			new PronounForms("er", "ihn", null, null, "sich", Gender.Masculine, false)
		);
		pronouns2.She.ShouldBe(
			new PronounForms("sie", "sie", null, null, "sich", Gender.Feminine, false)
		);
		pronouns2.It.ShouldBe(
			new PronounForms("es", "es", null, null, "sich", Gender.Neuter, false)
		);
		pronouns2.They.ShouldBe(
			new PronounForms("sie", "sie", null, null, "sich", Gender.None, true)
		);
		pronouns2.TheyFeminine.ShouldBeSameAs(pronouns2.They);
		pronouns2.Neutral.ShouldBeNull();

		PronounCatalog pronouns3 = Languages.Russian.Pronouns;
		pronouns3.He.ShouldBe(
			new PronounForms("он", "его", "его", "его", "себя", Gender.Masculine, false)
		);
		pronouns3.She.ShouldBe(
			new PronounForms("она", "её", "её", "её", "себя", Gender.Feminine, false)
		);
		pronouns3.It.ShouldBe(
			new PronounForms("оно", "его", "его", "его", "себя", Gender.Neuter, false)
		);
		pronouns3.They.ShouldBe(
			new PronounForms("они", "их", "их", "их", "себя", Gender.None, true)
		);
		pronouns3.TheyFeminine.ShouldBeSameAs(pronouns3.They);
		pronouns3.Neutral.ShouldBeNull();
	}

	[Fact]
	public void Greek_HasAllSets()
	{
		PronounCatalog pronouns = Languages.Greek.Pronouns;
		pronouns.He.ShouldBe(
			new PronounForms(
				"αυτός",
				"αυτόν",
				"του",
				null,
				"τον εαυτό του",
				Gender.Masculine,
				false
			)
		);
		pronouns.She.ShouldBe(
			new PronounForms("αυτή", "αυτήν", "της", null, "τον εαυτό της", Gender.Feminine, false)
		);
		pronouns.It.ShouldBe(
			new PronounForms("αυτό", "αυτό", "του", null, "τον εαυτό του", Gender.Neuter, false)
		);
		pronouns.They.ShouldBe(
			new PronounForms(
				"αυτοί",
				"αυτούς",
				"τους",
				null,
				"τους εαυτούς τους",
				Gender.Masculine,
				true
			)
		);
		pronouns.TheyFeminine.ShouldBe(
			new PronounForms(
				"αυτές",
				"αυτές",
				"τους",
				null,
				"τους εαυτούς τους",
				Gender.Feminine,
				true
			)
		);
		pronouns.Neutral.ShouldBeNull();

		PronounCatalog pronouns2 = Languages.Japanese.Pronouns;
		pronouns2.He.ShouldBe(
			new PronounForms("彼", "彼", "彼の", "彼のもの", "彼自身", Gender.Masculine, false)
		);
		pronouns2.She.ShouldBe(
			new PronounForms(
				"彼女",
				"彼女",
				"彼女の",
				"彼女のもの",
				"彼女自身",
				Gender.Feminine,
				false
			)
		);
		pronouns2.It.ShouldBe(
			new PronounForms("それ", "それ", "その", null, "それ自体", Gender.Neuter, false)
		);
		pronouns2.They.ShouldBe(
			new PronounForms(
				"彼ら",
				"彼ら",
				"彼らの",
				"彼らのもの",
				"彼ら自身",
				Gender.Masculine,
				true
			)
		);
		pronouns2.TheyFeminine.Subject.ShouldBe("彼女たち");
		pronouns2.TheyFeminine.Reflexive.ShouldBe("彼女たち自身");
		pronouns2.Neutral.ShouldBeNull();

		PronounCatalog pronouns3 = Languages.Korean.Pronouns;
		pronouns3.He.ShouldBe(
			new PronounForms("그", "그", "그의", "그의 것", "그 자신", Gender.Masculine, false)
		);
		pronouns3.She.ShouldBe(
			new PronounForms(
				"그녀",
				"그녀",
				"그녀의",
				"그녀의 것",
				"그녀 자신",
				Gender.Feminine,
				false
			)
		);
		pronouns3.It.ShouldBe(
			new PronounForms("그것", "그것", "그것의", null, "그것 자체", Gender.Neuter, false)
		);
		pronouns3.They.ShouldBe(
			new PronounForms(
				"그들",
				"그들",
				"그들의",
				"그들의 것",
				"그들 자신",
				Gender.Masculine,
				true
			)
		);
		pronouns3.TheyFeminine.Subject.ShouldBe("그녀들");
		pronouns3.Neutral.ShouldBeNull();
	}

	[Fact]
	public void Chinese_HasAllSets()
	{
		PronounCatalog pronouns = Languages.Chinese.Pronouns;
		pronouns.He.ShouldBe(
			new PronounForms("他", "他", "他的", "他的", "他自己", Gender.Masculine, false)
		);
		pronouns.She.ShouldBe(
			new PronounForms("她", "她", "她的", "她的", "她自己", Gender.Feminine, false)
		);
		pronouns.It.ShouldBe(
			new PronounForms("它", "它", "它的", "它的", "它自己", Gender.Neuter, false)
		);
		pronouns.They.ShouldBe(
			new PronounForms("他们", "他们", "他们的", "他们的", "他们自己", Gender.Masculine, true)
		);
		pronouns.TheyFeminine.ShouldBe(
			new PronounForms("她们", "她们", "她们的", "她们的", "她们自己", Gender.Feminine, true)
		);
		pronouns.Neutral.ShouldBeNull();
	}

	[Fact]
	public void KoreanPronoun_WorksWithTheParticles() =>
		Languages.Korean.Topic(Languages.Korean.Pronouns.She.Subject).ShouldBe("그녀는");
}
