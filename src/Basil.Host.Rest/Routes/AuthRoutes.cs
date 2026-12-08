using Basil.Application.Sessions.Messages;
using Basil.Application.Sessions.Persistence;
using Basil.Application.Sessions.Registry;
using Basil.Application.Users;
using System.Text;
using Basil.Application.Shared.Settings;
using Basil.Domain.Sessions;
using Basil.Gateway.RateLimiting;
using Basil.Host.Rest.Http;
using Basil.Shared.Structures.Cryptography;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class AuthRoutes
{
	public static void MapAuth(this RouteGroupBuilder v1)
	{
		var auth = v1.MapGroup("/auth").WithTags("Auth");
		auth.MapPost("/login", LoginAsync).Takes<LoginRequest>().Returns<LoginResponse>(201)
			.Fails(RestErrors.UsernameAndPasswordRequired, RestErrors.LoginRejected, RestErrors.AlreadyOnline,
				RestErrors.TooManyLoginAttempts)
			.WithSummary("Sign In")
			.WithDescription("""
			                 Signs in a user and starts an API session.

			                 **Behavior**
			                 - Every sign-in creates a new session; it never replaces another API session of the user.
			                 - The session expires after 8 hours without a request.
			                 - The token is shown only in this response; to learn the id of the signed-in user later, call `GET /v1/auth/session`.

			                 **Constraints**
			                 - Repeated wrong passwords from one address, or for one user from one address, are throttled.
			                 """);
		auth.MapPost("/logout", LogoutAsync).RequireToken()
			.WithSummary("Sign Out")
			.WithDescription("Ends the session of the calling token; the token stops working at once.");
		auth.MapGet("/session", (HttpContext context) =>
			{
				var connection = context.Session();
				var session = connection.State;
				return Api.Ok(new SessionView(session.Record.Id, session.Record.Value.User.Id, session.Record.Value.StartedAt, connection.ExpiresAt));
			}).RequireToken()
			.Returns<SessionView>().WithSummary("Get Current Session")
			.WithDescription("Shows the session of the calling token: which user is signed in and when the session expires.");
	}

	private static async Task<IResult> LoginAsync(HttpContext context, SessionRegistry registry,
		ISender sender, SignInGate signIns)
	{
		var (request, refused) = await context.ReadBodyAsync<LoginRequest>();
		if (refused is not null) return refused;

		if (string.IsNullOrEmpty(request!.Username) || string.IsNullOrEmpty(request.Password))
			return Api.Error(RestErrors.UsernameAndPasswordRequired);

		context.Response.Headers.CacheControl = "no-store";

		var ip = context.Ip();
		var admitted = signIns.Admit(ip, request.Username);
		using var reservation = admitted.Attempt;
		if (reservation is null)
		{
			context.Response.Headers.RetryAfter = ((int)admitted.RetryAfter.TotalSeconds).ToString();
			return Api.Error(RestErrors.TooManyLoginAttempts);
		}

		var attempt = new LoginAttempt(request.Username, new Md5Hash(Encoding.UTF8.GetBytes(request.Password)));
		var result = await sender.Send(new LoginSession(attempt, SessionType.Api, ip, null, 0), context.RequestAborted);
		if (result.Session is not { } connection)
		{
			reservation.End(result);
			if (result.Failure is LoginFailure.AlreadyOnline)
				return Api.Error(RestErrors.AlreadyOnline);

			return Api.Error(RestErrors.LoginRejected);
		}

		var session = connection.State;
		return Api.Created(new LoginResponse(connection.Token, session.Record.Value.User.Id, session.Record.Id, connection.ExpiresAt),
			"Signed in");
	}

	private static async Task<IResult> LogoutAsync(HttpContext context, CancellationToken ct)
	{
		var connection = context.Session();
		var result = await context.Sender().Send(
			new CloseUserSession(connection, connection.Record.Id, connection.State.Record.Id), ct);
		return result.Answer();
	}

	/// <summary>The credentials to sign in with.</summary>
	/// <param name="Username">The name of the account.</param>
	/// <param name="Password">The password of the account.</param>
	public sealed record LoginRequest(string? Username, string? Password);

	/// <summary>The session a sign-in created.</summary>
	/// <param name="Token">The Bearer token of the session; it is shown only in this answer.</param>
	/// <param name="UserId">The id of the signed-in account.</param>
	/// <param name="SessionId">The id of the session.</param>
	/// <param name="ExpiresAt">When the session expires if it makes no request; each request moves it later.</param>
	public sealed record LoginResponse(string Token, int UserId, long SessionId, DateTimeOffset? ExpiresAt);

	/// <summary>The session of the token that made the call.</summary>
	/// <param name="SessionId">The id of the session.</param>
	/// <param name="UserId">The id of the signed-in account.</param>
	/// <param name="StartedAt">When the session began.</param>
	/// <param name="ExpiresAt">When the session expires if it makes no request; each request moves it later.</param>
	public sealed record SessionView(long SessionId, int UserId, DateTimeOffset StartedAt, DateTimeOffset? ExpiresAt);
}