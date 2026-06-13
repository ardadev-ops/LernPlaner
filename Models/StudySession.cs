using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LernPlaner.Models
{
    public class StudySession
    {
        public Guid Id { get; set; }

        public DateTime Date { get; set; }

        // Dauer in Minuten — Name "DurationMinutes" laut Aufgabenstellung
        [Range(1, 480)]
        public int DurationMinutes { get; set; }

        // TopicId = Fremdschlüssel zum Topic
        // Kommt aus dem gefilterten Dropdown (nur Topics aus aktiven Kursen)
        public Guid TopicId { get; set; }

        // Navigation zum Topic: [ValidateNever] weil nicht aus dem Formular
        // Über .Include(ss => ss.Topic).ThenInclude(t => t.Course) laden
        // Für Besitzprüfung über 2 Ebenen: ss.Topic.Course.UserId == userId
        [ValidateNever]
        public Topic Topic { get; set; } = null!;
    }
}
