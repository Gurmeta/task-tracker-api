using Microsoft.Net.Http.Headers;

namespace TaskTracker.Api.Services;

// The If-Match header: "apply this change only if the task still has the version I have seen".
public sealed class IfMatch
{
    private readonly IList<EntityTagHeaderValue> _tags;

    private IfMatch(IList<EntityTagHeaderValue> tags) => _tags = tags;

    public static string ETag(int version) => $"\"v{version}\"";

    // No header means no condition (null). A header that cannot be parsed matches nothing, so the
    // client gets 412 instead of an overwrite it tried to prevent.
    public static IfMatch? Parse(string? header) =>
        header is null ? null
        : EntityTagHeaderValue.TryParseList([header], out var tags) ? new IfMatch(tags)
        : new IfMatch([]);

    // RFC 9110 requires the strong comparison here, so weak tags (W/"v1") never match.
    public bool Allows(int version) =>
        _tags.Any(t => t.Equals(EntityTagHeaderValue.Any) || (!t.IsWeak && t.Tag.Equals(ETag(version))));
}
