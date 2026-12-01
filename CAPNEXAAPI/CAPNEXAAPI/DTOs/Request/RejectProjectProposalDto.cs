using System.ComponentModel.DataAnnotations;

namespace CAPNEXAAPI.DTOs.Request;

public sealed class RejectProjectProposalDto
{
    [Required]
    [StringLength(2000, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}
