using LernPlaner.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LernPlaner.Data
{
    // IdentityDbContext stellt alle Identity-Tabellen bereit (AspNetUsers, Roles, etc.)
    // Wir erben davon und fügen unsere eigenen Tabellen (DbSets) hinzu
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext(options)
    {
        // Jedes DbSet<T> = eine Tabelle in der Datenbank
        // Name des DbSets = Name der Tabelle (Courses, Topics, StudySessions)
        public DbSet<Course> Courses { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<StudySession> StudySessions { get; set; }
    }
}
