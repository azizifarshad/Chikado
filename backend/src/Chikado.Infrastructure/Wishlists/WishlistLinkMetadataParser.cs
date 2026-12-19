using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Chikado.Application.Auth;

namespace Chikado.Infrastructure.Wishlists;

internal sealed record ParsedLinkMetadata(
    string? Title,
    string? ImageUrl,
    decimal? PriceTomans,
    string? SiteName,
    string? FallbackImageUrl = null);

internal static partial class WishlistLinkMetadataParser
{
    private const int MaxTitleLength = 150;

    private static readonly HashSet<string> ForeignCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "USD", "EUR", "GBP", "CAD", "AUD", "TRY", "AED", "SAR", "JPY", "CNY", "RUB", "CHF"
    };

    private static readonly HashSet<string> InstagramNonProfileSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "reel", "reels", "stories", "explore", "accounts", "tv", "share", "direct", "about", "legal", "developer"
    };

    public static bool TryNormalizeInputUrl(string? rawInput, out Uri? uri, out string normalizedUrl)
    {
        uri = null;
        normalizedUrl = string.Empty;
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return false;
        }

        var trimmed = rawInput.Trim();
        string candidate;

        var embeddedMatch = EmbeddedHttpUrlRegex().Match(trimmed);
        if (embeddedMatch.Success)
        {
            candidate = TrimTrailingUrlPunctuation(embeddedMatch.Value);
        }
        else if (!trimmed.Contains(' ') && !trimmed.Contains("://", StringComparison.Ordinal))
        {
            candidate = $"https://{TrimTrailingUrlPunctuation(trimmed)}";
        }
        else
        {
            candidate = TrimTrailingUrlPunctuation(trimmed);
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var parsed)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(parsed.Host)
            || !string.IsNullOrEmpty(parsed.UserInfo)
            || !parsed.Host.Contains('.'))
        {
            return false;
        }

        uri = parsed;
        normalizedUrl = parsed.AbsoluteUri;
        return true;
    }

    public static bool IsPublicIpAddress(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (IPAddress.IsLoopback(ip))
        {
            return false;
        }

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return b[0] switch
            {
                0 => false, // 0.0.0.0/8
                10 => false, // 10.0.0.0/8
                127 => false, // 127.0.0.0/8
                >= 224 => false, // multicast & reserved
                100 when b[1] >= 64 && b[1] <= 127 => false, // CGNAT 100.64.0.0/10
                169 when b[1] == 254 => false, // link-local 169.254.0.0/16
                172 when b[1] >= 16 && b[1] <= 31 => false, // 172.16.0.0/12
                192 when b[1] == 0 && b[2] == 0 => false, // 192.0.0.0/24
                192 when b[1] == 0 && b[2] == 2 => false, // TEST-NET-1
                192 when b[1] == 168 => false, // 192.168.0.0/16
                198 when b[1] == 18 || b[1] == 19 => false, // 198.18.0.0/15
                198 when b[1] == 51 && b[2] == 100 => false, // TEST-NET-2
                203 when b[1] == 0 && b[2] == 113 => false, // TEST-NET-3
                _ => true
            };
        }

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.Equals(IPAddress.IPv6None)
                || ip.Equals(IPAddress.IPv6Any)
                || ip.IsIPv6LinkLocal
                || ip.IsIPv6SiteLocal
                || ip.IsIPv6Multicast
                || ip.IsIPv6UniqueLocal)
            {
                return false;
            }

            var bytes = ip.GetAddressBytes();
            if ((bytes[0] & 0xFE) == 0xFC) // fc00::/7 ULA
            {
                return false;
            }

            return true;
        }

        return false;
    }

    public static bool IsInstagramUri(Uri uri) =>
        uri.Host.EndsWith("instagram.com", StringComparison.OrdinalIgnoreCase)
        || uri.Host.Equals("instagr.am", StringComparison.OrdinalIgnoreCase);

    public static bool IsTelegramUri(Uri uri) =>
        uri.Host.Equals("t.me", StringComparison.OrdinalIgnoreCase)
        || uri.Host.EndsWith(".t.me", StringComparison.OrdinalIgnoreCase)
        || uri.Host.Equals("telegram.me", StringComparison.OrdinalIgnoreCase);

    private static readonly string[] BotPreferredDomains =
    [
        "digikala.com",
        "basalam.com",
        "torob.com",
        "technolife.ir",
        "khanoumi.com",
        "snappshop.ir",
        "timcheh.com"
    ];

    public static bool IsBotPreferredHost(Uri uri) =>
        BotPreferredDomains.Any(domain =>
            uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith($".{domain}", StringComparison.OrdinalIgnoreCase));

    public static bool IsGenericStorefrontTitle(string? title, string? siteName)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return true;
        }

        var t = title.Trim();
        if (!string.IsNullOrWhiteSpace(siteName) && string.Equals(t, siteName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return t is "فروشگاه اینترنتی دیجی‌کالا" or "دیجی‌کالا" or "Digikala" or "Instagram" or "باسلام" or "ترب";
    }

    public static bool TryExtractDigikalaProductId(Uri uri, out string productId)
    {
        productId = string.Empty;
        if (!uri.Host.EndsWith("digikala.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var m = DigikalaProductIdRegex().Match(uri.AbsolutePath);
        if (!m.Success)
        {
            return false;
        }

        productId = m.Groups[1].Value;
        return true;
    }

    public static string? TryExtractInstagramHandle(Uri uri)
    {
        if (!IsInstagramUri(uri))
        {
            return null;
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return null;
        }

        var first = segments[0].Trim().TrimStart('@');
        if (string.IsNullOrWhiteSpace(first) || InstagramNonProfileSegments.Contains(first))
        {
            return null;
        }

        return $"@{first}";
    }

    public static ParsedLinkMetadata ParseHtml(string html, Uri pageUri)
    {
        var isInstagram = IsInstagramUri(pageUri);
        var metaMap = ExtractMetaDictionary(html);
        var (ldTitle, ldImage, ldPriceTomans) = ExtractFromJsonLd(html);

        var siteName = GetMeta(metaMap, "og:site_name", "application-name");
        var rawTitle = FirstNonEmpty(
            ldTitle,
            GetMeta(metaMap, "og:title", "twitter:title", "product_name", "title"),
            ExtractTitleTag(html));

        var rawDescription = GetMeta(metaMap, "og:description", "twitter:description", "description");

        var cleanedTitle = isInstagram
            ? CleanInstagramTitle(rawTitle, rawDescription, pageUri)
            : CleanGenericTitle(rawTitle, siteName);

        var rawImage = FirstNonEmpty(
            GetMeta(metaMap, "og:image:secure_url", "og:image", "og:image:url", "twitter:image", "twitter:image:src", "image"),
            ldImage);

        var resolvedImage = ResolveImageUrl(rawImage, pageUri, isInstagram);
        var resolvedLdImage = ResolveImageUrl(ldImage, pageUri, isInstagram);
        var fallbackImage = !string.Equals(resolvedImage, resolvedLdImage, StringComparison.OrdinalIgnoreCase)
            ? resolvedLdImage
            : null;

        var priceTomans = ResolveStructuredPriceTomans(metaMap, ldPriceTomans, pageUri, rawDescription);
        if (!priceTomans.HasValue)
        {
            priceTomans = FirstNonNull(
                TryParsePersianPriceTomans(rawDescription),
                TryParsePersianPriceTomans(rawTitle));
        }

        return new ParsedLinkMetadata(cleanedTitle, resolvedImage, priceTomans, siteName, fallbackImage);
    }

    public static decimal? TryParsePersianPriceTomans(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var normalized = NormalizeDigitsAndSeparators(text);

        // 1) "۲.۵ میلیون تومان" / "2,5 میلیون تومن"
        var millionMatch = MillionPriceRegex().Match(normalized);
        if (millionMatch.Success && TryParseDecimalToken(millionMatch.Groups[1].Value, out var millions))
        {
            var value = Math.Round(millions * 1_000_000m, 0, MidpointRounding.AwayFromZero);
            if (IsPlausibleTomanPrice(value))
            {
                return value;
            }
        }

        // 2) "۸۵۰ هزار تومان" / "850 هزار تومن"
        var thousandMatch = ThousandPriceRegex().Match(normalized);
        if (thousandMatch.Success && TryParseDecimalToken(thousandMatch.Groups[1].Value, out var thousands))
        {
            var value = Math.Round(thousands * 1_000m, 0, MidpointRounding.AwayFromZero);
            if (IsPlausibleTomanPrice(value))
            {
                return value;
            }
        }

        // 3) Explicit "1,500,000 تومان" / "1.500.000 تومن" / "1500000 ریال"
        var explicitMatch = ExplicitCurrencyPriceRegex().Match(normalized);
        if (explicitMatch.Success)
        {
            var numberToken = explicitMatch.Groups[1].Value;
            var unit = explicitMatch.Groups[2].Value;
            if (TryParseGroupedInteger(numberToken, out var amount))
            {
                var tomans = unit.Contains("ریال", StringComparison.Ordinal)
                    ? Math.Round(amount / 10m, 0, MidpointRounding.AwayFromZero)
                    : amount;
                if (IsPlausibleTomanPrice(tomans))
                {
                    return tomans;
                }
            }
        }

        return null;
    }

    public static decimal? NormalizeCurrencyPriceToTomans(string? rawAmount, string? rawCurrency, bool defaultToToman)
    {
        if (string.IsNullOrWhiteSpace(rawAmount))
        {
            return null;
        }

        var normalizedDigits = NormalizeDigitsAndSeparators(rawAmount).Trim();
        if (!TryParseNumericAmount(normalizedDigits, out var amount) || amount <= 0)
        {
            return null;
        }

        var currency = rawCurrency?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!string.IsNullOrEmpty(currency) && ForeignCurrencies.Contains(currency))
        {
            return null;
        }

        decimal tomans;
        if (currency is "IRR" or "RIAL" or "ریال")
        {
            tomans = Math.Round(amount / 10m, 0, MidpointRounding.AwayFromZero);
        }
        else if (currency is "IRT" or "TMN" or "TOMAN" or "تومان" or "تومن" || (string.IsNullOrEmpty(currency) && defaultToToman))
        {
            tomans = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
        }
        else
        {
            return null;
        }

        return IsPlausibleTomanPrice(tomans) ? tomans : null;
    }

    private static decimal? ResolveStructuredPriceTomans(
        Dictionary<string, string> metaMap,
        (decimal Amount, string? Currency)? ldPrice,
        Uri pageUri,
        string? description)
    {
        // Torob standard meta tag is always in Tomans
        var torobPrice = GetMeta(metaMap, "product_price");
        if (!string.IsNullOrWhiteSpace(torobPrice))
        {
            var parsed = NormalizeCurrencyPriceToTomans(torobPrice, "IRT", defaultToToman: true);
            if (parsed.HasValue)
            {
                return parsed;
            }
        }

        var hintRial = description?.Contains("ریال", StringComparison.Ordinal) == true;
        var defaultToman = pageUri.Host.EndsWith(".ir", StringComparison.OrdinalIgnoreCase) && !hintRial;

        if (ldPrice.HasValue)
        {
            var parsed = NormalizeCurrencyPriceToTomans(
                ldPrice.Value.Amount.ToString(CultureInfo.InvariantCulture),
                ldPrice.Value.Currency,
                defaultToToman: string.IsNullOrWhiteSpace(ldPrice.Value.Currency) && defaultToman);
            if (parsed.HasValue)
            {
                return parsed;
            }
        }

        var metaAmount = GetMeta(metaMap, "product:price:amount", "og:price:amount", "price");
        var metaCurrency = GetMeta(metaMap, "product:price:currency", "og:price:currency", "pricecurrency");
        if (!string.IsNullOrWhiteSpace(metaAmount))
        {
            var parsed = NormalizeCurrencyPriceToTomans(metaAmount, metaCurrency, defaultToman);
            if (parsed.HasValue)
            {
                return parsed;
            }
        }

        return null;
    }

    private static Dictionary<string, string> ExtractMetaDictionary(string html)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match tagMatch in MetaTagRegex().Matches(html))
        {
            var tag = tagMatch.Value;
            string? key = null;
            string? value = null;

            foreach (Match attrMatch in HtmlAttrRegex().Matches(tag))
            {
                var attrName = attrMatch.Groups["name"].Value.ToLowerInvariant();
                var attrVal = WebUtility.HtmlDecode(attrMatch.Groups["val"].Value).Trim();
                if (attrName is "property" or "name" or "itemprop")
                {
                    key ??= attrVal;
                }
                else if (attrName == "content")
                {
                    value ??= attrVal;
                }
            }

            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value) && !dict.ContainsKey(key))
            {
                dict[key] = value;
            }
        }

        return dict;
    }

    private static (string? Title, string? ImageUrl, (decimal Amount, string? Currency)? Price) ExtractFromJsonLd(string html)
    {
        string? foundTitle = null;
        string? foundImage = null;
        (decimal Amount, string? Currency)? foundPrice = null;

        foreach (Match scriptMatch in JsonLdScriptRegex().Matches(html))
        {
            var json = scriptMatch.Groups[1].Value.Trim();
            if (string.IsNullOrWhiteSpace(json))
            {
                continue;
            }

            try
            {
                using var doc = JsonDocument.Parse(json);
                InspectJsonLdElement(doc.RootElement, ref foundTitle, ref foundImage, ref foundPrice);
            }
            catch (JsonException)
            {
                // Ignore invalid JSON-LD blocks on third-party sites.
            }
        }

        return (foundTitle, foundImage, foundPrice);
    }

    private static void InspectJsonLdElement(
        JsonElement el,
        ref string? title,
        ref string? imageUrl,
        ref (decimal Amount, string? Currency)? price)
    {
        if (el.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in el.EnumerateArray())
            {
                InspectJsonLdElement(item, ref title, ref imageUrl, ref price);
            }
            return;
        }

        if (el.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (el.TryGetProperty("@graph", out var graphEl))
        {
            InspectJsonLdElement(graphEl, ref title, ref imageUrl, ref price);
        }

        var isProduct = HasType(el, "Product") || HasType(el, "ProductGroup");
        if (isProduct)
        {
            title ??= ReadStringOrNull(el, "name");
            imageUrl ??= ReadJsonLdImage(el);
            if (!price.HasValue && el.TryGetProperty("offers", out var offersEl))
            {
                price = ReadJsonLdOfferPrice(offersEl);
            }
        }
        else if (!price.HasValue && (HasType(el, "Offer") || HasType(el, "AggregateOffer")))
        {
            price = ReadJsonLdOfferPrice(el);
        }
    }

    private static bool HasType(JsonElement obj, string expectedType)
    {
        if (!obj.TryGetProperty("@type", out var typeEl))
        {
            return false;
        }

        if (typeEl.ValueKind == JsonValueKind.String)
        {
            return string.Equals(typeEl.GetString(), expectedType, StringComparison.OrdinalIgnoreCase);
        }

        if (typeEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in typeEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String
                    && string.Equals(item.GetString(), expectedType, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string? ReadJsonLdImage(JsonElement obj)
    {
        if (!obj.TryGetProperty("image", out var imgEl))
        {
            return null;
        }

        return imgEl.ValueKind switch
        {
            JsonValueKind.String => imgEl.GetString(),
            JsonValueKind.Array => imgEl.EnumerateArray()
                .Select(item => item.ValueKind == JsonValueKind.String
                    ? item.GetString()
                    : item.ValueKind == JsonValueKind.Object ? ReadStringOrNull(item, "url") : null)
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)),
            JsonValueKind.Object => ReadStringOrNull(imgEl, "url") ?? ReadStringOrNull(imgEl, "contentUrl"),
            _ => null
        };
    }

    private static (decimal Amount, string? Currency)? ReadJsonLdOfferPrice(JsonElement offerEl)
    {
        if (offerEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in offerEl.EnumerateArray())
            {
                var found = ReadJsonLdOfferPrice(item);
                if (found.HasValue)
                {
                    return found;
                }
            }
            return null;
        }

        if (offerEl.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var currency = ReadStringOrNull(offerEl, "priceCurrency");
        var rawPrice = ReadScalarAsString(offerEl, "price")
            ?? ReadScalarAsString(offerEl, "lowPrice")
            ?? ReadScalarAsString(offerEl, "highPrice");

        if (!string.IsNullOrWhiteSpace(rawPrice)
            && TryParseNumericAmount(NormalizeDigitsAndSeparators(rawPrice), out var parsed)
            && parsed > 0)
        {
            return (parsed, currency);
        }

        if (offerEl.TryGetProperty("offers", out var nestedOffers))
        {
            return ReadJsonLdOfferPrice(nestedOffers);
        }

        return null;
    }

    private static string? CleanInstagramTitle(string? rawTitle, string? rawDescription, Uri pageUri)
    {
        var candidate = rawTitle?.Trim();
        if (string.IsNullOrWhiteSpace(candidate)
            || string.Equals(candidate, "Instagram", StringComparison.OrdinalIgnoreCase)
            || candidate.Contains("Login", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // Pattern 1: `Shop Name on Instagram: "Product caption..."`
        var postColonIdx = candidate.IndexOf("on Instagram:", StringComparison.OrdinalIgnoreCase);
        if (postColonIdx > 0)
        {
            var account = candidate[..postColonIdx].Trim();
            var caption = candidate[(postColonIdx + "on Instagram:".Length)..].Trim().Trim('"', '“', '”', '«', '»');
            var chosen = !string.IsNullOrWhiteSpace(caption) ? $"{account} - {caption}" : account;
            return TruncateTitle(chosen);
        }

        // Pattern 2: `Shop Name (@handle) • Instagram photos and videos`
        var bulletIdx = candidate.IndexOf('•');
        if (bulletIdx > 0)
        {
            var left = candidate[..bulletIdx].Trim();
            if (!string.IsNullOrWhiteSpace(left) && !string.Equals(left, "Instagram", StringComparison.OrdinalIgnoreCase))
            {
                return TruncateTitle(left);
            }
        }

        if (!string.IsNullOrWhiteSpace(rawDescription) && rawDescription.Contains("Instagram", StringComparison.OrdinalIgnoreCase) is false)
        {
            return TruncateTitle(rawDescription.Trim());
        }

        return TruncateTitle(candidate);
    }

    private static string? CleanGenericTitle(string? rawTitle, string? siteName)
    {
        if (string.IsNullOrWhiteSpace(rawTitle))
        {
            return null;
        }

        var cleaned = WebUtility.HtmlDecode(rawTitle).Trim();
        if (!string.IsNullOrWhiteSpace(siteName))
        {
            foreach (var sep in new[] { " | ", " - ", " – ", " : ", " :: " })
            {
                var suffix = $"{sep}{siteName}";
                if (cleaned.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && cleaned.Length > suffix.Length + 3)
                {
                    cleaned = cleaned[..^suffix.Length].Trim();
                    break;
                }
            }
        }

        cleaned = WhitespaceRegex().Replace(cleaned, " ").Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? null : TruncateTitle(cleaned);
    }

    private static string TruncateTitle(string value)
    {
        var singleLine = WhitespaceRegex().Replace(value, " ").Trim();
        return singleLine.Length <= MaxTitleLength
            ? singleLine
            : $"{singleLine[..(MaxTitleLength - 1)].TrimEnd()}…";
    }

    private static string? ResolveImageUrl(string? rawImage, Uri pageUri, bool isInstagram)
    {
        if (string.IsNullOrWhiteSpace(rawImage))
        {
            return null;
        }

        var trimmed = rawImage.Trim();
        if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!Uri.TryCreate(pageUri, trimmed, out var resolved))
        {
            return null;
        }

        if (resolved.Scheme != Uri.UriSchemeHttp && resolved.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        if (isInstagram && (resolved.Host.StartsWith("static.", StringComparison.OrdinalIgnoreCase)
            || resolved.AbsolutePath.Contains("rsrc.php", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return resolved.AbsoluteUri;
    }

    private static string? ExtractTitleTag(string html)
    {
        var match = TitleTagRegex().Match(html);
        return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value).Trim() : null;
    }

    private static string? GetMeta(Dictionary<string, string> metaMap, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (metaMap.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val))
            {
                return val;
            }
        }
        return null;
    }

    private static string? ReadStringOrNull(JsonElement obj, string propertyName) =>
        obj.TryGetProperty(propertyName, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString()?.Trim()
            : null;

    private static string? ReadScalarAsString(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var el))
        {
            return null;
        }

        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString()?.Trim(),
            JsonValueKind.Number => el.GetRawText(),
            _ => null
        };
    }

    private static string NormalizeDigitsAndSeparators(string input)
    {
        Span<char> buffer = input.Length <= 512 ? stackalloc char[input.Length] : new char[input.Length];
        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            buffer[i] = ch switch
            {
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                '٬' or '،' => ',',
                '٫' => '.',
                _ => ch
            };
        }
        return new string(buffer);
    }

    private static bool TryParseGroupedInteger(string token, out decimal amount)
    {
        amount = 0;
        var digitsOnly = NonDigitRegex().Replace(token, string.Empty);
        return decimal.TryParse(digitsOnly, NumberStyles.None, CultureInfo.InvariantCulture, out amount);
    }

    private static bool TryParseDecimalToken(string token, out decimal amount)
    {
        var normalized = token.Replace('/', '.').Replace(',', '.').Trim();
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    private static bool TryParseNumericAmount(string token, out decimal amount)
    {
        amount = 0;
        var cleaned = token.Replace(",", string.Empty).Replace(" ", string.Empty).Trim();
        if (cleaned.Count(c => c == '.') > 1 || DotGroupedIntegerRegex().IsMatch(cleaned))
        {
            cleaned = cleaned.Replace(".", string.Empty);
        }
        return decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    private static bool IsPlausibleTomanPrice(decimal tomans) =>
        tomans >= 1_000m && tomans <= 5_000_000_000m;

    private static string TrimTrailingUrlPunctuation(string url) =>
        url.TrimEnd('.', ',', ';', ')', ']', '}', '»', '>', '"', '\'', '،', '؛');

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    private static decimal? FirstNonNull(params decimal?[] values) =>
        values.FirstOrDefault(v => v.HasValue);

    [GeneratedRegex(@"https?://[^\s<>\""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EmbeddedHttpUrlRegex();

    [GeneratedRegex(@"/product/dkp-(\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DigikalaProductIdRegex();

    [GeneratedRegex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex MetaTagRegex();

    [GeneratedRegex(@"(?<name>[a-zA-Z0-9:_-]+)\s*=\s*(?:""(?<val>[^""]*)""|'(?<val>[^']*)')", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlAttrRegex();

    [GeneratedRegex(@"<script[^>]*type\s*=\s*[""']application/ld\+json[""'][^>]*>(.*?)</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex JsonLdScriptRegex();

    [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex TitleTagRegex();

    [GeneratedRegex(@"(\d+(?:[./,]\d+)?)\s*(?:میلیون)\s*(?:تومان|تومن)?", RegexOptions.CultureInvariant)]
    private static partial Regex MillionPriceRegex();

    [GeneratedRegex(@"(\d+(?:[./,]\d+)?)\s*(?:هزار)\s*(?:تومان|تومن)?", RegexOptions.CultureInvariant)]
    private static partial Regex ThousandPriceRegex();

    [GeneratedRegex(@"(\d[\d.,\s]{0,18}\d|\d{2,15})\s*(تومان|تومن|ریال)", RegexOptions.CultureInvariant)]
    private static partial Regex ExplicitCurrencyPriceRegex();

    [GeneratedRegex(@"\D+")]
    private static partial Regex NonDigitRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex DotGroupedIntegerRegex();
}
