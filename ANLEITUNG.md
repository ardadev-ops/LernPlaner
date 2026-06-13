# ASP.NET MVC Prüfungsanleitung — Lern-Planer
## Schritt-für-Schritt von 0 bis Note 1

> **Ziel:** Du kannst diese Anleitung bei der Prüfung von oben nach unten durcharbeiten  
> und weißt an jeder Stelle **warum** du etwas tust.  
> Stack: ASP.NET Core MVC · Entity Framework Core · Identity · SQL Server LocalDB

---

## Inhaltsverzeichnis

1. [Projekt anlegen](#1-projekt-anlegen)
2. [Was wurde automatisch erstellt?](#2-was-wurde-automatisch-erstellt)
3. [Datenbank initialisieren (erster Start)](#3-datenbank-initialisieren)
4. [Modelle erstellen](#4-modelle-erstellen)
5. [ApplicationDbContext erweitern](#5-applicationdbcontext-erweitern)
6. [Migration erstellen und anwenden](#6-migration-erstellen-und-anwenden)
7. [CoursesController](#7-coursescontroller)
8. [TopicsController](#8-topicscontroller)
9. [StudySessionsController (erweiterte Logik)](#9-studysessionscontroller)
10. [Views erstellen](#10-views-erstellen)
11. [Navigation in _Layout.cshtml](#11-navigation-in-_layoutcshtml)
12. [Checkliste für die Prüfung](#12-checkliste)
13. [Häufige Fehler und Lösungen](#13-häufige-fehler)
14. [Konzepte kurz erklärt](#14-konzepte-kurz-erklärt)

---

## 1. Projekt anlegen

**In Visual Studio:**

1. `Create a new project` klicken
2. Vorlage: **ASP.NET Core Web App (Model-View-Controller)**
3. Projektname eingeben (z.B. `LernPlaner`)
4. Framework: **.NET 10** (oder aktuellste stabile Version)
5. Authentication type: **Individual Accounts**
6. `Create` klicken

> **Warum Individual Accounts?**  
> Das generiert automatisch das gesamte Login/Registrierung-System (Identity).  
> Ohne diese Option müsstest du das komplett selbst bauen.

---

## 2. Was wurde automatisch erstellt?

Nach dem Erstellen siehst du folgende wichtige Dateien:

```
Program.cs                          ← Startpunkt der App, Services registrieren
Data/ApplicationDbContext.cs        ← Verbindung zur Datenbank
Views/Shared/_LoginPartial.cshtml   ← Login/Logout-Buttons oben rechts
Data/Migrations/                    ← Automatisch generierte DB-Skripte
appsettings.json                    ← Verbindungsstring zur LocalDB
```

**`Program.cs`** — was ist darin wichtig?

```csharp
// Verbindungsstring aus appsettings.json lesen
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Entity Framework mit SQL Server konfigurieren
builder.Services.AddDbContext<ApplicationDbContext>(...);

// Identity (Login-System) registrieren
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    options.SignIn.RequireConfirmedAccount = false)  // false = kein E-Mail bestätigen nötig
    .AddEntityFrameworkStores<ApplicationDbContext>();
```

---

## 3. Datenbank initialisieren

**Im Package Manager Console** (Tools → NuGet Package Manager → Package Manager Console):

```powershell
Update-Database
```

**ODER im Terminal:**

```bash
dotnet ef database update
```

Damit werden die Identity-Tabellen erstellt (`AspNetUsers`, `AspNetRoles` usw.).

> **Wann brauche ich das?**  
> Jedes Mal wenn du Migrations angelegt hast. Ohne `Update-Database` existiert die Tabelle  
> nur im Code, nicht in der echten Datenbank.

---

## 4. Modelle erstellen

Modelle sind **C#-Klassen** die Datenbankzeilen repräsentieren.  
Jede Property = eine Spalte in der Tabelle.

### Schritt-für-Schritt:

1. Rechtsklick auf `Models/` → Add → Class
2. Namen eingeben (z.B. `Course.cs`)
3. Code einfügen (siehe unten)

---

### `Models/Course.cs` — das "Owner"-Modell

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LernPlaner.Models
{
    public class Course
    {
        // Guid = universell eindeutige ID (wie UUID)
        // Wird im Controller per Guid.NewGuid() gesetzt — NIE aus dem Formular!
        public Guid Id { get; set; }

        // [Required] = Pflichtfeld → Fehlermeldung wenn leer
        // [MaxLength(80)] = Datenbankfeld maximal 80 Zeichen + clientseitige Validierung
        [Required]
        [MaxLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Subject { get; set; } = string.Empty;

        public DateTime ExamDate { get; set; }

        public bool IsActive { get; set; }

        // ┌─────────────────────────────────────────────────┐
        // │  OWNER-PATTERN: Diese beiden gehören zusammen   │
        // └─────────────────────────────────────────────────┘

        // UserId = Fremdschlüssel zur AspNetUsers-Tabelle
        // EF Core erkennt automatisch: UserId + User-Navigation = zusammengehörig
        // Wird im Controller gesetzt: course.UserId = _userManager.GetUserId(User);
        public string UserId { get; set; } = string.Empty;

        // [ValidateNever] = MVC soll diese Property NICHT validieren
        // Warum? Sie kommt NICHT aus dem Formular → wäre sonst immer null → Fehler
        // Wird nur über .Include() geladen wenn die Navigation gebraucht wird
        [ValidateNever]
        public IdentityUser User { get; set; } = null!;

        // Navigation zu den Topics: auch [ValidateNever] (kommt nie aus Form)
        [ValidateNever]
        public ICollection<Topic> Topics { get; set; } = new List<Topic>();
    }
}
```

---

### `Models/Topic.cs` — Kind-Modell (gehört zu Course)

```csharp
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

        [Range(1, 5)]
        public int Difficulty { get; set; }

        // ┌─────────────────────────────────────────────────────────────┐
        // │  FK-PATTERN: CourseId + Course-Navigation gehören zusammen  │
        // └─────────────────────────────────────────────────────────────┘

        // CourseId = Fremdschlüssel → kommt aus dem Dropdown im Formular
        // WICHTIG: Ohne CourseId kann das Formular keinen Kurs übermitteln!
        // Das <select asp-for="CourseId"> sendet diesen Wert
        public Guid CourseId { get; set; }

        // [ValidateNever] weil Navigation nicht aus dem Formular kommt
        // Wird für Ownership-Prüfung gebraucht: t.Course.UserId == userId
        [ValidateNever]
        public Course Course { get; set; } = null!;

        [ValidateNever]
        public ICollection<StudySession> StudySessions { get; set; } = new List<StudySession>();
    }
}
```

---

### `Models/StudySession.cs` — Kind-Kind-Modell (gehört zu Topic)

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LernPlaner.Models
{
    public class StudySession
    {
        public Guid Id { get; set; }

        public DateTime Date { get; set; }

        // Achtung: Feldname ist "DurationMinutes" — nicht nur "Duration"!
        [Range(1, 480)]
        public int DurationMinutes { get; set; }

        // TopicId = Fremdschlüssel → kommt aus dem gefilterten Dropdown
        public Guid TopicId { get; set; }

        // Für Besitzprüfung über 2 Ebenen: ss.Topic.Course.UserId == userId
        [ValidateNever]
        public Topic Topic { get; set; } = null!;
    }
}
```

---

### Merkhilfe: Wann brauche ich was?

| Property-Typ | Woher kommt der Wert? | Annotation |
|---|---|---|
| `Guid Id` | Controller: `Guid.NewGuid()` | — |
| `string UserId` | Controller: `_userManager.GetUserId(User)` | — |
| `Guid CourseId` / `Guid TopicId` | Formular (Dropdown) | — |
| `IdentityUser User` | EF Navigation (Include) | `[ValidateNever]` |
| `Course Course` | EF Navigation (Include) | `[ValidateNever]` |
| `ICollection<...>` | EF Navigation (Include) | `[ValidateNever]` |

---

## 5. ApplicationDbContext erweitern

`Data/ApplicationDbContext.cs` öffnen und **DbSets hinzufügen**:

```csharp
using LernPlaner.Models;                        // ← Models importieren!
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LernPlaner.Data
{
    // IdentityDbContext = erbt alle Identity-Tabellen
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext(options)
    {
        // ↓ Diese 3 Zeilen hinzufügen ↓
        // Jedes DbSet<T> = eine Tabelle in der Datenbank
        public DbSet<Course> Courses { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<StudySession> StudySessions { get; set; }
    }
}
```

> **Warum DbSet?**  
> `_context.Courses` gibt dir Zugriff auf die Courses-Tabelle.  
> Ohne DbSet findest du die Tabelle nicht.

---

## 6. Migration erstellen und anwenden

Nach jeder Änderung an den Modellen:

```powershell
Add-Migration AddLernplanerModels
Update-Database
```

**Was passiert dabei?**
- `Add-Migration` → liest deine Modelle und erstellt ein SQL-Skript unter `Data/Migrations/`
- `Update-Database` → führt das Skript aus und erstellt/ändert die echten Tabellen

> **Tipp:** Beschreibender Name für die Migration (z.B. `AddCourseModel`, `AddTopicFk`)  
> damit du in 6 Monaten noch weißt was die Migration macht.

**Wenn du komplett neu beginnen willst (Entwicklung):**
```powershell
Drop-Database
Update-Database
```

---

## 7. CoursesController

Rechtsklick auf `Controllers/` → Add → Controller → **MVC Controller - Empty**  
Name: `CoursesController`

> **Wichtig:** Controller-Name = Ordnername der Views!  
> `CoursesController` → Views sucht in `Views/Courses/`

```csharp
using LernPlaner.Data;
using LernPlaner.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LernPlaner.Controllers
{
    [Authorize]  // ← Pflicht! Ohne das können nicht-eingeloggte User zugreifen
    public class CoursesController : Controller
    {
        // Dependency Injection: ASP.NET stellt diese Objekte automatisch bereit
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CoursesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ═══════════════════════════════════════════════════
        // INDEX — Listenansicht
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);  // eingeloggter User

            // .Where() = SQL WHERE → NUR eigene Kurse
            var courses = await _context.Courses
                .Where(c => c.UserId == userId)
                .ToListAsync();

            return View(courses);
        }

        // ═══════════════════════════════════════════════════
        // DETAILS — Einzelansicht (GET)
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            // IMMER: id UND userId prüfen → verhindert Zugriff auf fremde Daten
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course == null) return NotFound();
            return View(course);
        }

        // ═══════════════════════════════════════════════════
        // CREATE — Formular anzeigen (GET)
        // ═══════════════════════════════════════════════════
        public IActionResult Create()
        {
            return View();
        }

        // ═══════════════════════════════════════════════════
        // CREATE — Formular verarbeiten (POST)
        // ═══════════════════════════════════════════════════
        [HttpPost]
        [ValidateAntiForgeryToken]  // Schutz gegen CSRF-Angriffe
        // [Bind] = NUR diese Felder aus dem Formular akzeptieren (Sicherheit!)
        // Id und UserId fehlen absichtlich → werden unten manuell gesetzt
        public async Task<IActionResult> Create([Bind("Name,Subject,ExamDate,IsActive")] Course course)
        {
            var userId = _userManager.GetUserId(User)!;
            course.Id = Guid.NewGuid();      // ID selbst generieren
            course.UserId = userId;          // Besitzer setzen

            if (ModelState.IsValid)
            {
                _context.Add(course);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(course);  // Bei Fehler: Formular mit Fehlermeldungen erneut anzeigen
        }

        // ═══════════════════════════════════════════════════
        // EDIT — Formular anzeigen (GET)
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course == null) return NotFound();
            return View(course);
        }

        // ═══════════════════════════════════════════════════
        // EDIT — Formular verarbeiten (POST)
        // ═══════════════════════════════════════════════════
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name,Subject,ExamDate,IsActive")] Course course)
        {
            if (id != course.Id) return NotFound();  // URL-ID muss mit Formular-ID übereinstimmen
            var userId = _userManager.GetUserId(User)!;

            // SICHERHEITSCHECK: Gehört dieser Kurs dem User?
            // (jemand könnte eine fremde Id im hidden-Feld senden)
            var owned = await _context.Courses.AnyAsync(c => c.Id == course.Id && c.UserId == userId);
            if (!owned) return NotFound();

            course.UserId = userId;  // UserId wiederherstellen (war nicht im Formular)

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(course);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Courses.Any(e => e.Id == course.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(course);
        }

        // ═══════════════════════════════════════════════════
        // DELETE — Bestätigungsseite (GET)
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course == null) return NotFound();
            return View(course);
        }

        // ═══════════════════════════════════════════════════
        // DELETE — Tatsächlich löschen (POST)
        // ═══════════════════════════════════════════════════
        [HttpPost, ActionName("Delete")]  // Action heißt "Delete" aber Methode "DeleteConfirmed"
        [ValidateAntiForgeryToken]        // Verhindert Namenskonflikt mit GET Delete oben
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var userId = _userManager.GetUserId(User);

            // Beim Löschen nochmals Ownership prüfen!
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course != null)
            {
                _context.Courses.Remove(course);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
```

---

## 8. TopicsController

Für Topics ist die Ownership **eine Ebene tiefer**: Topic hat keinen eigenen `UserId`,  
stattdessen wird über den Kurs geprüft: `t.Course.UserId == userId`.

**Deshalb braucht jede Abfrage `.Include(t => t.Course)`!**

```csharp
using LernPlaner.Data;
using LernPlaner.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;   // ← für SelectList
using Microsoft.EntityFrameworkCore;

namespace LernPlaner.Controllers
{
    [Authorize]
    public class TopicsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public TopicsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            return View(await _context.Topics
                .Include(t => t.Course)             // Course laden damit Name angezeigt werden kann
                .Where(t => t.Course.UserId == userId)  // Ownership über Course
                .ToListAsync());
        }

        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var topic = await _context.Topics
                .Include(t => t.Course)
                .FirstOrDefaultAsync(t => t.Id == id && t.Course.UserId == userId);

            if (topic == null) return NotFound();
            return View(topic);
        }

        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            // Dropdown: nur eigene Kurse anzeigen
            var courses = await _context.Courses
                .Where(c => c.UserId == userId)
                .ToListAsync();

            // SelectList(liste, wertFeld, anzeigeFeld)
            // → das <select> bekommt als Value "Id" und zeigt "Name" an
            ViewBag.Courses = new SelectList(courses, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Difficulty,CourseId")] Topic topic)
        {
            var userId = _userManager.GetUserId(User);

            // ★ SERVERSEITIGE FK-PRÜFUNG ★
            // Gehört der gewählte Kurs wirklich dem User?
            // Ein Angreifer könnte eine fremde CourseId posten → das verhindert es!
            var ownsCourse = await _context.Courses
                .AnyAsync(c => c.Id == topic.CourseId && c.UserId == userId);
            if (!ownsCourse) return NotFound();

            if (ModelState.IsValid)
            {
                topic.Id = Guid.NewGuid();
                _context.Add(topic);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // ↓ Bei Fehler: Dropdown NEU befüllen! (ViewBag ist nach Post weg)
            var courses = await _context.Courses.Where(c => c.UserId == userId).ToListAsync();
            ViewBag.Courses = new SelectList(courses, "Id", "Name", topic.CourseId); // 4. Arg = vorauswählen
            return View(topic);
        }

        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var topic = await _context.Topics
                .Include(t => t.Course)
                .FirstOrDefaultAsync(t => t.Id == id && t.Course.UserId == userId);

            if (topic == null) return NotFound();

            var courses = await _context.Courses.Where(c => c.UserId == userId).ToListAsync();
            ViewBag.Courses = new SelectList(courses, "Id", "Name", topic.CourseId);
            return View(topic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Title,Difficulty,CourseId")] Topic topic)
        {
            if (id != topic.Id) return NotFound();
            var userId = _userManager.GetUserId(User);

            // Neuen (geposteten) Kurs prüfen
            var ownsCourse = await _context.Courses
                .AnyAsync(c => c.Id == topic.CourseId && c.UserId == userId);
            if (!ownsCourse) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(topic);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Topics.Any(e => e.Id == topic.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            var courses = await _context.Courses.Where(c => c.UserId == userId).ToListAsync();
            ViewBag.Courses = new SelectList(courses, "Id", "Name", topic.CourseId);
            return View(topic);
        }

        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var topic = await _context.Topics
                .Include(t => t.Course)
                .FirstOrDefaultAsync(t => t.Id == id && t.Course.UserId == userId);

            if (topic == null) return NotFound();
            return View(topic);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var userId = _userManager.GetUserId(User);

            var topic = await _context.Topics
                .Include(t => t.Course)
                .FirstOrDefaultAsync(t => t.Id == id && t.Course.UserId == userId);

            if (topic != null)
            {
                _context.Topics.Remove(topic);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
```

---

## 9. StudySessionsController

StudySessions ist der anspruchsvollste Controller (30 Punkte).  
Er hat **3 Besonderheiten** die Extrapunkte bringen:

| Besonderheit | Punkte | Was bedeutet das? |
|---|---|---|
| Gefiltertes Dropdown | 3 | Nur Topics aus **aktiven** Kursen anzeigen |
| Serverseitige FK-Prüfung | 3 | TopicId nach dem POST prüfen ob erlaubt |
| Ownership über 2 Ebenen | 4 | `ss.Topic.Course.UserId` statt direkt `UserId` |

```csharp
using LernPlaner.Data;
using LernPlaner.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LernPlaner.Controllers
{
    [Authorize]
    public class StudySessionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public StudySessionsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            // ★ BESITZPRÜFUNG ÜBER 2 EBENEN ★
            // StudySession hat kein UserId → über Topic → Course prüfen
            // .Include().ThenInclude() = verschachtelte Navigation laden
            var sessions = await _context.StudySessions
                .Include(ss => ss.Topic)
                    .ThenInclude(t => t.Course)  // ← zweite Ebene
                .Where(ss => ss.Topic.Course.UserId == userId)
                .ToListAsync();

            return View(sessions);
        }

        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var session = await _context.StudySessions
                .Include(ss => ss.Topic)
                    .ThenInclude(t => t.Course)
                .FirstOrDefaultAsync(ss => ss.Id == id && ss.Topic.Course.UserId == userId);

            if (session == null) return NotFound();
            return View(session);
        }

        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            // ★ GEFILTERTES DROPDOWN ★
            // Nur Topics aus AKTIVEN Kursen des Users anzeigen
            // Doppelte Bedingung: eigener Kurs (UserId) UND aktiv (IsActive)
            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId && t.Course.IsActive)
                .ToListAsync();

            ViewBag.Topics = new SelectList(topics, "Id", "Title");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        // [Bind] enthält "DurationMinutes" (nicht "Duration")!
        public async Task<IActionResult> Create([Bind("Date,DurationMinutes,TopicId")] StudySession session)
        {
            var userId = _userManager.GetUserId(User);

            // ★ SERVERSEITIGE FK-PRÜFUNG ★
            // Topic muss dem User gehören UND aus einem aktiven Kurs stammen
            // Ohne diese Prüfung: Angreifer postet fremde TopicId → Datenleck!
            var allowed = await _context.Topics
                .AnyAsync(t => t.Id == session.TopicId
                            && t.Course.UserId == userId
                            && t.Course.IsActive);
            if (!allowed) return NotFound();

            if (ModelState.IsValid)
            {
                session.Id = Guid.NewGuid();
                _context.Add(session);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId && t.Course.IsActive)
                .ToListAsync();
            ViewBag.Topics = new SelectList(topics, "Id", "Title", session.TopicId);
            return View(session);
        }

        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            // 2-Ebenen Ownership beim Laden der Session
            var session = await _context.StudySessions
                .Include(ss => ss.Topic)
                    .ThenInclude(t => t.Course)
                .FirstOrDefaultAsync(ss => ss.Id == id && ss.Topic.Course.UserId == userId);

            if (session == null) return NotFound();

            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId && t.Course.IsActive)
                .ToListAsync();
            ViewBag.Topics = new SelectList(topics, "Id", "Title", session.TopicId);
            return View(session);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Date,DurationMinutes,TopicId")] StudySession session)
        {
            if (id != session.Id) return NotFound();
            var userId = _userManager.GetUserId(User);

            var allowed = await _context.Topics
                .AnyAsync(t => t.Id == session.TopicId
                            && t.Course.UserId == userId
                            && t.Course.IsActive);
            if (!allowed) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(session);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.StudySessions.Any(e => e.Id == session.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId && t.Course.IsActive)
                .ToListAsync();
            ViewBag.Topics = new SelectList(topics, "Id", "Title", session.TopicId);
            return View(session);
        }

        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var session = await _context.StudySessions
                .Include(ss => ss.Topic)
                    .ThenInclude(t => t.Course)
                .FirstOrDefaultAsync(ss => ss.Id == id && ss.Topic.Course.UserId == userId);

            if (session == null) return NotFound();
            return View(session);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var userId = _userManager.GetUserId(User);

            var session = await _context.StudySessions
                .Include(ss => ss.Topic)
                    .ThenInclude(t => t.Course)
                .FirstOrDefaultAsync(ss => ss.Id == id && ss.Topic.Course.UserId == userId);

            if (session != null)
            {
                _context.StudySessions.Remove(session);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
```

---

## 10. Views erstellen

Views-Ordner: `Views/Courses/`, `Views/Topics/`, `Views/StudySessions/`

> **Wichtig:** Ordnername = Controller-Name ohne "Controller"  
> `CoursesController` → Ordner heißt `Courses/` (mit s!)

Für jeden Controller brauchst du **5 Views**:

| Datei | Aufgabe | Hat Formular? |
|---|---|---|
| `Index.cshtml` | Tabelle aller Einträge | Nein (nur Links) |
| `Create.cshtml` | Formular zum Anlegen | Ja |
| `Edit.cshtml` | Formular zum Bearbeiten | Ja (+ hidden Id) |
| `Details.cshtml` | Einzelansicht (readonly) | Nein |
| `Delete.cshtml` | Bestätigungsseite | Ja (nur Submit) |

---

### Grundstruktur jeder View

```cshtml
@model LernPlaner.Models.Course  ← Welches Modell diese View erhält

@{
    ViewData["Title"] = "Titel der Seite";  ← Erscheint im Browser-Tab
}

<h1>Überschrift</h1>

<!-- Hier kommt der Inhalt -->
```

---

### Index.cshtml — Tabelle mit Links

```cshtml
@model IEnumerable<LernPlaner.Models.Course>  ← Liste, nicht einzelnes Objekt!

@foreach (var item in Model)
{
    <tr>
        <td>@item.Name</td>
        <!-- asp-route-id übergibt die ID an den Controller -->
        <td>
            <a asp-action="Details" asp-route-id="@item.Id">Details</a>
            <a asp-action="Edit" asp-route-id="@item.Id">Bearbeiten</a>
            <a asp-action="Delete" asp-route-id="@item.Id">Löschen</a>
        </td>
    </tr>
}
```

---

### Create.cshtml — Formular ohne Id

```cshtml
@model LernPlaner.Models.Course

<form asp-action="Create">
    <div asp-validation-summary="ModelOnly" class="text-danger"></div>

    <div class="form-group mb-3">
        <label asp-for="Name">Name</label>
        <input asp-for="Name" class="form-control" />
        <span asp-validation-for="Name" class="text-danger"></span>
    </div>

    <!-- Bool-Felder: form-check statt form-group -->
    <div class="form-check mb-3">
        <input asp-for="IsActive" class="form-check-input" />
        <label asp-for="IsActive" class="form-check-label">Aktiv</label>
    </div>

    <button type="submit" class="btn btn-primary">Erstellen</button>
    <a asp-action="Index" class="btn btn-secondary">Abbrechen</a>
</form>

@section Scripts {
    @{await Html.RenderPartialAsync("_ValidationScriptsPartial");}
}
```

---

### Edit.cshtml — Formular MIT hidden Id

```cshtml
<form asp-action="Edit">
    <!-- Id MUSS mit! Sonst weiß der Controller nicht welchen Datensatz er ändert -->
    <input type="hidden" asp-for="Id" />

    <!-- ... restliche Felder ... -->
</form>
```

---

### Dropdown für Fremdschlüssel (Topics und StudySessions)

Statt einem normalen `<input>` verwendest du ein `<select>`:

```cshtml
<!-- In Topics/Create.cshtml — Kurs auswählen -->
<div class="form-group mb-3">
    <label asp-for="CourseId">Kurs</label>
    <!-- asp-items="ViewBag.Courses" = befüllt mit der SelectList aus dem Controller -->
    <select asp-for="CourseId" asp-items="ViewBag.Courses" class="form-control">
        <option value="">-- Kurs wählen --</option>
    </select>
    <span asp-validation-for="CourseId" class="text-danger"></span>
</div>
```

```cshtml
<!-- In StudySessions/Create.cshtml — Topic auswählen (gefiltert!) -->
<div class="form-group mb-3">
    <label asp-for="TopicId">Thema</label>
    <select asp-for="TopicId" asp-items="ViewBag.Topics" class="form-control">
        <option value="">-- Thema wählen (nur aktive Kurse) --</option>
    </select>
    <span asp-validation-for="TopicId" class="text-danger"></span>
</div>
```

---

### Delete.cshtml — Bestätigung mit POST-Formular

```cshtml
@model LernPlaner.Models.Course

<h1>Sicher löschen?</h1>
<p>@Model.Name</p>

<!-- Löschen MUSS POST sein (GET ist unsicher!) -->
<form asp-action="Delete">
    <input type="hidden" asp-for="Id" />
    <button type="submit" class="btn btn-danger">Ja, löschen</button>
    <a asp-action="Index" class="btn btn-secondary">Abbrechen</a>
</form>
```

---

## 11. Navigation in _Layout.cshtml

`Views/Shared/_Layout.cshtml` öffnen und im `<ul class="navbar-nav">`:

```cshtml
<ul class="navbar-nav flex-grow-1">
    <li class="nav-item">
        <a class="nav-link text-dark" asp-controller="Home" asp-action="Index">Home</a>
    </li>

    <!-- Nur für eingeloggte User anzeigen -->
    @if (User.Identity?.IsAuthenticated == true)
    {
        <li class="nav-item">
            <a class="nav-link text-dark" asp-controller="Courses" asp-action="Index">Kurse</a>
        </li>
        <li class="nav-item">
            <a class="nav-link text-dark" asp-controller="Topics" asp-action="Index">Themen</a>
        </li>
        <li class="nav-item">
            <a class="nav-link text-dark" asp-controller="StudySessions" asp-action="Index">Lerneinheiten</a>
        </li>
    }
</ul>
```

> **Merke:** `asp-controller="Courses"` → URL wird `/Courses/Index`  
> Controller-Name ohne "Controller" in den Tag-Helpers!

---

## 12. Checkliste

Gehe vor der Abgabe jeden Punkt durch:

### Modelle
- [ ] `Course.cs` hat `UserId` + `[ValidateNever] IdentityUser User`
- [ ] `Topic.cs` hat `CourseId` + `[ValidateNever] Course Course`
- [ ] `StudySession.cs` hat `TopicId` + `[ValidateNever] Topic Topic`
- [ ] Alle Navigations-Collections haben `[ValidateNever]`
- [ ] `DurationMinutes` (nicht `Duration`)

### DbContext & Migration
- [ ] `ApplicationDbContext` hat alle 3 DbSets
- [ ] Migration wurde erstellt und `Update-Database` wurde ausgeführt

### Controllers
- [ ] `[Authorize]` auf allen 3 Controllern
- [ ] Jede Index-Abfrage filtert nach `userId`
- [ ] Jede Details/Edit/Delete-Abfrage prüft `userId`
- [ ] Create-POST: `Id = Guid.NewGuid()` und `UserId = userId` gesetzt
- [ ] Edit-POST: Ownership mit `AnyAsync` geprüft

### Topics-spezifisch
- [ ] `ViewBag.Courses` in Create GET und Edit GET befüllt
- [ ] Create POST: FK-Prüfung ob Kurs dem User gehört
- [ ] Edit POST: FK-Prüfung ob neuer Kurs dem User gehört
- [ ] Bei Fehler: `ViewBag.Courses` im POST neu befüllt

### StudySessions-spezifisch (Extrapunkte!)
- [ ] Dropdown zeigt nur Topics aus **aktiven** Kursen (`t.Course.IsActive`)
- [ ] Create/Edit POST: FK-Prüfung mit `UserId && IsActive`
- [ ] Index/Details/Delete nutzen `.ThenInclude(t => t.Course)` und `ss.Topic.Course.UserId`

### Views
- [ ] 5 Views pro Controller (Index, Create, Edit, Details, Delete)
- [ ] Ordner-Namen stimmen mit Controller-Namen überein (Plural!)
- [ ] Edit-Views haben `<input type="hidden" asp-for="Id" />`
- [ ] Delete-Views verwenden `<form asp-action="Delete">` (POST!)
- [ ] Dropdown-Views verwenden `<select asp-for="..." asp-items="ViewBag....">`
- [ ] `@section Scripts` mit `_ValidationScriptsPartial` in Create/Edit

### Navigation
- [ ] Links in `_Layout.cshtml` eingebaut
- [ ] Links nur für eingeloggte User sichtbar

---

## 13. Häufige Fehler

| Fehlermeldung / Symptom | Ursache | Lösung |
|---|---|---|
| Seite nicht gefunden (404) | View-Ordner falsch benannt | `CoursesController` → Ordner `Courses/` (nicht `Course/`) |
| `NullReferenceException` in Index | `.Include()` vergessen | `_context.Topics.Include(t => t.Course).Where(...)` |
| Dropdown ist leer | `ViewBag.Topics` nicht befüllt oder falscher Name | Controller: `ViewBag.Topics = new SelectList(...)`, View: `asp-items="ViewBag.Topics"` |
| Fremde Daten sichtbar | `userId`-Filter fehlt in `Where()` | `.Where(c => c.UserId == userId)` hinzufügen |
| Login schlägt fehl (E-Mail Bestätigung) | `RequireConfirmedAccount = true` | In `Program.cs` auf `false` setzen |
| `ModelState.IsValid` immer false | Pflichtfeld nicht gesetzt | `course.UserId = userId` VOR der `if (ModelState.IsValid)` Prüfung setzen |
| Edit speichert ohne Fehler aber Daten bleiben gleich | `course.UserId` fehlt → EF kann nicht tracken | `course.UserId = userId` in Edit-POST setzen |
| Concurrency Exception | Zwei User bearbeiten gleichzeitig | `try/catch DbUpdateConcurrencyException` ist korrekt |
| Migration Fehler: "table already exists" | Datenbank und Migrations out of sync | `Drop-Database` dann `Update-Database` |

---

## 14. Konzepte kurz erklärt

### Was ist `[Authorize]`?
Ein Attribut das verhindert dass nicht-eingeloggte User den Controller aufrufen.  
Ohne `[Authorize]`: Jeder kann `/Courses` aufrufen und Fehler passiert weil `User` null ist.

### Was ist Dependency Injection?
```csharp
public CoursesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
```
ASP.NET erstellt automatisch den Context und den UserManager und übergibt sie hier.  
Du musst `new ApplicationDbContext()` NIE selbst schreiben.

### Was ist `[Bind("Name,Subject")]`?
Schutzmechanismus: Nur die aufgelisteten Felder werden aus dem Formular übernommen.  
`Id` und `UserId` fehlen → ein Angreifer kann diese Werte nicht im Formular manipulieren.

### Was ist `[ValidateNever]`?
Verhindert dass MVC die Navigation-Properties validiert.  
Ohne: MVC meckert "Course is required" obwohl wir es per Include laden.

### Was ist `Include()` / `ThenInclude()`?
```csharp
_context.Topics.Include(t => t.Course)               // 1 Ebene tiefer
_context.StudySessions.Include(ss => ss.Topic)
    .ThenInclude(t => t.Course)                       // 2 Ebenen tiefer
```
Ohne Include: `topic.Course` ist `null` → `NullReferenceException` in der View.

### Was ist `SelectList()`?
```csharp
ViewBag.Courses = new SelectList(courses, "Id", "Name");
//                                        ↑         ↑
//                                   Wert-Feld  Anzeige-Text
```
Befüllt das `<select>`-Dropdown in der View.  
Viertes Argument (optional): bereits ausgewählter Wert für Edit-Forms.

### Ownership-Muster im Überblick

```
Course → UserId == userId          (direkt: c.UserId == userId)
Topic  → Course.UserId == userId   (eine Ebene: .Include(t=>t.Course) + t.Course.UserId)
StudySession → Topic.Course.UserId (zwei Ebenen: .Include().ThenInclude() + ss.Topic.Course.UserId)
```

### GET vs POST

| GET | POST |
|---|---|
| Daten NUR lesen/anzeigen | Daten ändern (Create, Edit, Delete) |
| URL in der Adressleiste sichtbar | Daten im HTTP-Body (nicht sichtbar) |
| Kann gebookmarked/geteilt werden | Kann NICHT gebookmarked werden |
| Für Index, Details, Create(Form anzeigen) | Für Create(speichern), Edit(speichern), Delete(ausführen) |

---

*Letzte Aktualisierung: Juni 2026*
