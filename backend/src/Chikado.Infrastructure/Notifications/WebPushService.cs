using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chikado.Infrastructure.Notifications;

public sealed class WebPushService(
    ChikadoDbContext dbContext,
    IHttpClientFactory httpClientFactory,
    IOptions<WebPushOptions> optionsAccessor,
    ILogger<WebPushService> logger) : IWebPushService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly WebPushOptions _options = optionsAccessor.Value;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.PublicKey)
        && !string.IsNullOrWhiteSpace(_options.PrivateKey);

    public string PublicKey => _options.PublicKey.Trim();

    public async Task UpsertSubscriptionAsync(
        Guid userId,
        UpsertPushSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var endpoint = request.Endpoint.Trim();
        var existing = await dbContext.PushSubscriptions
            .FirstOrDefaultAsync(p => p.Endpoint == endpoint, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        if (existing is not null)
        {
            existing.UserId = userId;
            existing.P256dh = request.Keys.P256dh.Trim();
            existing.Auth = request.Keys.Auth.Trim();
            existing.UserAgent = request.UserAgent;
            existing.UpdatedAt = now;
        }
        else
        {
            dbContext.PushSubscriptions.Add(new PushSubscription
            {
                UserId = userId,
                Endpoint = endpoint,
                P256dh = request.Keys.P256dh.Trim(),
                Auth = request.Keys.Auth.Trim(),
                UserAgent = request.UserAgent,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveSubscriptionAsync(
        Guid userId,
        string endpoint,
        CancellationToken cancellationToken = default)
    {
        var trimmed = endpoint.Trim();
        var sub = await dbContext.PushSubscriptions
            .FirstOrDefaultAsync(p => p.UserId == userId && p.Endpoint == trimmed, cancellationToken);

        if (sub is not null)
        {
            dbContext.PushSubscriptions.Remove(sub);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task SendToUserAsync(
        Guid userId,
        WebPushMessage message,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return;
        }

        var subscriptions = await dbContext.PushSubscriptions
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken);

        if (subscriptions.Count == 0)
        {
            return;
        }

        var payloadJson = JsonSerializer.Serialize(new
        {
            title = message.Title,
            body = message.Body,
            url = message.Url,
            tag = message.Tag,
            icon = "/icon-192.png",
            badge = "/icon-192.png"
        }, JsonOptions);

        var client = httpClientFactory.CreateClient(nameof(WebPushService));
        var staleSubscriptions = new List<PushSubscription>();

        foreach (var sub in subscriptions)
        {
            try
            {
                var endpointUri = new Uri(sub.Endpoint, UriKind.Absolute);
                var encryptedBody = EncryptPayload(
                    payloadJson,
                    FromBase64Url(sub.P256dh),
                    FromBase64Url(sub.Auth));

                var jwt = BuildVapidJwt(
                    endpointUri,
                    _options.Subject,
                    FromBase64Url(_options.PublicKey),
                    FromBase64Url(_options.PrivateKey));

                using var req = new HttpRequestMessage(HttpMethod.Post, endpointUri);
                req.Headers.TryAddWithoutValidation("Authorization", $"vapid t={jwt}, k={PublicKey}");
                req.Headers.TryAddWithoutValidation("TTL", "86400");
                req.Headers.TryAddWithoutValidation("Urgency", "high");

                var content = new ByteArrayContent(encryptedBody);
                content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                content.Headers.ContentEncoding.Add("aes128gcm");
                req.Content = content;

                using var response = await client.SendAsync(req, cancellationToken);
                if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
                {
                    staleSubscriptions.Add(sub);
                }
                else if (!response.IsSuccessStatusCode)
                {
                    var respBody = await response.Content.ReadAsStringAsync(cancellationToken);
                    logger.LogWarning(
                        "WebPush delivery to {EndpointHost} returned {StatusCode}: {Body}",
                        endpointUri.Host,
                        (int)response.StatusCode,
                        respBody);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "WebPush delivery failed for user {UserId}", userId);
            }
        }

        if (staleSubscriptions.Count > 0)
        {
            dbContext.PushSubscriptions.RemoveRange(staleSubscriptions);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    internal static byte[] EncryptPayload(string payloadUtf8, byte[] uaPublicBytes, byte[] authSecretBytes)
    {
        if (uaPublicBytes.Length != 65 || uaPublicBytes[0] != 0x04)
        {
            throw new ArgumentException("Invalid P-256 subscription public key.", nameof(uaPublicBytes));
        }

        if (authSecretBytes.Length != 16)
        {
            throw new ArgumentException("Invalid WebPush auth secret length.", nameof(authSecretBytes));
        }

        var uaEcParams = new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint
            {
                X = uaPublicBytes[1..33],
                Y = uaPublicBytes[33..65]
            }
        };

        using var senderEcdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        using var uaEcdh = ECDiffieHellman.Create(uaEcParams);
        var senderParams = senderEcdh.ExportParameters(includePrivateParameters: false);
        byte[] asPublicBytes = [0x04, .. senderParams.Q.X!, .. senderParams.Q.Y!];

        var sharedSecret = senderEcdh.DeriveRawSecretAgreement(uaEcdh.PublicKey);

        byte[] webPushInfoPrefix = Encoding.ASCII.GetBytes("WebPush: info\0");
        byte[] keyInfo = [.. webPushInfoPrefix, .. uaPublicBytes, .. asPublicBytes];
        byte[] ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, 32, authSecretBytes, keyInfo);

        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] cek = HKDF.DeriveKey(
            HashAlgorithmName.SHA256,
            ikm,
            16,
            salt,
            Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        byte[] nonce = HKDF.DeriveKey(
            HashAlgorithmName.SHA256,
            ikm,
            12,
            salt,
            Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        byte[] plaintextBytes = Encoding.UTF8.GetBytes(payloadUtf8);
        byte[] paddedPlaintext = [.. plaintextBytes, 0x02];
        byte[] ciphertext = new byte[paddedPlaintext.Length];
        byte[] tag = new byte[16];

        using var aesGcm = new AesGcm(cek, 16);
        aesGcm.Encrypt(nonce, paddedPlaintext, ciphertext, tag);

        var header = new byte[16 + 4 + 1 + 65];
        Buffer.BlockCopy(salt, 0, header, 0, 16);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(16, 4), 4096);
        header[20] = 65;
        Buffer.BlockCopy(asPublicBytes, 0, header, 21, 65);

        return [.. header, .. ciphertext, .. tag];
    }

    internal static string BuildVapidJwt(
        Uri endpointUri,
        string subject,
        byte[] publicKeyBytes,
        byte[] privateKeyBytes,
        DateTimeOffset? nowOverride = null)
    {
        if (publicKeyBytes.Length != 65 || publicKeyBytes[0] != 0x04)
        {
            throw new ArgumentException("Invalid VAPID public key.", nameof(publicKeyBytes));
        }

        if (privateKeyBytes.Length != 32)
        {
            throw new ArgumentException("Invalid VAPID private key.", nameof(privateKeyBytes));
        }

        var now = nowOverride ?? DateTimeOffset.UtcNow;
        var audience = endpointUri.GetLeftPart(UriPartial.Authority);

        var headerJson = """{"typ":"JWT","alg":"ES256"}""";
        var payloadJson = JsonSerializer.Serialize(new
        {
            aud = audience,
            exp = now.AddHours(12).ToUnixTimeSeconds(),
            sub = string.IsNullOrWhiteSpace(subject) ? "mailto:support@chikado.fun" : subject.Trim()
        });

        var encodedHeader = ToBase64Url(Encoding.UTF8.GetBytes(headerJson));
        var encodedPayload = ToBase64Url(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = $"{encodedHeader}.{encodedPayload}";

        var ecParams = new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint
            {
                X = publicKeyBytes[1..33],
                Y = publicKeyBytes[33..65]
            },
            D = privateKeyBytes
        };

        using var ecdsa = ECDsa.Create(ecParams);
        var signature = ecdsa.SignData(
            Encoding.UTF8.GetBytes(signingInput),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        return $"{signingInput}.{ToBase64Url(signature)}";
    }

    internal static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    internal static byte[] FromBase64Url(string value)
    {
        var padded = value.Trim().Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
        }
        return Convert.FromBase64String(padded);
    }
}
