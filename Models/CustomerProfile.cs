using System.ComponentModel.DataAnnotations;

namespace WmBankingPortal.Models;

public class CustomerProfile
{
    [Key]
    public string CustomerId { get; set; } = "";

    [Required, StringLength(80)]
    public string DisplayName { get; set; } = "";

    [Required, StringLength(80)]
    public string City { get; set; } = "";
}