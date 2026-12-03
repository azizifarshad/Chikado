using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Notifications;
using Xunit;

namespace Chikado.UnitTests;

public sealed class ReminderScheduleAndWebPushTests
{
    [Fact]
    public void ReminderScheduleSelector_SelectsTimesWithinConfiguredTehranWindows()
    {
        var hitLunch = false;
        var hitEvening = false;
        var hitNight = false;

        for (var i = 0; i < 200; i++)
        {
            var time = ReminderScheduleSelector.GetScheduledTehranTime(
                Guid.NewGuid(),
                $"bday:{Guid.NewGuid():N}:1405:{i % 3}");

            var mins = time.Hour * 60 + time.Minute;
            var inLunch = mins >= 12 * 60 + 30 && mins < 14 * 60 + 30;
            var inEvening = mins >= 18 * 60 && mins < 19 * 60;
            var inNight = mins >= 20 * 60 && mins < 21 * 60;

            Assert.True(inLunch || inEvening || inNight, $"Unexpected time {time}");
            hitLunch |= inLunch;
            hitEvening |= inEvening;
            hitNight |= inNight;
        }

        Assert.True(hitLunch);
        Assert.True(hitEvening);
        Assert.True(hitNight);
    }

    [Fact]
    public void WebPushService_EncryptPayload_RoundTripsRfc8291AndBuildsVapidJwt()
    {
        using var uaEcdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var uaParams = uaEcdh.ExportParameters(false);
        byte[] uaPublic = [0x04, .. uaParams.Q.X!, .. uaParams.Q.Y!];
        byte[] authSecret = RandomNumberGenerator.GetBytes(16);

        const string originalJson = """{"title":"تولد دوستت نزدیکه","body":"۱۰ روز مونده به تولد علی"}""";
        var packet = WebPushService.EncryptPayload(originalJson, uaPublic, authSecret);

        // Parse RFC 8291 header: salt(16) || rs(4) || idlen(1) || asPub(65) || ciphertext || tag(16)
        var salt = packet[..16];
        var rs = BinaryPrimitives.ReadUInt32BigEndian(packet.AsSpan(16, 4));
        var idLen = packet[20];
        var asPublic = packet[21..86];
        var ciphertext = packet[86..^16];
        var tag = packet[^16..];

        Assert.Equal(4096u, rs);
        Assert.Equal(65, idLen);

        using var senderPub = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = asPublic[1..33], Y = asPublic[33..65] }
        });

        var sharedSecret = uaEcdh.DeriveRawSecretAgreement(senderPub.PublicKey);
        byte[] keyInfo = [.. Encoding.ASCII.GetBytes("WebPush: info\0"), .. uaPublic, .. asPublic];
        byte[] ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, 32, authSecret, keyInfo);
        byte[] cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        byte[] nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        var decryptedPadded = new byte[ciphertext.Length];
        using var aesGcm = new AesGcm(cek, 16);
        aesGcm.Decrypt(nonce, ciphertext, tag, decryptedPadded);

        Assert.Equal(0x02, decryptedPadded[^1]);
        var roundTripText = Encoding.UTF8.GetString(decryptedPadded[..^1]);
        Assert.Equal(originalJson, roundTripText);

        using var vapidKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var vapidParams = vapidKey.ExportParameters(true);
        byte[] vapidPub = [0x04, .. vapidParams.Q.X!, .. vapidParams.Q.Y!];
        var jwt = WebPushService.BuildVapidJwt(
            new Uri("https://fcm.googleapis.com/fcm/send/sample"),
            "mailto:support@chikado.fun",
            vapidPub,
            vapidParams.D!);

        Assert.Equal(3, jwt.Split('.').Length);
    }

    [Fact]
    public void BirthdayReminderJob_IncludesExactDayOffsetAndCopiesAndMuteKey()
    {
        Assert.Equal([10, 7, 1, 0], BirthdayReminderJob.ReminderOffsetsDays);

        var (b0Title, b0Message) = BirthdayReminderJob.BuildBirthdayCopy("علی", 0);
        Assert.Contains("امروز تولد علی", b0Title);
        Assert.Contains("امروز تولد علی", b0Message);

        var (e10Title, _) = BirthdayReminderJob.BuildEventCopy("سالگرد ازدواج", 10);
        Assert.Contains("۱۰ روز مونده تا سالگرد ازدواج", e10Title);

        var (e0Title, e0Message) = BirthdayReminderJob.BuildEventCopy("سالگرد ازدواج", 0);
        Assert.Contains("امروز سالگرد ازدواج", e0Title);
        Assert.Contains("امروز سالگرد ازدواج", e0Message);

        Assert.Equal("bday:abc:1405:muted", BirthdayReminderJob.BuildMuteKey("bday:abc:1405"));
    }
}
