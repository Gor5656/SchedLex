using System.ComponentModel.DataAnnotations;
using SchedLex_Test.Models;

namespace SchedLex_Test.DTOs.Participants;

public class ParticipantCreateUpdateDto
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public ParticipantRole Role { get; set; }
}

public class ParticipantDto : ParticipantCreateUpdateDto
{
    public int Id { get; set; }
}
