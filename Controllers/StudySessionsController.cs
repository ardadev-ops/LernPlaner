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

        // GET: StudySessions
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            // BESITZPRÜFUNG ÜBER 2 EBENEN (erweiterte Logik, 4 Punkte):
            // StudySession → Topic → Course → UserId
            // .Include().ThenInclude() lädt die verschachtelte Navigation:
            //   ss.Topic (erste Ebene) und ss.Topic.Course (zweite Ebene)
            var sessions = await _context.StudySessions
                .Include(ss => ss.Topic)
                    .ThenInclude(t => t.Course)
                .Where(ss => ss.Topic.Course.UserId == userId)
                .ToListAsync();

            return View(sessions);
        }

        // GET: StudySessions/Details/5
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

        // GET: StudySessions/Create
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            // GEFILTERTES DROPDOWN (erweiterte Logik, 3 Punkte):
            // Nur Topics aus AKTIVEN Kursen des Users anzeigen
            // Doppelte Bedingung: t.Course.UserId == userId (Ownership) UND t.Course.IsActive (Filter)
            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId && t.Course.IsActive)
                .ToListAsync();

            ViewBag.Topics = new SelectList(topics, "Id", "Title");
            return View();
        }

        // POST: StudySessions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Date,DurationMinutes,TopicId")] StudySession session)
        {
            var userId = _userManager.GetUserId(User);

            // SERVERSEITIGE FK-PRÜFUNG (erweiterte Logik, 3 Punkte):
            // Topic muss dem User gehören UND aus einem aktiven Kurs stammen
            // Selbst wenn jemand eine fremde TopicId postet → NotFound()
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

            // Bei Fehler Dropdown neu befüllen
            var topics = await _context.Topics
                .Include(t => t.Course)
                .Where(t => t.Course.UserId == userId && t.Course.IsActive)
                .ToListAsync();
            ViewBag.Topics = new SelectList(topics, "Id", "Title", session.TopicId);
            return View(session);
        }

        // GET: StudySessions/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Besitzprüfung über 2 Ebenen beim Laden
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

        // POST: StudySessions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Date,DurationMinutes,TopicId")] StudySession session)
        {
            if (id != session.Id) return NotFound();

            var userId = _userManager.GetUserId(User);

            // FK-Prüfung für das neu gepostete TopicId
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

        // GET: StudySessions/Delete/5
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

        // POST: StudySessions/Delete/5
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
