using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TeamTasks.Api.Data;

/// <summary>
/// SQLite saat dilimi bilgisini saklamaz. Zamanlar UTC yazıldığı için okurken de UTC olarak işaretlenir.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
