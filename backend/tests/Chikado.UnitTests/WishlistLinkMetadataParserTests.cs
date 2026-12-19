using System.Net;
using Chikado.Infrastructure.Wishlists;
using Xunit;

namespace Chikado.UnitTests;

public sealed class WishlistLinkMetadataParserTests
{
    [Theory]
    [InlineData("https://www.digikala.com/product/dkp-12345/mug", true, "12345")]
    [InlineData("https://digikala.com/product/dkp-987654/", true, "987654")]
    [InlineData("https://www.instagram.com/p/C8xyz/", false, "")]
    public void TryExtractDigikalaProductId_MatchesExpectedUrls(string url, bool expectedSuccess, string expectedId)
    {
        var uri = new Uri(url);
        var ok = WishlistLinkMetadataParser.TryExtractDigikalaProductId(uri, out var id);
        Assert.Equal(expectedSuccess, ok);
        Assert.Equal(expectedId, id);
    }

    [Theory]
    [InlineData("https://www.digikala.com/product/dkp-123/.", "https://www.digikala.com/product/dkp-123/")]
    [InlineData("ببین چقدر قشنگه https://instagram.com/p/ABC123/?utm_source=ig", "https://instagram.com/p/ABC123/?utm_source=ig")]
    [InlineData("instagram.com/chikado.shop", "https://instagram.com/chikado.shop")]
    [InlineData("ftp://example.com/file", "")]
    [InlineData("javascript:alert(1)", "")]
    public void TryNormalizeInputUrl_HandlesShareTextAndRejectsUnsafeSchemes(string raw, string expected)
    {
        var ok = WishlistLinkMetadataParser.TryNormalizeInputUrl(raw, out _, out var normalized);
        if (string.IsNullOrEmpty(expected))
        {
            Assert.False(ok);
        }
        else
        {
            Assert.True(ok);
            Assert.Equal(expected, normalized);
        }
    }

    [Theory]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.0.0.5", false)]
    [InlineData("172.16.12.1", false)]
    [InlineData("192.168.1.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("::1", false)]
    [InlineData("8.8.8.8", true)]
    [InlineData("185.143.233.5", true)]
    public void IsPublicIpAddress_BlocksPrivateAndLoopbackRanges(string ipText, bool expectedPublic)
    {
        var ip = IPAddress.Parse(ipText);
        Assert.Equal(expectedPublic, WishlistLinkMetadataParser.IsPublicIpAddress(ip));
    }

    [Fact]
    public void ParseHtml_ExtractsJsonLdProductWithRialConvertedToTomans()
    {
        const string html = """
            <!doctype html>
            <html>
            <head>
              <title>ماگ سرامیکی دست ساز | فروشگاه نمونه</title>
              <meta property="og:site_name" content="فروشگاه نمونه" />
              <script type="application/ld+json">
              {
                "@context": "https://schema.org",
                "@type": "Product",
                "name": "ماگ سرامیکی دست ساز",
                "image": ["https://cdn.example.ir/images/mug.jpg"],
                "offers": {
                  "@type": "Offer",
                  "price": "4500000",
                  "priceCurrency": "IRR"
                }
              }
              </script>
            </head>
            <body></body>
            </html>
            """;

        var meta = WishlistLinkMetadataParser.ParseHtml(html, new Uri("https://shop.example.ir/product/mug"));
        Assert.Equal("ماگ سرامیکی دست ساز", meta.Title);
        Assert.Equal("https://cdn.example.ir/images/mug.jpg", meta.ImageUrl);
        Assert.Equal(450_000m, meta.PriceTomans);
    }

    [Fact]
    public void ParseHtml_ExtractsTorobTomanPriceAndRelativeImageUrl()
    {
        const string html = """
            <html>
            <head>
              <meta name="product_name" content="هدفون بی‌سیم" />
              <meta name="product_price" content="1.850.000" />
              <meta property="og:image" content="/media/headphones.webp" />
            </head>
            </html>
            """;

        var meta = WishlistLinkMetadataParser.ParseHtml(html, new Uri("https://myshop.ir/item/12"));
        Assert.Equal("هدفون بی‌سیم", meta.Title);
        Assert.Equal("https://myshop.ir/media/headphones.webp", meta.ImageUrl);
        Assert.Equal(1_850_000m, meta.PriceTomans);
    }

    [Fact]
    public void ParseHtml_ExtractsInstagramProductPhotoStoreTitleAndCaptionPrice()
    {
        const string html = """
            <html>
            <head>
              <meta property="og:title" content="فروشگاه سرامیک آبی on Instagram: &quot;ماگ لعابی جدید قیمت ۵۵۰ هزار تومان&quot;" />
              <meta property="og:image" content="https://scontent.cdninstagram.com/v/t51/mug.jpg" />
              <meta property="og:description" content="ماگ لعابی دست ساز قیمت ۵۵۰ هزار تومان برای سفارش دایرکت بدید" />
            </head>
            </html>
            """;

        var meta = WishlistLinkMetadataParser.ParseHtml(html, new Uri("https://www.instagram.com/p/C8TestPost/"));
        Assert.Equal("فروشگاه سرامیک آبی - ماگ لعابی جدید قیمت ۵۵۰ هزار تومان", meta.Title);
        Assert.Equal("https://scontent.cdninstagram.com/v/t51/mug.jpg", meta.ImageUrl);
        Assert.Equal(550_000m, meta.PriceTomans);
    }

    [Fact]
    public void ParseHtml_IgnoresInstagramLoginWallAndStaticLogo()
    {
        const string html = """
            <html>
            <head>
              <title>Login • Instagram</title>
              <meta property="og:image" content="https://static.cdninstagram.com/rsrc.php/v3/yx/r/logo.png" />
            </head>
            </html>
            """;

        var meta = WishlistLinkMetadataParser.ParseHtml(html, new Uri("https://www.instagram.com/accounts/login/"));
        Assert.Null(meta.Title);
        Assert.Null(meta.ImageUrl);
        Assert.Null(meta.PriceTomans);
    }

    [Theory]
    [InlineData("قیمت: ۱٬۲۵۰٬۰۰۰ تومان", 1_250_000)]
    [InlineData("فقط ۸۵۰ هزار تومن", 850_000)]
    [InlineData("۲.۵ میلیون تومان", 2_500_000)]
    [InlineData("مبلغ 3,000,000 ریال", 300_000)]
    [InlineData("موجود در فروشگاه برای هدیه", 0)]
    public void TryParsePersianPriceTomans_ParsesExpectedFormats(string text, decimal expected)
    {
        var actual = WishlistLinkMetadataParser.TryParsePersianPriceTomans(text) ?? 0m;
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void IsBotPreferredHost_AndGenericStorefrontTitle_MatchDigikalaCsrBehavior()
    {
        Assert.True(WishlistLinkMetadataParser.IsBotPreferredHost(new Uri("https://www.digikala.com/product/dkp-22624841/")));
        Assert.True(WishlistLinkMetadataParser.IsBotPreferredHost(new Uri("https://basalam.com/shop/product/123")));
        Assert.False(WishlistLinkMetadataParser.IsBotPreferredHost(new Uri("https://mywpblog.ir/product/mug")));

        Assert.True(WishlistLinkMetadataParser.IsGenericStorefrontTitle("فروشگاه اینترنتی دیجی‌کالا", "دیجی‌کالا"));
        Assert.False(WishlistLinkMetadataParser.IsGenericStorefrontTitle("گوشی موبایل شیائومی مدل Redmi Note 17", "دیجی‌کالا"));
    }
}
