using System.Buffers.Text;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskTracker.Api.Models;

// A bookmark in a sorted list: the sort value and the id of the last task the client has seen.
// The next page starts right after it, so tasks that are added or removed meanwhile do not make
// the client skip or repeat others, which can happen with offset.
public record TaskCursor(TaskSortField Sort, bool Descending, string? Value, int Id)
{
    public static TaskCursor After(TaskItem task, TaskQuery query) =>
        new(query.Sort, query.Descending, SortValue(task, query.Sort), task.Id);

    private static string? SortValue(TaskItem task, TaskSortField sort) => sort switch
    {
        TaskSortField.CreatedAt => Format(task.CreatedAt),
        TaskSortField.UpdatedAt => Format(task.UpdatedAt ?? task.CreatedAt),
        TaskSortField.DueDate => task.DueDate is { } dueDate ? Format(dueDate) : null,
        TaskSortField.Title => task.Title,
        TaskSortField.Priority => ((int)task.Priority).ToString(CultureInfo.InvariantCulture),
        _ => null
    };

    private static string Format(DateTime value) => value.ToString("O", CultureInfo.InvariantCulture);

    [JsonIgnore]
    public DateTime DateValue => DateTime.Parse(Value!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    [JsonIgnore]
    public TaskPriority PriorityValue => (TaskPriority)int.Parse(Value!, CultureInfo.InvariantCulture);

    // Opaque to clients: they only send back what they received.
    public string Encode() => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(this));

    // The text comes from the client, so anything that was not produced by Encode is rejected.
    public static bool TryDecode(string text, out TaskCursor? cursor)
    {
        cursor = null;
        try
        {
            var decoded = JsonSerializer.Deserialize<TaskCursor>(Base64Url.DecodeFromChars(text));
            if (decoded is null || !decoded.HasUsableValue())
            {
                return false;
            }

            cursor = decoded;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return false;
        }
    }

    private bool HasUsableValue() => Sort switch
    {
        TaskSortField.Id => true,
        TaskSortField.Title => Value is not null,
        TaskSortField.DueDate when Value is null => true, // the part of the list without due dates
        TaskSortField.CreatedAt or TaskSortField.UpdatedAt or TaskSortField.DueDate =>
            DateTime.TryParse(Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _),
        TaskSortField.Priority => int.TryParse(Value, CultureInfo.InvariantCulture, out _),
        _ => false
    };
}
