using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Chikado.Infrastructure.Storage;
using Chikado.Infrastructure.Wishlists;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Chikado.UnitTests;

public sealed class WishlistLinkPreviewServiceTests
{
    private static readonly byte[] MinimalPng =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03, 0x04
    ];

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class DigikalaStubHandler : HttpMessageHandler
    {
        public List<string> RequestedUserAgents { get; } = [];
        public string? CookieSentOnFinalHop { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            var ua = request.Headers.UserAgent.ToString();
            RequestedUserAgents.Add($"{url} | {ua}");

            if (url == "https://www.digikala.com/product/dkp-22624841/")
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.MovedPermanently);
                redirect.Headers.Location = new Uri("/product/dkp-22624841", UriKind.Relative);
                redirect.Headers.TryAddWithoutValidation("Set-Cookie", "TS010cd1b8=abc123; Path=/; Domain=.www.digikala.com");
                return Task.FromResult(redirect);
            }

            if (url == "https://www.digikala.com/product/dkp-22624841")
            {
                CookieSentOnFinalHop = request.Headers.TryGetValues("Cookie", out var vals)
                    ? string.Join("; ", vals)
                    : null;

                var html = ua.Contains("TelegramBot", StringComparison.OrdinalIgnoreCase)
                    ? """
                      <!doctype html>
                      <html>
                      <head>
                        <meta property="og:site_name" content="دیجی‌کالا" />
                        <meta property="og:title" content="گوشی موبایل شیائومی مدل Redmi Note 17 4G" />
                        <meta property="og:image" content="https://dkstatics-public.digikala.com/digikala-products/sample.png" />
                        <script type="application/ld+json">
                        {"@type":"Product","name":"گوشی موبایل شیائومی مدل Redmi Note 17 4G","offers":{"@type":"Offer","priceCurrency":"IRR","price":894000000}}
                        </script>
                      </head>
                      <body></body>
                      </html>
                      """
                    : "<html><head><title>فروشگاه اینترنتی دیجی‌کالا</title></head><body></body></html>";

                var ok = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(html, Encoding.UTF8, "text/html")
                };
                return Task.FromResult(ok);
            }

            if (url == "https://dkstatics-public.digikala.com/digikala-products/sample.png")
            {
                var imgRes = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(MinimalPng)
                };
                imgRes.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return Task.FromResult(imgRes);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private sealed class CsrFallbackHandler : HttpMessageHandler
    {
        public int Attempts { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            if (url == "https://cdn.shop.ir/item.png")
            {
                var img = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(MinimalPng) };
                img.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return Task.FromResult(img);
            }

            Attempts++;
            var ua = request.Headers.UserAgent.ToString();
            var html = ua.Contains("TelegramBot", StringComparison.OrdinalIgnoreCase)
                ? """
                  <html><head>
                    <meta property="og:title" content="فلاسک استیل دوجداره" />
                    <meta property="og:image" content="https://cdn.shop.ir/item.png" />
                    <meta property="product:price:amount" content="650000" />
                    <meta property="product:price:currency" content="IRT" />
                  </head></html>
                  """
                : "<html><head><title>فروشگاه</title><meta property=\"og:site_name\" content=\"فروشگاه\" /></head></html>";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html")
            });
        }
    }

    [Fact]
    public async Task PreviewAsync_Digikala_ForwardsRedirectCookiesUsesBotSsrAndStoresImage()
    {
        var tempUploads = Path.Combine(Path.GetTempPath(), $"chikado-test-uploads-{Guid.NewGuid():N}");
        try
        {
            var storage = new LocalDiskFileStorageService(Options.Create(new StorageOptions { LocalPath = tempUploads }));
            var handler = new DigikalaStubHandler();
            var service = new WishlistLinkPreviewService(
                new StubHttpClientFactory(handler),
                storage,
                NullLogger<WishlistLinkPreviewService>.Instance,
                (_, _) => Task.FromResult<IPAddress[]>([IPAddress.Parse("185.143.233.5")]));

            var (ok, status, result, _) = await service.PreviewAsync("https://www.digikala.com/product/dkp-22624841/");

            Assert.True(ok);
            Assert.Equal(200, status);
            Assert.NotNull(result);
            Assert.True(result!.FoundAny);
            Assert.Equal("گوشی موبایل شیائومی مدل Redmi Note 17 4G", result.Title);
            Assert.Equal(89_400_000m, result.PriceTomans);
            Assert.StartsWith("/uploads/wishlist/", result.ImageUrl);
            Assert.Contains("TS010cd1b8=abc123", handler.CookieSentOnFinalHop ?? string.Empty);
            Assert.DoesNotContain(handler.RequestedUserAgents, entry => entry.Contains("api.digikala.com"));
        }
        finally
        {
            if (Directory.Exists(tempUploads))
            {
                Directory.Delete(tempUploads, recursive: true);
            }
        }
    }

    [Fact]
    public async Task PreviewAsync_GenericSiteReturningBareShellTitle_FallsBackToBotUa()
    {
        var tempUploads = Path.Combine(Path.GetTempPath(), $"chikado-test-uploads-{Guid.NewGuid():N}");
        try
        {
            var storage = new LocalDiskFileStorageService(Options.Create(new StorageOptions { LocalPath = tempUploads }));
            var handler = new CsrFallbackHandler();
            var service = new WishlistLinkPreviewService(
                new StubHttpClientFactory(handler),
                storage,
                NullLogger<WishlistLinkPreviewService>.Instance,
                (_, _) => Task.FromResult<IPAddress[]>([IPAddress.Parse("185.143.233.5")]));

            var (ok, status, result, _) = await service.PreviewAsync("https://shop.example.ir/p/flask");

            Assert.True(ok);
            Assert.Equal(200, status);
            Assert.NotNull(result);
            Assert.True(result!.FoundAny);
            Assert.Equal("فلاسک استیل دوجداره", result.Title);
            Assert.Equal(650_000m, result.PriceTomans);
            Assert.StartsWith("/uploads/wishlist/", result.ImageUrl);
            Assert.True(handler.Attempts >= 2);
        }
        finally
        {
            if (Directory.Exists(tempUploads))
            {
                Directory.Delete(tempUploads, recursive: true);
            }
        }
    }
}
