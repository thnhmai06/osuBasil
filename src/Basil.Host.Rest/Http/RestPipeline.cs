using Basil.Application.Sessions.Registry;
using Basil.Domain;
using System.Text.Json;
using Basil.Application.Shared.Settings;
using Basil.Host.Rest.Sse;
using Mediator;
using Microsoft.AspNetCore.Cors.Infrastructure;

namespace Basil.Host.Rest.Http;

internal sealed class RestPipeline(RequestDelegate next)
{
	internal const string RetryAfterWhileStopping = "5";

	public async Task InvokeAsync(HttpContext context, SessionRegistry registry, ISender sender,
		SseHub hub, ILogger<RestPipeline> logger)
	{
		if (hub.Stopping)
		{
			context.Response.Headers.RetryAfter = RetryAfterWhileStopping;
			await Api.Error(RestErrors.ShuttingDown).ExecuteAsync(context);
			return;
		}

		try
		{
			await context.AuthenticateAsync(sender);
			await next(context);
		}
		catch (Exception ex) when (!context.Response.HasStarted && ex is BadHttpRequestException or JsonException)
		{
			await RefuseAsync(context, ex);
		}
		catch (BasilException error) when (!context.Response.HasStarted)
		{
			context.Response.Clear();
			var info = BusinessErrors.Describe(error);
			await Api.Error(OutcomeResults.StatusOf(info.Kind), info.Code, OutcomeTexts.Of(info.Code)).ExecuteAsync(context);
		}
		catch (Exception ex) when (!context.Response.HasStarted && ex is not OperationCanceledException)
		{
			await FailAsync(context, logger, ex);
		}
	}

	private static Task RefuseAsync(HttpContext context, Exception ex)
	{
		context.Response.Clear();
		var status = ex is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status400BadRequest;
		var error = status == StatusCodes.Status413PayloadTooLarge ? RestErrors.TooLarge : RestErrors.Malformed with { Status = status };
		return Api.Error(error).ExecuteAsync(context);
	}

	private static async Task FailAsync(HttpContext context, ILogger<RestPipeline> logger, Exception ex)
	{
		logger.LogError(ex, "✗ fail route {Route}", context.GetEndpoint()?.DisplayName ?? "an unknown route");
		context.Response.Clear();
		await Api.Error(RestErrors.Internal).ExecuteAsync(context);
	}
}

internal sealed class SettingsCorsPolicyProvider(ISender sender) : ICorsPolicyProvider
{
	public async Task<CorsPolicy?> GetPolicyAsync(HttpContext context, string? policyName)
	{
		var origins = (await sender.Send(new ReadSettings(), context.RequestAborted)).Cors.AllowedOrigins;
		return new CorsPolicyBuilder().WithOrigins(origins).AllowAnyMethod()
			.WithHeaders("Authorization", "Content-Type", "Last-Event-ID").Build();
	}
}