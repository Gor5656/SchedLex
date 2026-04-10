using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.DTOs.Courtrooms;

public class CourtroomCreateUpdateDto
{
    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 500)]
    public int Capacity { get; set; }
}

public class CourtroomDto : CourtroomCreateUpdateDto
{
    public int Id { get; set; }
}
