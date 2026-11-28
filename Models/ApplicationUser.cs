using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ClimateMonitoringSystem.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
