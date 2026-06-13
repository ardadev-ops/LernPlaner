using LernPlaner.Data;
using LernPlaner.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LernPlaner.Controllers
{
    // [Authorize] = NUR eingeloggte User dürfen diesen Controller verwenden
    // Nicht eingeloggte werden zur Login-Seite weitergeleitet
    [Authorize]
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        // Dependency Injection: ASP.NET stellt Context und UserManager automatisch bereit
        public CoursesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Courses
        public async Task<IActionResult> Index()
        {
            // GetUserId liest die UserId aus dem eingeloggten User (aus dem Cookie)
            var userId = _userManager.GetUserId(User);

            // .Where(c => c.UserId == userId) = Datenisolierung: nur eigene Kurse
            var courses = await _context.Courses
                .Where(c => c.UserId == userId)
                .ToListAsync();

            return View(courses);
        }

        // GET: Courses/Details/5
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Gleichzeitig nach ID UND UserId filtern: verhindert Zugriff auf fremde Datensätze
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course == null) return NotFound();
            return View(course);
        }

        // GET: Courses/Create — zeigt leeres Formular
        public IActionResult Create()
        {
            return View();
        }

        // POST: Courses/Create — verarbeitet abgeschicktes Formular
        [HttpPost]
        // [ValidateAntiForgeryToken] schützt vor CSRF-Angriffen (Cross-Site Request Forgery)
        [ValidateAntiForgeryToken]
        // [Bind(...)] = nur DIESE Felder aus dem Formular übernehmen
        // Schutzmechanismus: verhindert dass ein Angreifer UserId oder Id aus dem Formular setzt
        public async Task<IActionResult> Create([Bind("Name,Subject,ExamDate,IsActive")] Course course)
        {
            var userId = _userManager.GetUserId(User)!;

            // Id und UserId MANUELL setzen — kommen nie aus dem Formular
            course.Id = Guid.NewGuid();
            course.UserId = userId;

            if (ModelState.IsValid)
            {
                _context.Add(course);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            // Bei Validierungsfehler: Formular erneut anzeigen (mit Fehlermeldungen)
            return View(course);
        }

        // GET: Courses/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Ownership-Check beim Laden: nur eigener Kurs kann bearbeitet werden
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course == null) return NotFound();
            return View(course);
        }

        // POST: Courses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name,Subject,ExamDate,IsActive")] Course course)
        {
            // Sicherheitscheck: ID aus der URL muss mit ID aus dem Formular übereinstimmen
            if (id != course.Id) return NotFound();

            var userId = _userManager.GetUserId(User)!;

            // Serverseitige Ownership-Prüfung: Gehört dieser Kurs wirklich dem eingeloggten User?
            // AnyAsync gibt true/false zurück — schneller als FirstOrDefault
            var owned = await _context.Courses
                .AnyAsync(c => c.Id == course.Id && c.UserId == userId);
            if (!owned) return NotFound();

            // UserId manuell wiederherstellen (war nicht im Formular)
            course.UserId = userId;

            if (ModelState.IsValid)
            {
                try
                {
                    // Update() markiert ALLE Properties als geändert
                    _context.Update(course);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Tritt auf wenn zwei User gleichzeitig denselben Datensatz bearbeiten
                    if (!_context.Courses.Any(e => e.Id == course.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(course);
        }

        // GET: Courses/Delete/5 — zeigt Bestätigungsseite
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (course == null) return NotFound();
            return View(course);
        }

        // POST: Courses/Delete/5 — führt tatsächliches Löschen durch
        // [HttpPost, ActionName("Delete")]: Methode heißt anders als Action (damit kein Konflikt mit GET Delete)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var userId = _userManager.GetUserId(User);

            // Nochmals Ownership prüfen beim Löschen (nicht nur beim Anzeigen!)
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
