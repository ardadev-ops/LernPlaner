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
    public class TopicsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public TopicsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Topics
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            // .Include(t => t.Course) = Course-Navigationsproperty laden
            // Nur so kann die View t.Course.Name anzeigen
            // Ownership-Prüfung EINE EBENE HOCH: Topic hat keinen eigenen UserId,
            // also prüfen wir: Topic → Course → UserId
            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId)
                .ToListAsync();

            return View(topics);
        }

        // GET: Topics/Details/5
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

        // GET: Topics/Create
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            // Nur eigene Kurse im Dropdown anzeigen
            var courses = await _context.Courses
                .Where(c => c.UserId == userId)
                .ToListAsync();

            // SelectList(liste, wert-feld, anzeige-feld)
            // "Id" wird als Value, "Name" als Anzeige-Text verwendet
            ViewBag.Courses = new SelectList(courses, "Id", "Name");
            return View();
        }

        // POST: Topics/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Difficulty,CourseId")] Topic topic)
        {
            var userId = _userManager.GetUserId(User);

            // SERVERSEITIGE FK-PRÜFUNG: Gehört der gewählte Kurs wirklich dem User?
            // Ein Angreifer könnte eine fremde CourseId in das Formular schreiben!
            // Diese Prüfung verhindert das — immer BEIDE Bedingungen prüfen!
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

            // Bei Fehler: Dropdown neu befüllen (ViewBag wird bei jedem Request neu gebraucht!)
            var courses = await _context.Courses.Where(c => c.UserId == userId).ToListAsync();
            // Drittes Argument = bereits ausgewählter Wert (wird wieder vorausgewählt)
            ViewBag.Courses = new SelectList(courses, "Id", "Name", topic.CourseId);
            return View(topic);
        }

        // GET: Topics/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Include nötig für Ownership-Prüfung (t.Course.UserId)
            var topic = await _context.Topics
                .Include(t => t.Course)
                .FirstOrDefaultAsync(t => t.Id == id && t.Course.UserId == userId);

            if (topic == null) return NotFound();

            var courses = await _context.Courses.Where(c => c.UserId == userId).ToListAsync();
            // topic.CourseId als drittes Argument = aktuell ausgewählter Kurs im Dropdown
            ViewBag.Courses = new SelectList(courses, "Id", "Name", topic.CourseId);
            return View(topic);
        }

        // POST: Topics/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Title,Difficulty,CourseId")] Topic topic)
        {
            if (id != topic.Id) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Prüfen ob der NEU GEWÄHLTE Kurs dem User gehört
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

        // GET: Topics/Delete/5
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

        // POST: Topics/Delete/5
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
