using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Webhooks;

// Sends one signed POST and describes how it went. It does not store anything.
public sealed class WebhookSender(IHttpClientFactory clients)
{
    public const string ClientName = "webhooks";
    public const string SignatureHeader = "X-TaskTracker-Signature-256";

    private static readonly JsonSerializerOptions PayloadJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Sign(byte[] payload, string secret) =>
        "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), payload));

    public async Task<WebhookDelivery> SendAsync(Webhook hook, string eventName, TaskItem? task, CancellationToken ct)
    {
        var deliveryId = Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new { id = deliveryId, @event = eventName, timestamp = DateTime.UtcNow, data = task }, PayloadJson);
        var delivery = new WebhookDelivery
        {
            WebhookId = hook.Id,
            Event = eventName,
            Status = "failed",
            Signature = Sign(payload, hook.Secret),
            Timestamp = DateTime.UtcNow
        };

        var started = Stopwatch.GetTimestamp();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, hook.Url) { Content = new ByteArrayContent(payload) };
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            request.Headers.UserAgent.ParseAdd($"TaskTracker-Webhook/{AppVersion.Current}");
            request.Headers.Add("X-TaskTracker-Event", eventName);
            request.Headers.Add("X-TaskTracker-Delivery", deliveryId);
            request.Headers.Add(SignatureHeader, delivery.Signature);

            // Only the status matters; the body of the answer is never read.
            using var client = clients.CreateClient(ClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            delivery.StatusCode = (int)response.StatusCode;
            delivery.Status = response.IsSuccessStatusCode ? "delivered" : "failed";
        }
        catch (HttpRequestException ex)
        {
            delivery.Error = ex.InnerException is BlockedAddressException
                ? ex.InnerException.Message
                : "The receiver could not be reached.";
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            delivery.Error = "The receiver did not answer in time.";
        }

        delivery.DurationMs = (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        return delivery;
    }
}
