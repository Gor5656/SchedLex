using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.Models;

public class Courtroom
{
    public int Id { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 500)]
    public int Capacity { get; set; }

    public ICollection<Hearing> Hearings { get; set; } = new List<Hearing>();
    public ICollection<CourtroomAvailability> AvailabilityBlocks { get; set; } = new List<CourtroomAvailability>();
}
