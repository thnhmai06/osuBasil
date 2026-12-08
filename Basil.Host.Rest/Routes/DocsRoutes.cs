using System.Net;
using Basil.Host.Shared.Documentation;
using Markdig;

namespace Basil.Host.Rest.Routes;

internal static class DocsRoutes
{
	private static readonly MarkdownPipeline Pipeline =
		new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().Build();

	private const string Back = "<nav class=\"top\"><a href=\"../\">&larr; Basil Documentation</a></nav>";

	private const string Index =
		"""
		<h1>Basil Documentation</h1>
		<p class="subtitle">A lightweight, high-performance osu! server for tournaments and multiplayer.</p>
		<div class="cards">
		<a class="card" href="api/">
			<h2>Basil API</h2>
			<p>The HTTP API: accounts, rooms, match reports, live streams and files.</p>
		</a>
		<a class="card" href="bot/">
			<h2>BasilBot</h2>
			<p>Chat commands of the bot account, with tournament room control.</p>
		</a>
		<a class="card" href="irc/">
			<h2>IRC Client</h2>
			<p>Reading and writing the chat from any IRC program.</p>
		</a>
		</div>
		""";

	private const string Style =
		"""
		:root {
			color-scheme: light dark;
		}

		body {
			max-width: 860px;
			margin: 0 auto;
			padding: 2rem 1.25rem 4rem;
			font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
			line-height: 1.55;
			color: #1b1b1f;
			background: #fff;
		}

		@media (prefers-color-scheme: dark) {
			body {
				color: #e4e4e7;
				background: #17171a;
			}

			table {
				border-color: #3a3a40 !important;
			}

			th, td {
				border-color: #3a3a40 !important;
			}

			thead {
				background: #232327 !important;
			}

			code, pre {
				background: #232327 !important;
				color: #e4e4e7 !important;
			}

			blockquote {
				border-left-color: #4a4a52 !important;
				color: #b8b8c0 !important;
			}

			a {
				color: #8ab4ff;
			}

			hr {
				border-color: #3a3a40 !important;
			}
		}

		h1, h2, h3 {
			line-height: 1.25;
		}

		h1 {
			font-size: 1.9rem;
			margin-bottom: .25rem;
		}

		h2 {
			font-size: 1.4rem;
			margin-top: 2.5rem;
			border-bottom: 1px solid #ddd;
			padding-bottom: .35rem;
		}

		h3 {
			font-size: 1.15rem;
			margin-top: 2rem;
		}

		.subtitle {
			color: #666;
			margin-top: 0;
		}

		table {
			border-collapse: collapse;
			width: 100%;
			margin: 1rem 0;
			font-size: .92rem;
		}

		th, td {
			border: 1px solid #ddd;
			padding: .5rem .6rem;
			text-align: left;
			vertical-align: top;
		}

		thead {
			background: #f5f5f7;
		}

		code {
			font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
			background: #f2f2f4;
			padding: .1rem .35rem;
			border-radius: 4px;
			font-size: .9em;
		}

		pre {
			background: #f2f2f4;
			padding: .9rem 1rem;
			border-radius: 8px;
			overflow-x: auto;
			font-size: .88rem;
		}

		pre code {
			background: none;
			padding: 0;
		}

		blockquote {
			border-left: 3px solid #ccc;
			margin: 1rem 0;
			padding: .2rem 1rem;
			color: #555;
		}

		a {
			color: #0060df;
		}

		nav.top {
			margin-bottom: 1.5rem;
			font-size: .9rem;
		}

		.cards {
			display: grid;
			gap: 1rem;
			margin-top: 2rem;
		}

		.card {
			display: block;
			border: 1px solid #ddd;
			border-radius: 10px;
			padding: 1.25rem 1.5rem;
			text-decoration: none;
			color: inherit;
			transition: transform .1s ease;
		}

		.card:hover {
			transform: translateY(-2px);
		}

		.card h2 {
			margin: 0 0 .35rem;
			font-size: 1.15rem;
			border: 0;
			padding: 0;
		}

		.card p {
			margin: 0;
			color: #555;
			font-size: .92rem;
		}

		@media (prefers-color-scheme: dark) {
			.card {
				border-color: #3a3a40;
				background: #1f1f23;
			}

			.card p {
				color: #b8b8c0;
			}
		}
		""";

	public static void MapDocsSite(this IEndpointRouteBuilder app)
	{
		app.MapGet("/", () => Results.Redirect("/docs/")).ExcludeFromDescription();
		app.MapGet("/docs", (HttpContext context) => context.Request.Path.Value!.EndsWith('/')
				? Html("Basil Documentation", Index)
				: Results.Redirect("/docs/"))
			.ExcludeFromDescription();
		app.MapGet("/docs/{slug}", (string slug, IEnumerable<IDocumentPage> pages) =>
				pages.FirstOrDefault(page => page.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase)) is { } page
					? Html(page.Title, Back + Markdown.ToHtml(page.Markdown(), Pipeline))
					: Results.NotFound())
			.ExcludeFromDescription();
	}

	private static IResult Html(string title, string body)
	{
		return Results.Content("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
		                       "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
		                       $"<title>{WebUtility.HtmlEncode(title)}</title>" +
		                       $"<style>{Style}</style></head>" +
		                       $"<body>{body}</body></html>", "text/html; charset=utf-8");
	}
}