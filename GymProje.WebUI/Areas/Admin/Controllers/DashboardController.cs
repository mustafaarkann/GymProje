using GymProje.Data.Context;
using GymProje.Entity.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymProje.WebUI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. İSTATİSTİK KARTLARI (SAYILAR)
            ViewBag.GymCount = await _context.Gyms.CountAsync();
            ViewBag.TrainerCount = await _context.Trainers.CountAsync();
            ViewBag.ServiceCount = await _context.Services.CountAsync();

            // Bekleyen (Onaylanmamış) Randevular
            ViewBag.PendingAppointments = await _context.Appointments
                .Where(x => x.Status == AppointmentStatus.Pending)
                .CountAsync();

            // 2. SON 5 RANDEVU (Tablo için)
            // Üye ve Antrenör bilgilerini de (Include) dahil ediyoruz.
            var recentAppointments = await _context.Appointments
                .Include(a => a.AppUser)
                .Include(a => a.Trainer)
                .OrderByDescending(x => x.CreatedDate) // En yeniden eskiye
                .Take(5)
                .ToListAsync();

            return View(recentAppointments);
        }
    }
}