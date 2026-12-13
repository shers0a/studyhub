using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFramework;
using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Controllers{

    public class StudyGroupsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudyGroupsController(ApplicationDbContext context)
        {
            _context = context;
        }

        //GET: /StudyGroups
        public async Task<IActionResult> Details(int id)
        {
            var group = await _context.StudyGroups
                .Include( g => g.Moderator )
                .Include( g => g.Memberships)
                    .ThenInclude( m => m.User)
                .FirstOrDefaultAsync( g => g.Id == Id );

            if( group == null)
            {
                return NotFound();
            }

            return View(group);
        }
    }
}