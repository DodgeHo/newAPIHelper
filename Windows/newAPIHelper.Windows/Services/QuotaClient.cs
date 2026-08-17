using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using NewAPIHelper.Windows.Models;

namespace NewAPIHelper.Windows.Services;

internal sealed class QuotaClient
{
    public async Task<QuotaSnapshot> FetchAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(config.AccessToken))
        {
            throw new InvalidOperationException("请先填写访问令牌。");
        }

        var endpoint = BuildEndpoint(config.BaseUrl);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(config.TimeoutSeconds));
        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.AccessToken.Trim());
        request.Headers.TryAddWithoutValidation("User-Agent", "cc-switch/1.0");
        request.Headers.TryAddWithoutValidation("New-Api-User", config.UserId);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new ByteArrayContent(Array.Empty<byte>());
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"查询超时（{config.TimeoutSeconds} 秒）。");
        }

        using (response)
        {
            string body;
            try
            {
                body = await response.Content.ReadAsStringAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"查询超时（{config.TimeoutSeconds} 秒）。");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"查询失败：HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            return ParseResponse(body, config.QuotaDivisor, config.Unit);
        }
    }

    internal static Uri BuildEndpoint(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var root) ||
            (root.Scheme != Uri.UriSchemeHttp && root.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("请求地址必须是有效的 HTTP 或 HTTPS 地址。");
        }

        return new Uri(root, "api/user/self");
    }

    internal static QuotaSnapshot ParseResponse(string json, decimal divisor, string unit)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var success = !root.TryGetProperty("success", out var successElement) || ReadSuccess(successElement);

        if (!success || !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
        {
            var message = root.TryGetProperty("message", out var messageElement)
                ? messageElement.ToString()
                : "查询失败：接口没有返回有效数据。";
            throw new InvalidOperationException(message);
        }

        if (divisor <= 0) throw new InvalidOperationException("额度换算除数必须大于 0。");
        var remainingRaw = ReadDecimal(data, "quota");
        var usedRaw = ReadDecimal(data, "used_quota");
        var planName = data.TryGetProperty("group", out var group) && !string.IsNullOrWhiteSpace(group.ToString())
            ? group.ToString()
            : "默认套餐";

        return new QuotaSnapshot
        {
            PlanName = planName,
            Remaining = remainingRaw / divisor,
            Used = usedRaw / divisor,
            Total = (remainingRaw + usedRaw) / divisor,
            Unit = unit,
            FetchedAt = DateTimeOffset.Now
        };
    }

    private static bool ReadSuccess(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.True) return true;
        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var number)) return number != 0;
        if (element.ValueKind == JsonValueKind.String && bool.TryParse(element.GetString(), out var boolean)) return boolean;
        return false;
    }

    private static decimal ReadDecimal(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out var element)) return 0m;
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out var number)) return number;
        if (element.ValueKind == JsonValueKind.String &&
            decimal.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        return 0m;
    }
}
