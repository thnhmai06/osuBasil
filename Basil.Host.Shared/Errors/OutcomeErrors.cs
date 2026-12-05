using Basil.Domain;
using System.Globalization;
using Basil.Application.Beatmaps.Objects;
using Basil.Application.Multiplayer.Objects;
using Basil.Application.Scores.Objects;
using Basil.Application.Servers.Objects;
using Basil.Domain.Sessions;
using Basil.Domain.Chat;
using Basil.Domain.Content;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using Basil.Application.Sessions.Objects;
using Basil.Application.Chat.Objects;
using Basil.Domain.Game;

namespace Basil.Host.Shared.Errors;

public enum ErrorKind : byte
{
	PrivilegeDenied = 1,

	Forbidden,

	WrongPassword,

	NotFound,

	Conflict,

	Locked,

	SystemAccount,

	Gone,

	Invalid
}

public readonly record struct ErrorInfo(string Code, ErrorKind Kind);

public static class BusinessErrors
{
	private static readonly Dictionary<Type, string> Codes = new()
	{
		[typeof(InvalidAddressException)] = "invalidAddress",
		[typeof(InvalidBannerWindowException)] = "invalidBannerWindow",
		[typeof(InvalidFileNameException)] = "invalidFileName",
		[typeof(InvalidFaqNameException)] = "invalidFaqName",
		[typeof(InvalidImageException)] = "invalidImage",
		[typeof(UploadTooLargeException)] = "tooLarge",
		[typeof(ImageDimensionsTooLargeException)] = "dimensionsTooLarge",
		[typeof(InvalidChannelNameException)] = "invalidChannelName",
		[typeof(InvalidChannelTopicException)] = "invalidChannelTopic",
		[typeof(InvalidChannelPrivilegesException)] = "invalidChannelPrivileges",
		[typeof(EmptyMessageException)] = "empty",
		[typeof(InvalidMessageException)] = "invalidText",
		[typeof(InvalidUserNameException)] = "invalidName",
		[typeof(InvalidCountryException)] = "invalidCountry",
		[typeof(InvalidSilenceException)] = "invalidSilence",
		[typeof(InvalidModsException)] = "invalidMods",
		[typeof(InvalidRoomSettingsException)] = "invalidSettings"
	};

	public static ErrorInfo Describe(BasilException error)
	{
		return Describe(error.GetType());
	}

	/// <summary>Gets the code a business error of the type is answered with; a type with no code of its own is answered with <c>invalid</c>.</summary>
	/// <param name="error">The type of the exception.</param>
	public static ErrorInfo Describe(Type error)
	{
		for (var type = error; type is not null; type = type.BaseType)
			if (Codes.TryGetValue(type, out var code))
				return new ErrorInfo(code, ErrorKind.Invalid);

		return new ErrorInfo("invalid", ErrorKind.Invalid);
	}
}

public static class OutcomeErrors
{
	public const string PrivilegeDeniedCode = "privilegeDenied";

	private const int OkValue = 1;

	public static bool IsOk(Enum outcome)
	{
		return Convert.ToInt32(outcome, CultureInfo.InvariantCulture) == OkValue;
	}

	public static ErrorInfo Describe(Enum outcome)
	{
		if (Convert.ToInt32(outcome, CultureInfo.InvariantCulture) == 0)
			return new ErrorInfo(PrivilegeDeniedCode, ErrorKind.PrivilegeDenied);

		var name = outcome.ToString();
		var code = char.ToLowerInvariant(name[0]) + name[1..];
		var kind = outcome switch
		{
			UserActionResult user => user switch
			{
				UserActionResult.NotOutranking or UserActionResult.NotSelf => ErrorKind.Forbidden,
				UserActionResult.SystemAccount => ErrorKind.SystemAccount,
				UserActionResult.WrongPassword => ErrorKind.WrongPassword,
				UserActionResult.Deleted or UserActionResult.NotFound => ErrorKind.NotFound,
				UserActionResult.NameTaken => ErrorKind.Conflict,
				UserActionResult.Locked => ErrorKind.Locked,
				_ => ErrorKind.Invalid
			},
			RoomActionResult room => room switch
			{
				RoomActionResult.RoomClosed => ErrorKind.Gone,
				RoomActionResult.SpeedModNotAllowed or RoomActionResult.NotFreemod or RoomActionResult.NoTeams
					or RoomActionResult.TagNotAvailable =>
					ErrorKind.Invalid,
				_ => ErrorKind.Conflict
			},
			LobbyResult lobby => lobby == LobbyResult.Locked ? ErrorKind.Locked : ErrorKind.Conflict,
			RoomJoinResult join => join switch
			{
				RoomJoinResult.WrongPassword => ErrorKind.WrongPassword,
				RoomJoinResult.RoomClosed => ErrorKind.Gone,
				_ => ErrorKind.Conflict
			},
			RoomInviteResult invite => invite switch
			{
				RoomInviteResult.Blocked => ErrorKind.Forbidden,
				RoomInviteResult.RoomClosed => ErrorKind.Gone,
				_ => ErrorKind.Conflict
			},
			RoomTargetResult target => target switch
			{
				RoomTargetResult.NotFound => ErrorKind.NotFound,
				RoomTargetResult.RoomClosed => ErrorKind.Gone,
				RoomTargetResult.NoTeams => ErrorKind.Invalid,
				_ => ErrorKind.Conflict
			},
			ChannelJoinResult channel => channel switch
			{
				ChannelJoinResult.AccessDenied or ChannelJoinResult.Blocked or ChannelJoinResult.Silenced => ErrorKind.Forbidden,
				ChannelJoinResult.NotFound => ErrorKind.NotFound,
				ChannelJoinResult.Closed => ErrorKind.Gone,
				_ => ErrorKind.Conflict
			},
			ServerActionResult server => server switch
			{
				ServerActionResult.Locked => ErrorKind.Locked,
				ServerActionResult.NotFound => ErrorKind.NotFound,
				ServerActionResult.NameTaken => ErrorKind.Conflict,
				_ => ErrorKind.Invalid
			},
			BeatmapsetEditResult beatmapset => beatmapset == BeatmapsetEditResult.NotFound
				? ErrorKind.NotFound
				: ErrorKind.Locked,
			BeatmapReloadResult or ScoreRecalculationResult => ErrorKind.Conflict,
			SessionAuthResult connection => connection == SessionAuthResult.Rejected
				? ErrorKind.Invalid
				: ErrorKind.Conflict,
			_ => throw new ArgumentException($"No error table for {outcome.GetType().Name}.", nameof(outcome))
		};
		return new ErrorInfo(code, kind);
	}
}