using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs;

public record ColumnDto(Guid Id, Guid BoardId, string Name, int Order);

public record CreateColumnRequest([Required, MaxLength(100)] string Name);

public record UpdateColumnRequest([Required, MaxLength(100)] string Name);

public record ReorderColumnsRequest([Required] List<Guid> ColumnIds);
