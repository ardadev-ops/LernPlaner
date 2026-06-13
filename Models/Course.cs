using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LernPlaner.Models
{
    public class Course
    {
        // Guid als PK: wird im Controller per Guid.NewGuid() gesetzt, nie aus dem Formular
        public Guid Id { get; set; }

        // [Required] = Pflichtfeld, erzeugt Validierungsfehler wenn leer
        // [MaxLength] = begrenzt Länge in der Datenbank UND im Formular
        [Required]
        [MaxLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Subject { get; set; } = string.Empty;

        public DateTime ExamDate { get; set; }

        public bool IsActive { get; set; }

        // UserId = FK-Spalte in der DB, speichert die ID des eingeloggten Users
        // Wird im Controller gesetzt (nicht aus dem Formular)
        // EF Core verknüpft UserId automatisch mit der User-Navigation (Convention: NavName + "Id")
        public string UserId { get; set; } = string.Empty;

        // [ValidateNever] = MVC soll diese Navigations-Property NICHT validieren
        // Sie kommt nicht aus dem Formular und wäre sonst immer null → Validierungsfehler
        [ValidateNever]
        public IdentityUser User { get; set; } = null!;

        // Navigation zu den Topics dieses Kurses — auch [ValidateNever], kommt nicht aus Form
        [ValidateNever]
        public ICollection<Topic> Topics { get; set; } = new List<Topic>();
    }
}
