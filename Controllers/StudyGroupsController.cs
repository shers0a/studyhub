using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using proiect_dotnet.Services;

namespace proiect_dotnet.Controllers{

    public class StudyGroupsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly proiect_dotnet.Services.ContentFilter _filter;

        public StudyGroupsController(ApplicationDbContext context,
            UserManager <ApplicationUser> userManager, proiect_dotnet.Services.ContentFilter filter)
        {
            _context = context;
            _userManager = userManager;
            _filter = filter;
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
                .Include( g => g.Messages)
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

        // POST: /StudyGroups/Join/5 (send a join request to the moderator)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(int id)
        {
            var group = await _context.StudyGroups.FindAsync(id);
            if (group == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User)!;
            var requestSent = false;   // true when a (new) pending request must be announced to the moderator

            var membership = await _context.GroupMemberships
                .FirstOrDefaultAsync(m => m.GroupId == id && m.UserId == userId);

            if (membership == null)
            {
                _context.GroupMemberships.Add(new GroupMembership
                {
                    GroupId = id,
                    UserId = userId,
                    Status = MembershipStatus.PENDING
                });
                TempData["Message"] = "Your request was sent to the moderator.";
                requestSent = true;
            }
            else if (membership.Status == MembershipStatus.REJECTED)
            {
                // asking again after a rejection reuses the same row (the (GroupId, UserId) index is unique)
                membership.Status = MembershipStatus.PENDING;
                membership.RequestedAt = DateTime.UtcNow;
                TempData["Message"] = "Your request was sent again.";
                requestSent = true;
            }
            else
            {
                TempData["Message"] = membership.Status == MembershipStatus.PENDING
                    ? "You already have a pending request for this group."
                    : "You are already a member of this group.";
            }

            if (requestSent && group.ModeratorId != userId)
            {
                var me = await _userManager.GetUserAsync(User);
                _context.Notifications.Add(new Notification
                {
                    UserId = group.ModeratorId,
                    ActorId = userId,
                    Message = $"{me.ShownName()} wants to join your group “{group.Name}”.",
                    Url = Url.Action(nameof(Details), "StudyGroups", new { id })
                });
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /StudyGroups/AcceptRequest/12 (12 = the membership id, not the group id)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> AcceptRequest(int id) => ReviewRequest(id, MembershipStatus.ACCEPTED);

        // POST: /StudyGroups/RejectRequest/12
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> RejectRequest(int id) => ReviewRequest(id, MembershipStatus.REJECTED);

        // shared by Accept and Reject: only the group's moderator (or an admin) can answer a pending request
        private async Task<IActionResult> ReviewRequest(int membershipId, MembershipStatus newStatus)
        {
            var membership = await _context.GroupMemberships
                .Include(m => m.Group)
                .FirstOrDefaultAsync(m => m.Id == membershipId);

            if (membership == null || membership.Group == null)
            {
                return NotFound();
            }

            if (!CanManage(membership.Group))
            {
                return Forbid();
            }

            if (membership.Status == MembershipStatus.PENDING)
            {
                membership.Status = newStatus;

                // the user who asked is told the answer
                var me = await _userManager.GetUserAsync(User);
                var answer = newStatus == MembershipStatus.ACCEPTED ? "accepted" : "rejected";
                _context.Notifications.Add(new Notification
                {
                    UserId = membership.UserId,
                    ActorId = me?.Id,
                    Message = $"Your request to join “{membership.Group.Name}” was {answer}.",
                    Url = Url.Action(nameof(Details), "StudyGroups", new { id = membership.GroupId })
                });
                await _context.SaveChangesAsync();
                TempData["Message"] = newStatus == MembershipStatus.ACCEPTED ? "Request accepted." : "Request rejected.";
            }

            return RedirectToAction(nameof(Details), new { id = membership.GroupId });
        }

        // POST: /StudyGroups/Leave/5  (a member leaves the group, or withdraws a pending request)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Leave(int id)
        {
            var group = await _context.StudyGroups.FindAsync(id);
            if (group == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // the moderator can't leave: the group would have nobody to manage it (he can delete it instead)
            if (group.ModeratorId == userId)
            {
                TempData["Message"] = "You are the moderator of this group, so you can't leave it. You can delete the group instead.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var membership = await _context.GroupMemberships
                .FirstOrDefaultAsync(m => m.GroupId == id && m.UserId == userId
                                       && m.Status != MembershipStatus.REJECTED);
            if (membership != null)
            {
                // the row is deleted, so the user can ask to join again later; his messages stay in the chat
                TempData["Message"] = membership.Status == MembershipStatus.PENDING
                    ? "Your request was withdrawn."
                    : "You left the group.";
                _context.GroupMemberships.Remove(membership);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /StudyGroups/RemoveMember/12  (12 = the membership id; only the moderator or an admin)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMember(int id)
        {
            var membership = await _context.GroupMemberships
                .Include(m => m.Group)
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership == null || membership.Group == null) return NotFound();
            if (!CanManage(membership.Group)) return Forbid();

            if (membership.UserId == membership.Group.ModeratorId)
            {
                TempData["Message"] = "The moderator can't be removed from the group.";
            }
            else if (membership.Status == MembershipStatus.ACCEPTED)
            {
                _context.GroupMemberships.Remove(membership);
                await _context.SaveChangesAsync();
                TempData["Message"] = $"{membership.User?.DisplayName} was removed from the group.";
            }

            return RedirectToAction(nameof(Details), new { id = membership.GroupId });
        }

        // ---------- Group chat ----------

        // true if the current user is an ACCEPTED member of the group
        private async Task<bool> IsAcceptedMemberAsync(int groupId)
        {
            var userId = _userManager.GetUserId(User);
            return await _context.GroupMemberships.AnyAsync(m =>
                m.GroupId == groupId && m.UserId == userId && m.Status == MembershipStatus.ACCEPTED);
        }

        // same rules for a new and an edited message; returns the error, or null if the text is fine
        private string? CheckMessage(string? content)
        {
            if (string.IsNullOrEmpty(content)) return "Write something before sending your message.";
            if (content.Length > 2000) return "A message can have at most 2000 characters.";
            if (_filter.IsInappropriate(content)) return "Your message contains words that are not allowed on StudyHub.";
            return null;
        }

        // POST: /StudyGroups/SendMessage/5  (5 = the group id; only accepted members can write)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(int id, string? content)
        {
            if (!await _context.StudyGroups.AnyAsync(g => g.Id == id)) return NotFound();
            if (!await IsAcceptedMemberAsync(id)) return Forbid();

            content = content?.Trim();
            var error = CheckMessage(content);
            if (error != null)
            {
                TempData["ChatError"] = error;
                TempData["ChatDraft"] = content;   // the typed text stays in the box
            }
            else
            {
                _context.GroupMessages.Add(new GroupMessage
                {
                    GroupId = id,
                    UserId = _userManager.GetUserId(User),
                    Content = content!
                });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), null, new { id }, "chat");
        }

        // POST: /StudyGroups/EditMessage/12  (12 = the message id; only its author)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMessage(int id, string? content)
        {
            var message = await _context.GroupMessages.FirstOrDefaultAsync(m => m.Id == id);
            if (message == null) return NotFound();

            // checked on the server: hiding the button in the page is not enough
            if (message.UserId == null || message.UserId != _userManager.GetUserId(User)) return Forbid();
            if (!await IsAcceptedMemberAsync(message.GroupId)) return Forbid();   // left the group = can't edit any more

            content = content?.Trim();
            var error = CheckMessage(content);
            if (error != null)
            {
                TempData["ChatError"] = error;
            }
            else
            {
                message.Content = content!;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), null, new { id = message.GroupId }, "chat");
        }

        // POST: /StudyGroups/DeleteMessage/12  (its author, or an admin)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMessage(int id)
        {
            var message = await _context.GroupMessages.FirstOrDefaultAsync(m => m.Id == id);
            if (message == null) return NotFound();

            var isAuthor = message.UserId != null && message.UserId == _userManager.GetUserId(User);
            if (!isAuthor && !User.IsInRole(Roles.Admin)) return Forbid();

            _context.GroupMessages.Remove(message);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), null, new { id = message.GroupId }, "chat");
        }
    }
}
