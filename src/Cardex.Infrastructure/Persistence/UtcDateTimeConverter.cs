using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Cardex.Infrastructure.Persistence;

/// <summary>Stores the value unchanged and marks what is read as UTC.</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
