using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Chikado.Application.Storage;
using Chikado.Application.Wishlists.Contracts;
using Chikado.Application.Wishlists.Interfaces;
using Chikado.Infrastructure.Storage;
using Microsoft.Extensions.Logging;

namespace Chikado.Infrastructure.Wishlists;

public sealed class WishlistLinkPreviewService : IWishlistLinkPreviewService
{
    public const string HttpClientName = "WishlistLinkCrawler";
    private const int MaxHtmlBytes = 3_500_000;
    private const int MaxRedirects = 5;

    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private const string BotPreviewUserAgent =
        "TelegramBot (like TwitterBot)";

    private const string SocialPreviewUserAgent =
        "facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)";

    private readonly IHttpClientFactory httpClientFactory;
    private readonly IFileStorageService fileStorageService;
    private readonly ILogger<WishlistLinkPreviewService> logger;
    private readonly Func<string, CancellationToken, Task<IPAddress[]>> resolveHostAddressesAsync;

    public WishlistLinkPreviewService(
        IHttpClientFactory httpClientFactory,
        IFileStorageService fileStorageService,
        ILogger<WishlistLinkPreviewService> logger)
        : this(httpClientFactory, fileStorageService, logger, Dns.GetHostAddressesAsync)
    {
    }

    internal WishlistLinkPreviewService(
        IHttpClientFactory httpClientFactory,
        IFileStorageService fileStorageService,
        ILogger<WishlistLinkPreviewService> logger,
        Func<string, CancellationToken, Task<IPAddress[]>> resolveHostAddressesAsync)
    {
        this.httpClientFactory = httpClientFactory;
        this.fileStorageService = fileStorageService;
        this.logger = logger;
        this.resolveHostAddressesAsync = resolveHostAddressesAsync;
    }

    public async Task<(bool Succeeded, int StatusCode, WishlistLinkPreviewDto? Result, string? ErrorMessage)> PreviewAsync(
        string? rawUrl,
        CancellationToken cancellationToken = default)
    {
        if (!WishlistLinkMetadataParser.TryNormalizeInputUrl(rawUrl, out var targetUri, out var normalizedUrl) || targetUri is null)
        {
            return (false, 400, null, "لینک واردشده معتبر نیست.");
        }

        if (!await IsPublicHostAsync(targetUri, cancellationToken))
        {
            return (false, 400, null, "امکان بررسی این آدرس وجود ندارد.");
        }

        var sourceType = WishlistLinkMetadataParser.IsInstagramUri(targetUri)
            ? "instagram"
            : WishlistLinkMetadataParser.IsTelegramUri(targetUri)
                ? "telegram"
                : "website";

        var client = httpClientFactory.CreateClient(HttpClientName);

        var metadata = await TryFetchHtmlMetadataAsync(client, targetUri, isInstagram: sourceType == "instagram", cancellationToken);

        if ((metadata is null || string.IsNullOrWhiteSpace(metadata.Title) || string.IsNullOrWhiteSpace(metadata.ImageUrl))
            && WishlistLinkMetadataParser.TryExtractDigikalaProductId(targetUri, out var dkpId))
        {
            var dkMeta = await TryFetchDigikalaProductAsync(client, dkpId, cancellationToken);
            if (dkMeta is not null)
            {
                metadata = MergeMetadata(metadata, dkMeta);
            }
        }

        string? savedImageUrl = null;
        if (!string.IsNullOrWhiteSpace(metadata?.ImageUrl)
            && Uri.TryCreate(metadata.ImageUrl, UriKind.Absolute, out var imageUri))
        {
            savedImageUrl = await TryDownloadAndStoreImageAsync(client, imageUri, targetUri, cancellationToken);
        }

        if (savedImageUrl is null
            && !string.IsNullOrWhiteSpace(metadata?.FallbackImageUrl)
            && Uri.TryCreate(metadata.FallbackImageUrl, UriKind.Absolute, out var fallbackImageUri))
        {
            savedImageUrl = await TryDownloadAndStoreImageAsync(client, fallbackImageUri, targetUri, cancellationToken);
        }

        var hasTitle = !string.IsNullOrWhiteSpace(metadata?.Title);
        var hasImage = !string.IsNullOrWhiteSpace(savedImageUrl);
        var hasPrice = metadata?.PriceTomans is > 0;
        var foundAny = hasTitle || hasImage || hasPrice;

        if (!foundAny)
        {
            var emptyMessage = sourceType == "instagram"
                ? "اینستاگرام اجازه خواندن خودکار این لینک را نداد؛ می‌توانید عکس و نام کادو را دستی وارد کنید."
                : "اطلاعاتی از این لینک قابل دریافت نبود؛ می‌توانید مشخصات را دستی وارد کنید.";

            return (true, 200, new WishlistLinkPreviewDto(
                FoundAny: false,
                NormalizedUrl: normalizedUrl,
                Title: null,
                ImageUrl: null,
                PriceTomans: null,
                SourceType: sourceType,
                SiteName: metadata?.SiteName,
                Message: emptyMessage), null);
        }

        return (true, 200, new WishlistLinkPreviewDto(
            FoundAny: true,
            NormalizedUrl: normalizedUrl,
            Title: hasTitle ? metadata!.Title : null,
            ImageUrl: savedImageUrl,
            PriceTomans: hasPrice ? metadata!.PriceTomans : null,
            SourceType: sourceType,
            SiteName: metadata?.SiteName), null);
    }

    private async Task<ParsedLinkMetadata?> TryFetchDigikalaProductAsync(
        HttpClient client,
        string productId,
        CancellationToken cancellationToken)
    {
        try
        {
            var apiUri = new Uri($"https://api.digikala.com/v2/product/{productId}/");
            using var response = await SendWithSsrfGuardAsync(client, apiUri, BrowserUserAgent, referer: null, cancellationToken);
            if (response is null || !response.IsSuccessStatusCode)
            {
                return null;
            }

            var jsonBytes = await ReadBoundedBytesAsync(response.Content, MaxHtmlBytes, cancellationToken);
            if (jsonBytes is null)
            {
                return null;
            }

            using var doc = JsonDocument.Parse(jsonBytes);
            if (!doc.RootElement.TryGetProperty("data", out var dataEl)
                || !dataEl.TryGetProperty("product", out var productEl))
            {
                return null;
            }

            var title = productEl.TryGetProperty("title_fa", out var titleEl) ? titleEl.GetString()?.Trim() : null;
            string? imageUrl = null;
            if (productEl.TryGetProperty("images", out var imagesEl)
                && imagesEl.TryGetProperty("main", out var mainEl)
                && mainEl.TryGetProperty("url", out var urlArr)
                && urlArr.ValueKind == JsonValueKind.Array
                && urlArr.GetArrayLength() > 0)
            {
                var firstUrl = urlArr[0];
                if (firstUrl.ValueKind == JsonValueKind.String)
                {
                    imageUrl = firstUrl.GetString()?.Trim();
                }
            }

            decimal? priceTomans = null;
            if (productEl.TryGetProperty("default_variant", out var variantEl)
                && variantEl.ValueKind == JsonValueKind.Object
                && variantEl.TryGetProperty("price", out var priceEl)
                && priceEl.TryGetProperty("selling_price", out var sellingEl)
                && sellingEl.TryGetDecimal(out var rials)
                && rials > 0)
            {
                priceTomans = Math.Round(rials / 10m, 0, MidpointRounding.AwayFromZero);
            }

            return new ParsedLinkMetadata(title, imageUrl, priceTomans, "دیجی‌کالا");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug(ex, "Digikala product API fetch failed for dkp-{ProductId}", productId);
            return null;
        }
    }

    private async Task<ParsedLinkMetadata?> TryFetchHtmlMetadataAsync(
        HttpClient client,
        Uri targetUri,
        bool isInstagram,
        CancellationToken cancellationToken)
    {
        var agents = isInstagram
            ? new[] { SocialPreviewUserAgent, BotPreviewUserAgent, BrowserUserAgent }
            : WishlistLinkMetadataParser.IsBotPreferredHost(targetUri)
                ? new[] { BotPreviewUserAgent, BrowserUserAgent, SocialPreviewUserAgent }
                : new[] { BrowserUserAgent, BotPreviewUserAgent, SocialPreviewUserAgent };

        ParsedLinkMetadata? best = null;

        foreach (var ua in agents)
        {
            try
            {
                using var response = await SendWithSsrfGuardAsync(client, targetUri, ua, referer: null, cancellationToken);
                if (response is null || !response.IsSuccessStatusCode)
                {
                    continue;
                }

                var finalUri = response.RequestMessage?.RequestUri ?? targetUri;
                if (isInstagram && finalUri.AbsolutePath.Contains("/accounts/login", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var mediaType = response.Content.Headers.ContentType?.MediaType;
                if (!string.IsNullOrWhiteSpace(mediaType)
                    && !mediaType.Contains("html", StringComparison.OrdinalIgnoreCase)
                    && !mediaType.Contains("xhtml", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var rawBytes = await ReadBoundedBytesAsync(response.Content, MaxHtmlBytes, cancellationToken);
                if (rawBytes is null || rawBytes.Length == 0)
                {
                    continue;
                }

                var html = DecodeHtml(rawBytes, response.Content.Headers.ContentType?.CharSet);
                var parsed = WishlistLinkMetadataParser.ParseHtml(html, finalUri);
                best = MergeMetadata(best, parsed);

                var hasRichTitle = !WishlistLinkMetadataParser.IsGenericStorefrontTitle(best?.Title, best?.SiteName);
                var hasImage = !string.IsNullOrWhiteSpace(best?.ImageUrl);
                var hasPrice = best?.PriceTomans is > 0;

                if (hasRichTitle && hasImage && (hasPrice || isInstagram))
                {
                    return best;
                }

                // For general non-storefront links, a rich title + image is already a solid preview;
                // only keep probing if image is missing (CSR shell) or title is generic.
                if (hasRichTitle && hasImage && ua == BotPreviewUserAgent)
                {
                    return best;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogDebug(ex, "HTML crawl attempt failed for {Url}", targetUri);
            }
        }

        if (best is not null
            && string.IsNullOrWhiteSpace(best.ImageUrl)
            && !(best.PriceTomans is > 0)
            && WishlistLinkMetadataParser.IsGenericStorefrontTitle(best.Title, best.SiteName))
        {
            return null;
        }

        return best;
    }

    private static ParsedLinkMetadata? MergeMetadata(ParsedLinkMetadata? existing, ParsedLinkMetadata candidate)
    {
        if (existing is null)
        {
            return candidate;
        }

        var existingGeneric = WishlistLinkMetadataParser.IsGenericStorefrontTitle(existing.Title, existing.SiteName);
        var candidateGeneric = WishlistLinkMetadataParser.IsGenericStorefrontTitle(candidate.Title, candidate.SiteName);

        var title = (!existingGeneric ? existing.Title : null)
            ?? (!candidateGeneric ? candidate.Title : null)
            ?? existing.Title
            ?? candidate.Title;

        return new ParsedLinkMetadata(
            title,
            existing.ImageUrl ?? candidate.ImageUrl,
            existing.PriceTomans ?? candidate.PriceTomans,
            existing.SiteName ?? candidate.SiteName,
            existing.FallbackImageUrl ?? candidate.FallbackImageUrl);
    }

    private async Task<string?> TryDownloadAndStoreImageAsync(
        HttpClient client,
        Uri imageUri,
        Uri pageUri,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await SendWithSsrfGuardAsync(client, imageUri, BrowserUserAgent, pageUri, cancellationToken);
            if (response is null || !response.IsSuccessStatusCode)
            {
                return null;
            }

            if (response.Content.Headers.ContentLength is > LocalDiskFileStorageService.MaxImageBytes)
            {
                return null;
            }

            var bytes = await ReadBoundedBytesAsync(response.Content, (int)LocalDiskFileStorageService.MaxImageBytes, cancellationToken);
            if (bytes is null || bytes.Length == 0)
            {
                return null;
            }

            var normalizedMime = NormalizeImageContentType(response.Content.Headers.ContentType?.MediaType, bytes);
            if (normalizedMime is null)
            {
                return null;
            }

            await using var ms = new MemoryStream(bytes);
            var stored = await fileStorageService.SaveImageAsync(ms, "link-preview", normalizedMime, "wishlist", cancellationToken);
            return stored.RelativeUrl;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug(ex, "Preview image download failed for {ImageUri}", imageUri);
            return null;
        }
    }

    private async Task<HttpResponseMessage?> SendWithSsrfGuardAsync(
        HttpClient client,
        Uri initialUri,
        string userAgent,
        Uri? referer,
        CancellationToken cancellationToken)
    {
        var currentUri = initialUri;
        var cookies = new CookieContainer();

        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!await IsPublicHostAsync(currentUri, cancellationToken))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, currentUri);
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
            request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/json,image/*;q=0.9,*/*;q=0.8");
            request.Headers.TryAddWithoutValidation("Accept-Language", "fa-IR,fa;q=0.9,en-US;q=0.8,en;q=0.7");
            var cookieHeader = cookies.GetCookieHeader(currentUri);
            if (!string.IsNullOrEmpty(cookieHeader))
            {
                request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
            }
            if (referer is not null)
            {
                request.Headers.Referrer = referer;
            }

            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
            {
                foreach (var sc in setCookies)
                {
                    try
                    {
                        cookies.SetCookies(currentUri, sc);
                    }
                    catch (CookieException)
                    {
                        // Ignore malformed third-party cookies.
                    }
                }
            }

            var statusCode = (int)response.StatusCode;
            if (statusCode is >= 300 and < 400 && response.Headers.Location is not null)
            {
                var nextLocation = response.Headers.Location;
                response.Dispose();
                if (!Uri.TryCreate(currentUri, nextLocation, out var nextUri)
                    || (nextUri.Scheme != Uri.UriSchemeHttp && nextUri.Scheme != Uri.UriSchemeHttps))
                {
                    return null;
                }
                currentUri = nextUri;
                continue;
            }

            return response;
        }

        return null;
    }

    private async Task<bool> IsPublicHostAsync(Uri uri, CancellationToken cancellationToken)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) || string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        if (IPAddress.TryParse(uri.Host, out var literalIp))
        {
            return WishlistLinkMetadataParser.IsPublicIpAddress(literalIp);
        }

        try
        {
            var addresses = await resolveHostAddressesAsync(uri.Host, cancellationToken);
            return addresses.Length > 0 && addresses.All(WishlistLinkMetadataParser.IsPublicIpAddress);
        }
        catch
        {
            return false;
        }
    }

    private static async Task<byte[]?> ReadBoundedBytesAsync(
        HttpContent content,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        await using var ms = new MemoryStream();
        var buffer = new byte[16 * 1024];
        var total = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > maxBytes)
            {
                if (maxBytes == MaxHtmlBytes)
                {
                    ms.Write(buffer, 0, read - (total - maxBytes));
                    break;
                }
                return null;
            }

            ms.Write(buffer, 0, read);
        }

        return ms.ToArray();
    }

    private static string DecodeHtml(byte[] bytes, string? headerCharset)
    {
        if (!string.IsNullOrWhiteSpace(headerCharset))
        {
            try
            {
                return Encoding.GetEncoding(headerCharset.Trim('"', '\'')).GetString(bytes);
            }
            catch
            {
                // Fallback to UTF-8.
            }
        }

        return Encoding.UTF8.GetString(bytes);
    }

    private static string? NormalizeImageContentType(string? mediaType, byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }
        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return "image/png";
        }
        if (bytes.Length >= 6 && bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == '8')
        {
            return "image/gif";
        }
        if (bytes.Length >= 12
            && bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F'
            && bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P')
        {
            return "image/webp";
        }

        var normalized = mediaType?.Trim().ToLowerInvariant();
        if (normalized == "image/jpg")
        {
            return "image/jpeg";
        }

        return normalized is "image/jpeg" or "image/png" or "image/webp" or "image/gif"
            ? normalized
            : null;
    }
}
