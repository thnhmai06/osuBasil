namespace Basil.Host.Rest.Http;

/// <summary>The refusals the REST host makes itself, each with its status, code and text; a handler answers with one through <see cref="Api.Error(ApiError)"/> and its route declares it with <c>Fails</c>.</summary>
public static class RestErrors
{
	public static readonly ApiError Unauthorized = new(StatusCodes.Status401Unauthorized, "unauthorized",
		"A valid Bearer token is required.");

	public static readonly ApiError NoSuchRoute = new(StatusCodes.Status404NotFound, "notFound", "No such route.");

	public static readonly ApiError NoSuchRoom = new(StatusCodes.Status404NotFound, "notFound", "No such room.");

	public static readonly ApiError PathNumberOutOfRange = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"A number in the path is out of range.");

	public static readonly ApiError PagingOutOfRange = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		$"offset must be 0 or more and limit between 1 and {Api.MaxLimit}.");

	public static readonly ApiError NameRequired = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"name is required.");

	public static readonly ApiError BodyRequired = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"A JSON body is required.");

	public static readonly ApiError BodyNotObject = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"The body must be a JSON object.");

	/// <summary>The answer for a field that is missing or of the wrong type; the answer's own text names the field, the text here is its shape.</summary>
	public static readonly ApiError BodyFieldRejected = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"A required field is missing or has the wrong type; the message names it.");

	public static readonly ApiError Malformed = new(StatusCodes.Status400BadRequest, "invalid",
		"The request could not be read: a parameter or the body is malformed or out of range.");

	public static readonly ApiError TooLarge = new(StatusCodes.Status413PayloadTooLarge, "tooLarge", Malformed.Text);

	public static readonly ApiError RateLimited = new(StatusCodes.Status429TooManyRequests,
		AdmissionRefusals.RateLimitedCode, AdmissionRefusals.RateLimitedMessage);

	public static readonly ApiError TooManyStreams = new(StatusCodes.Status429TooManyRequests,
		AdmissionRefusals.RateLimitedCode, "Too many open streams.");

	public static readonly ApiError Busy = new(StatusCodes.Status503ServiceUnavailable, AdmissionRefusals.BusyCode,
		AdmissionRefusals.BusyMessage);

	public static readonly ApiError ShuttingDown = new(StatusCodes.Status503ServiceUnavailable, "shuttingDown",
		"The server is shutting down.");

	public static readonly ApiError Internal = new(StatusCodes.Status500InternalServerError, "internalError",
		"Internal server error.");

	// Matches, channels, beatmaps, scores and diagnostics.
	public static readonly ApiError NoSuchMatch = new(StatusCodes.Status404NotFound, "notFound", "No such match.");

	public static readonly ApiError NoSuchBeatmap = new(StatusCodes.Status404NotFound, "notFound", "No such beatmap.");

	public static readonly ApiError NoSuchBeatmapset = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmapset.");

	public static readonly ApiError NoSuchScore = new(StatusCodes.Status404NotFound, "notFound", "No such score.");

	public static readonly ApiError ScoreHasNoReplay = new(StatusCodes.Status404NotFound, "notFound",
		"The score has no replay.");

	public static readonly ApiError SetHasNoBeatmaps = new(StatusCodes.Status404NotFound, "notFound",
		"The beatmapset has no beatmaps.");

	public static readonly ApiError SetHasNoPreview = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmapset, or it has no preview.");

	public static readonly ApiError SetHasNoStoryboard = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmapset, or it has no storyboard.");

	public static readonly ApiError SetHasNoArchive = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmapset, or it has no archive.");

	public static readonly ApiError BeatmapHasNoAudio = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmap, or it has no audio.");

	public static readonly ApiError BeatmapHasNoVideo = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmap, or it has no video.");

	public static readonly ApiError BeatmapHasNoBackground = new(StatusCodes.Status404NotFound, "notFound",
		"No such beatmap, or it has no background.");
	// Users, auth and content.

	public static readonly ApiError NoSuchUser = new(StatusCodes.Status404NotFound, "notFound", "No such user.");

	/// <summary>The answer for a user in an announcement's recipients that does not exist; the answer's own text names the first one.</summary>
	public static readonly ApiError NoSuchRecipient = new(StatusCodes.Status404NotFound, "notFound",
		"A user in `to` does not exist; the message names the first one.");

	public static readonly ApiError UsernameAndPasswordRequired = new(StatusCodes.Status422UnprocessableEntity,
		"invalid", "username and password are required.");

	public static readonly ApiError NewPasswordRequired = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"new is required.");

	public static readonly ApiError NothingToChange = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"Send at least one field to change.");

	public static readonly ApiError StatusNotValid = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"status is not valid.");

	public static readonly ApiError FormRequired = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"A multipart form with a file field is required.");

	public static readonly ApiError FileFieldMissing = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"The file field is missing.");

	public static readonly ApiError UnreadableArchive = new(StatusCodes.Status422UnprocessableEntity, "unreadable",
		"The archive is not a readable beatmapset.");

	public static readonly ApiError ArchiveTooLarge = new(StatusCodes.Status413PayloadTooLarge, "tooLarge",
		"The archive is too large.");

	public static readonly ApiError SetAlreadyExists = new(StatusCodes.Status409Conflict, "alreadyExists",
		"The beatmapset already exists.");

	public static readonly ApiError SetLocked = new(StatusCodes.Status409Conflict, "locked",
		"The beatmapset is locked.");

	public static readonly ApiError NoSuchDiagnosticsCategory = new(StatusCodes.Status404NotFound, "notFound",
		"No such diagnostics category.");

	public static readonly ApiError NoSuchDiagnosticsAction = new(StatusCodes.Status404NotFound, "notFound",
		"No such action.");

	public static readonly ApiError GcRateLimited = new(StatusCodes.Status429TooManyRequests,
		AdmissionRefusals.RateLimitedCode, "Garbage can be collected once every 30 seconds.");
	public static readonly ApiError CountryInvalid = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"country must be a two-letter code.");

	public static readonly ApiError SessionStateInvalid = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"state must be all, online or offline.");

	public static readonly ApiError BodyNotJson = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"The body is not valid JSON.");

	public static readonly ApiError AvatarTooLarge = new(StatusCodes.Status413PayloadTooLarge, "tooLarge",
		"The avatar is too large.");

	public static readonly ApiError LoginRejected = new(StatusCodes.Status401Unauthorized, "invalidCredentials",
		"The username or password is wrong, or the account cannot sign in.");

	public static readonly ApiError AlreadyOnline = new(StatusCodes.Status409Conflict, "alreadyOnline",
		"This account is already signed in elsewhere.");

	public static readonly ApiError TooManyLoginAttempts = new(StatusCodes.Status429TooManyRequests,
		AdmissionRefusals.RateLimitedCode, "Too many attempts.");

	public static readonly ApiError NoSuchSettingsCategory = new(StatusCodes.Status404NotFound, "notFound",
		"No such settings category.");

	public static readonly ApiError SettingsInvalid = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"The settings are not valid.");

	public static readonly ApiError TextRequired = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"text is required.");

	public static readonly ApiError NoSuchFaqEntry = new(StatusCodes.Status404NotFound, "notFound", "No such entry.");

	public static readonly ApiError MenuFormRequired = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"A multipart form is required.");

	public static readonly ApiError MenuImageTooLarge = new(StatusCodes.Status413PayloadTooLarge, "tooLarge",
		"The image is too large.");

	public static readonly ApiError ImageFieldMissing = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"The image field is missing.");

	public static readonly ApiError UrlInvalid = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"url is not valid.");

	public static readonly ApiError BannerTimesInvalid = new(StatusCodes.Status422UnprocessableEntity, "invalid",
		"begins and expires must be ISO 8601 times.");
}
