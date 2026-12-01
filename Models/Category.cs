using System.ComponentModel.DataAnnotations;

namespace CampusCare.Models;

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
}
