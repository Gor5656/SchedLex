using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.Models;

public class CourtroomAvailability
{
    public int Id { get; set; }

    public int CourtroomId { get; set; }
    public Courtroom? Courtroom { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;
}
