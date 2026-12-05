using Basil.Domain.Client;
using Basil.Protocol.Game.Stable.Models.Scores;

namespace Basil.Protocol.Game.Stable.Tests.Models.Scores;

public sealed class ScoreSubmissionTests
{
	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmission")]
	public void SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission()
	{
		var submission = ScoreSubmission.Parse(BuildPayload());

		AssertScore(
			submission,
			"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
			"cmyui",
			"online-checksum",
			300,
			25,
			5,
			50,
			10,
			2,
			987654,
			512,
			true,
			"S",
			8,
			true,
			0,
			new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero),
			ClientFlags.Clean);
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmission")]
	[InlineData(17)]
	[InlineData(1)]
	[InlineData(0)]
	public void SS_P_02_Parse_FewerThanEighteenFields_ThrowsFormatException(int fieldCount)
	{
		var payload = fieldCount == 0 ? string.Empty : string.Join(':', CreateDefaultFields()[..fieldCount]);

		var act = () => ScoreSubmission.Parse(payload);

		act.Should().Throw<FormatException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmission")]
	public void SS_N_01_Parse_ZeroAndNegativeNumericFields_ReturnsParsedIntegers()
	{
		var fields = CreateDefaultFields();
		fields[3] = "0";
		fields[4] = "-1";
		fields[5] = "-2";
		fields[6] = "0";
		fields[7] = "-3";
		fields[8] = "0";
		fields[9] = "-100";
		fields[10] = "0";
		fields[13] = "-4";
		fields[15] = "3";

		var submission = ScoreSubmission.Parse(string.Join(':', fields));

		submission.Num300.Should().Be(0);
		submission.Num100.Should().Be(-1);
		submission.Num50.Should().Be(-2);
		submission.NumGeki.Should().Be(0);
		submission.NumKatu.Should().Be(-3);
		submission.NumMiss.Should().Be(0);
		submission.TotalScore.Should().Be(-100);
		submission.MaxCombo.Should().Be(0);
		submission.Mods.Should().Be(-4);
		submission.Mode.Should().Be(3);
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmission")]
	[InlineData(3)]
	[InlineData(4)]
	[InlineData(5)]
	[InlineData(6)]
	[InlineData(7)]
	[InlineData(8)]
	[InlineData(9)]
	[InlineData(10)]
	[InlineData(13)]
	[InlineData(15)]
	public void SS_N_02_Parse_NonIntegerNumericField_ThrowsFormatException(int fieldIndex)
	{
		var fields = CreateDefaultFields();
		fields[fieldIndex] = "not-a-number";

		var act = () => ScoreSubmission.Parse(string.Join(':', fields));

		act.Should().Throw<FormatException>();
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "DFT")]
	[Trait("Source", "ScoreSubmission")]
	[InlineData("False", "False")]
	[InlineData("true", "0")]
	public void SS_DU_06_Parse_FalseAndNonTrueBooleanStrings_SetFlagsToFalse(string perfectField, string passedField)
	{
		var submission = ScoreSubmission.Parse(BuildPayload(perfect: perfectField, isPassed: passedField));

		submission.Perfect.Should().BeFalse();
		submission.IsPassed.Should().BeFalse();
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "DFT")]
	[Trait("Source", "ScoreSubmission")]
	[InlineData("not-a-date")]
	[InlineData("20240102030405")]
	public void SS_DU_08_Parse_InvalidTimestamp_ThrowsFormatException(string timestampField)
	{
		var submission = () => ScoreSubmission.Parse(BuildPayload(timestamp: timestampField));

		submission.Should().Throw<FormatException>();
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "DFT")]
	[Trait("Source", "ScoreSubmission")]
	[InlineData("", ClientFlags.Clean)]
	[InlineData("abc", ClientFlags.Clean)]
	[InlineData("20240102    ", ClientFlags.Clean)]
	[InlineData("20240102      ", ClientFlags.SpeedHackDetected)]
	[InlineData("20240102       ", (ClientFlags)3)]
	public void SS_DU_09_Parse_ClientFlagsSpaces_CountsSpacesAndMasksBitFour(string flagsField, ClientFlags expected)
	{
		var submission = ScoreSubmission.Parse(BuildPayload(flagsField: flagsField));

		submission.ClientFlags.Should().Be(expected);
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "ScoreSubmission")]
	public void SS_BR_01_Parse_MoreThanEighteenFields_ReadsFirstEighteenFields()
	{
		var payload = $"{BuildPayload()}:extra-trailing-field";

		var submission = ScoreSubmission.Parse(payload);

		submission.BeatmapHash.Should().Be("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
		submission.ClientFlags.Should().Be(ClientFlags.Clean);
	}

	// bancho.py passes the 16 score fields starting from client_checksum; Basil splits the full 18-field wire text
	// prefixed with beatmap hash and username, and stores the raw integer mode field rather than computing relax/ap mode.
	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "EP")]
	[Trait("Source", "bancho.py tests/unit/objects/score_test.py::test_from_submission_parses_stable_score_payload")]
	public void BP_68_Parse_ReadsBanchoPyStableScorePayload()
	{
		const string payload =
			"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa:cmyui:online-checksum:300:25:5:50:10:2:987654:512:" +
			"True:SH:136:True:0:240102030405:20240102       ";

		var submission = ScoreSubmission.Parse(payload);

		AssertScore(
			submission,
			"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
			"cmyui",
			"online-checksum",
			300,
			25,
			5,
			50,
			10,
			2,
			987654,
			512,
			true,
			"SH",
			136,
			true,
			0,
			new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero),
			(ClientFlags)3);
	}

	private static string[] CreateDefaultFields(
		string perfect = "True",
		string isPassed = "True",
		string timestamp = "240102030405",
		string flagsField = "20240102")
	{
		return
		[
			"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
			"cmyui",
			"online-checksum",
			"300",
			"25",
			"5",
			"50",
			"10",
			"2",
			"987654",
			"512",
			perfect,
			"S",
			"8",
			isPassed,
			"0",
			timestamp,
			flagsField
		];
	}

	private static string BuildPayload(
		string perfect = "True",
		string isPassed = "True",
		string timestamp = "240102030405",
		string flagsField = "20240102")
	{
		return string.Join(':', CreateDefaultFields(perfect, isPassed, timestamp, flagsField));
	}

	private static void AssertScore(
		ScoreSubmission submission,
		string beatmapHash,
		string username,
		string checksum,
		int num300,
		int num100,
		int num50,
		int numGeki,
		int numKatu,
		int numMiss,
		int totalScore,
		int maxCombo,
		bool perfect,
		string grade,
		int mods,
		bool isPassed,
		int mode,
		DateTimeOffset timestamp,
		ClientFlags clientFlags)
	{
		submission.BeatmapHash.Should().Be(beatmapHash);
		submission.Username.Should().Be(username);
		submission.Checksum.Should().Be(checksum);
		submission.Num300.Should().Be(num300);
		submission.Num100.Should().Be(num100);
		submission.Num50.Should().Be(num50);
		submission.NumGeki.Should().Be(numGeki);
		submission.NumKatu.Should().Be(numKatu);
		submission.NumMiss.Should().Be(numMiss);
		submission.TotalScore.Should().Be(totalScore);
		submission.MaxCombo.Should().Be(maxCombo);
		submission.Perfect.Should().Be(perfect);
		submission.Grade.Should().Be(grade);
		submission.Mods.Should().Be(mods);
		submission.IsPassed.Should().Be(isPassed);
		submission.Mode.Should().Be(mode);
		submission.Timestamp.Should().Be(timestamp);
		submission.ClientFlags.Should().Be(clientFlags);
	}
}
