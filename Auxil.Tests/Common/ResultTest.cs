using System.Globalization;
using Auxil.Common;
using JetBrains.Annotations;

namespace Auxil.Tests.Common;

[TestSubject(typeof(Result<>))]
public sealed class ResultTest
{
	[Fact]
	public void Ok_IsSuccessWithValue()
	{
		Result<int> result = Result<int>.Ok(42);

		result.IsSuccess.ShouldBeTrue();
		result.IsFailure.ShouldBeFalse();
		result.Value.ShouldBe(42);
		result.ErrorMessage.ShouldBe(string.Empty);
	}

	[Fact]
	public void Error_IsFailureWithMessage()
	{
		Result<int> result = Result<int>.Error("boom");

		result.IsSuccess.ShouldBeFalse();
		result.IsFailure.ShouldBeTrue();
		result.Value.ShouldBe(0);
		result.ErrorMessage.ShouldBe("boom");
	}

	[Fact]
	public void GetValueOrDefault()
	{
		Result<int> result = Result<int>.Ok(42);

		result.GetValueOrDefault(0).ShouldBe(42);

		Result<int> result2 = Result<int>.Error("boom");

		result2.GetValueOrDefault(0).ShouldBe(0);
	}

	[Fact]
	public void Match()
	{
		Result<int> result = Result<int>.Ok(42);

		string output = result.Match(value => $"ok:{value}", error => $"error:{error}");

		output.ShouldBe("ok:42");

		Result<int> result2 = Result<int>.Error("boom");

		string output2 = result2.Match(value => $"ok:{value}", error => $"error:{error}");

		output2.ShouldBe("error:boom");

		Result<int> result3 = Result<int>.Ok(42);
		string? captured = null;

		result3.Match(
			value =>
			{
				captured = $"ok:{value}";
			},
			error =>
			{
				captured = $"error:{error}";
			}
		);

		captured.ShouldBe("ok:42");
	}

	[Fact]
	public void Match_Action_OnError()
	{
		Result<int> result = Result<int>.Error("boom");
		string? captured = null;

		result.Match(
			value =>
			{
				captured = $"ok:{value}";
			},
			error =>
			{
				captured = $"error:{error}";
			}
		);

		captured.ShouldBe("error:boom");
	}

	[Fact]
	public void Map()
	{
		Result<int> result = Result<int>.Ok(21);

		Result<string> mapped = result.Map(value =>
			(value * 2).ToString(CultureInfo.InvariantCulture)
		);

		mapped.IsSuccess.ShouldBeTrue();
		mapped.Value.ShouldBe("42");

		Result<int> result2 = Result<int>.Error("boom");

		Result<string> mapped2 = result2.Map(value => value.ToString(CultureInfo.InvariantCulture));

		mapped2.IsFailure.ShouldBeTrue();
		mapped2.ErrorMessage.ShouldBe("boom");
	}

	[Fact]
	public void Bind()
	{
		Result<int> result = Result<int>.Ok(42);

		Result<string> bound = result.Bind(value =>
			Result<string>.Ok(value.ToString(CultureInfo.InvariantCulture))
		);

		bound.IsSuccess.ShouldBeTrue();
		bound.Value.ShouldBe("42");

		Result<int> result2 = Result<int>.Error("boom");
		bool binderCalled = false;

		Result<string> bound2 = result2.Bind(value =>
		{
			binderCalled = true;
			return Result<string>.Ok(value.ToString(CultureInfo.InvariantCulture));
		});

		bound2.IsFailure.ShouldBeTrue();
		bound2.ErrorMessage.ShouldBe("boom");
		binderCalled.ShouldBeFalse();
	}

	[Fact]
	public void Deconstruct_YieldsStateAndValue()
	{
		Result<int> success = Result<int>.Ok(42);
		Result<string> failure = Result<string>.Error("boom");

		(bool successOk, int successValue) = success;
		(bool failureOk, string? failureValue) = failure;

		successOk.ShouldBeTrue();
		successValue.ShouldBe(42);
		failureOk.ShouldBeFalse();
		failureValue.ShouldBeNull();
	}

	[Fact]
	public void Catch()
	{
		Result<int> result = Result<int>.Catch(() => 42);

		result.IsSuccess.ShouldBeTrue();
		result.Value.ShouldBe(42);

		Result<int> result2 = Result<int>.Catch(() => throw new InvalidOperationException("kaput"));

		result2.IsFailure.ShouldBeTrue();
		result2.ErrorMessage.ShouldBe("kaput");
	}

	[Fact]
	public void NonGeneric()
	{
		Result result = Result.Ok();

		result.IsSuccess.ShouldBeTrue();
		result.ErrorMessage.ShouldBe(string.Empty);

		Result result2 = Result.Error("boom");

		result2.IsFailure.ShouldBeTrue();
		result2.ErrorMessage.ShouldBe("boom");

		Result ok = Result.Ok();
		Result error = Result.Error("boom");

		ok.Match(() => "ok", message => $"error:{message}").ShouldBe("ok");
		error.Match(() => "ok", message => $"error:{message}").ShouldBe("error:boom");

		Result ok2 = Result.Ok();
		Result error2 = Result.Error("boom");
		string? captured = null;

		ok2.Match(
			() =>
			{
				captured = "ok";
			},
			message =>
			{
				captured = message;
			}
		);
		captured.ShouldBe("ok");

		error2.Match(
			() =>
			{
				captured = "ok";
			},
			message =>
			{
				captured = message;
			}
		);
		captured.ShouldBe("boom");

		Result ok3 = Result.Catch(() => { });
		Result error3 = Result.Catch(() => throw new InvalidOperationException("kaput"));

		ok3.IsSuccess.ShouldBeTrue();
		error3.IsFailure.ShouldBeTrue();
		error3.ErrorMessage.ShouldBe("kaput");
	}

	[Fact]
	public void NonGeneric_Deconstruct_YieldsStateAndMessage()
	{
		Result ok = Result.Ok();
		Result error = Result.Error("boom");

		(bool okSuccess, string okMessage) = ok;
		(bool errorSuccess, string errorMessage) = error;

		okSuccess.ShouldBeTrue();
		okMessage.ShouldBe(string.Empty);
		errorSuccess.ShouldBeFalse();
		errorMessage.ShouldBe("boom");
	}
}
