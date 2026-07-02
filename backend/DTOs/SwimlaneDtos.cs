using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs;

public record SwimlaneDto(Guid Id, Guid BoardId, string Name, int Order);

public record CreateSwimlaneRequest([Required, MaxLength(100)] string Name);

public record UpdateSwimlaneRequest([Required, MaxLength(100)] string Name);

public record ReorderSwimlanesRequest([Required] List<Guid> SwimlaneIds);
