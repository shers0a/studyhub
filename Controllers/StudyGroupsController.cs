using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace proiect_dotnet.Controllers{

    public class StudyGroupsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudyGroupsController(ApplicationDbContext context,
            UserManager <ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private bool CanManage (StudyGroup group)
        {
            return group.ModeratorId == _userManager.GetUserId(User) || User.IsInRole(Roles.Admin);
        }

        // GET: /StudyGroups
        public async Task<IActionResult> Index()
        {
            var groups = await _context.StudyGroups
                .Include(g => g.Moderator)
                .Include(g => g.Memberships)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync();

            return View(groups);
        }

        // GET: /StudyGroups/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var group = await _context.StudyGroups
                .Include( g => g.Moderator )
                .Include( g => g.Memberships)
                    .ThenInclude( m => m.User)
                .FirstOrDefaultAsync( g => g.Id == id );

            if( group == null)
            {
                return NotFound();
            }

            return View(group);
        }
        // GET: /StudyGroups/Create
        [Authorize]
        public IActionResult Create()
        {
            return View(new StudyGroupFormViewModel());
        }

        // POST: /StudyGroups/Create
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudyGroupFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model); // show the form again with errors and typed text
            }
        
            var userId = _userManager.GetUserId(User)!;

            var group = new StudyGroup
            {
                Name = model.Name,
                Description = model.Description,
                Subject = model.Subject,
                ModeratorId = userId,
                Memberships =
                {
                    new GroupMembership
                    {
                        UserId = userId,
                        Status = MembershipStatus.ACCEPTED
                    }
                }
            };

            _context.StudyGroups.Add(group);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new {id = group.Id});
        }

        // GET: /StudyGroups/Edit/5
        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var group = await _context.StudyGroups.FindAsync(id);
            if(group == null)
            {
                return NotFound();
            }

            if (!CanManage(group))
            {
                return Forbid();
            }

            ViewData["GroupId"] = group.Id;
            return View(new StudyGroupFormViewModel
            {
                Name = group.Name,
                Description = group.Description,
                Subject = group.Subject
            });
        }

        //POST: /StudyGroups/Edit/5

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, StudyGroupFormViewModel model)
        {
            var group = await _context.StudyGroups.FindAsync(id);
            if(group == null)
            {
                return NotFound();
            }

            if (!CanManage(group))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                ViewData["GroupId"] = id;
                return View(model);
            }

            group.Name = model.Name;
            group.Description = model.Description;
            group.Subject = model.Subject;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /StudyGroups/Delete/5 (confirmation page)
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            var group = await _context.StudyGroups
                .Include(g => g.Moderator)
                .Include(g => g.Memberships)
                .Include(g => g.Messages)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (group == null)
            {
                return NotFound();
            }

            if (!CanManage(group))
            {
                return Forbid();
            }

            return View(group);
        }

        // POST: /StudyGroups/Delete/5
        // the method is called DeleteConfirmed because Delete(int id) already exists (the GET),
        // but ActionName keeps the URL /StudyGroups/Delete/5
        [HttpPost, ActionName("Delete")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var group = await _context.StudyGroups.FindAsync(id);
            if (group == null)
            {
                return NotFound();
            }

            if (!CanManage(group))
            {
                return Forbid();
            }

            // memberships and messages are deleted with the group (cascade)
            _context.StudyGroups.Remove(group);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}