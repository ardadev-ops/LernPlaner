using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LernPlaner.Models
{
    public class Topic
    {
        public Guid Id { get; set; }

        [Required]
        [MaxLength(80)]
        public string Title { get; set; } = string.Empty;

        // Schwierigkeit 1–5
        [Range(1, 5)]
        public int Difficulty { get; set; }

        // CourseId = Fremdschlüssel zum Kurs
        // Kommt aus dem Dropdown-Formular (asp-for="CourseId")
        // WICHTIG: ohne diese Property kann das Formular keinen Kurs übermitteln
        public Guid CourseId { get; set; }

        // Navigation zum Eltern-Kurs: [ValidateNever] weil nie aus dem Formular
        // Wird über .Include(t => t.Course) geladen
        // Gebraucht für Ownership-Prüfung: t.Course.UserId == userId
        [ValidateNever]
        public Course Course { get; set; } = null!;

        // Navigation zu den StudySessions dieses Topics
        [ValidateNever]
        public ICollection<StudySession> StudySessions { get; set; } = new List<StudySession>();
    }
}
