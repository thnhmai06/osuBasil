using Basil.Tests.Support;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Basil.Tests.Stories;

/// <summary>
/// A menu banner is uploaded at double resolution, and the game may ask for it with or without "@2x".
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class MenuBannerTests(PostgresServer server)
{
	[Fact]
	public async Task BN_01_Create_StoresAHalfSizeStandardCopy_AndDeleteRemovesBoth()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		var folder = Path.Combine(host.DataDirectory, "upload");
		Directory.CreateDirectory(folder);
		var picture = Path.Combine(folder, "event@2x.png");
		using (var image = new Image<Rgba32>(40, 21))
			await image.SaveAsPngAsync(picture, ct);

		var created = await host.RunConsoleAsync(
			["menu", "banners", "create", "--image", picture, "--url", "https://example.org/"], ct);

		created.ExitCode.Should().Be(0, created.Output);
		var banners = Path.Combine(AppContext.BaseDirectory, "Data", "Menu", "Banners");
		var stored = Directory.GetFiles(banners, "event*.png")
			.ToDictionary(path => Path.GetFileName(path), path => Image.Identify(path).Size);
		stored.Should().BeEquivalentTo(new Dictionary<string, Size>
		{
			["event.png"] = new(20, 11),
			["event@2x.png"] = new(40, 21)
		});

		using var http = host.CreateHttpClient();
		foreach (var (asked, width) in new[] { ("event.png", 20), ("event@2x.png", 40) })
		{
			using var request = host.Endpoint.Request(HttpMethod.Get, "assets", $"/menu/banners/{asked}");
			using var response = await http.SendAsync(request, ct);
			Image.Identify(await response.Content.ReadAsByteArrayAsync(ct)).Width.Should().Be(width);
		}

		var deleted = await host.RunConsoleAsync(["menu", "banners", "event.png", "delete"], ct);

		deleted.ExitCode.Should().Be(0, deleted.Output);
		Directory.GetFiles(banners, "event*.png").Should().BeEmpty();
	}

	[Fact]
	public async Task BN_02_Get_AnswersWithTheOnlyCopy_WhenTheNameWithTheSuffixIsAsked()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		var picture = Path.Combine(host.DataDirectory, "loop.gif");
		using (var image = new Image<Rgba32>(8, 8))
			await image.SaveAsGifAsync(picture, ct);
		var created = await host.RunConsoleAsync(
			["menu", "banners", "create", "--image", picture, "--url", "https://example.org/"], ct);
		created.ExitCode.Should().Be(0, created.Output);

		using var http = host.CreateHttpClient();
		using var request = host.Endpoint.Request(HttpMethod.Get, "assets", "/menu/banners/loop@2x.gif");
		using var response = await http.SendAsync(request, ct);

		Image.Identify(await response.Content.ReadAsByteArrayAsync(ct)).Width.Should().Be(8);
		(await host.RunConsoleAsync(["menu", "banners", "loop.gif", "delete"], ct)).ExitCode.Should().Be(0);
	}
}
