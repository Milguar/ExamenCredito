using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExamenCredito.Web.Data;
using ExamenCredito.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace ExamenCredito.Web.Controllers;

[Authorize]
public class SolicitudesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public SolicitudesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // INDEX (Admin - todas las solicitudes)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index(string estado, DateTime? fechaDesde, DateTime? fechaHasta, decimal? montoMin, decimal? montoMax)
    {
        var query = _context.Solicitudes
            .Include(s => s.Cliente)
            .AsQueryable();

        // Filtros
        if (!string.IsNullOrEmpty(estado))
            query = query.Where(s => s.Estado.ToString() == estado);

        if (fechaDesde.HasValue)
            query = query.Where(s => s.FechaSolicitud >= fechaDesde.Value);

        if (fechaHasta.HasValue)
            query = query.Where(s => s.FechaSolicitud <= fechaHasta.Value);

        if (montoMin.HasValue)
            query = query.Where(s => s.MontoSolicitado >= montoMin.Value);

        if (montoMax.HasValue)
            query = query.Where(s => s.MontoSolicitado <= montoMax.Value);

        var solicitudes = await query.OrderByDescending(s => s.FechaSolicitud).ToListAsync();
        
        // Pasar filtros para mantener en la vista
        ViewData["Estado"] = estado;
        ViewData["FechaDesde"] = fechaDesde?.ToString("yyyy-MM-dd");
        ViewData["FechaHasta"] = fechaHasta?.ToString("yyyy-MM-dd");
        ViewData["MontoMin"] = montoMin;
        ViewData["MontoMax"] = montoMax;
        
        return View(solicitudes);
    }

    // MIS SOLICITUDES (Usuario logueado)
    public async Task<IActionResult> MisSolicitudes(string estado, DateTime? fecha, decimal? montoMin, decimal? montoMax)
    {
        var user = await _userManager.GetUserAsync(User);

        var query = _context.Solicitudes
            .Include(s => s.Cliente)
            .Where(s => s.Cliente.UsuarioId == user.Id)
            .AsQueryable();

        if (!string.IsNullOrEmpty(estado))
            query = query.Where(s => s.Estado.ToString() == estado);

        if (fecha.HasValue)
            query = query.Where(s => s.FechaSolicitud.Date == fecha.Value.Date);

        if (montoMin.HasValue)
            query = query.Where(s => s.MontoSolicitado >= montoMin.Value);

        if (montoMax.HasValue)
            query = query.Where(s => s.MontoSolicitado <= montoMax.Value);

        var solicitudes = await query.OrderByDescending(s => s.FechaSolicitud).ToListAsync();
        
        ViewData["Estado"] = estado;
        ViewData["Fecha"] = fecha?.ToString("yyyy-MM-dd");
        ViewData["MontoMin"] = montoMin;
        ViewData["MontoMax"] = montoMax;
        
        return View(solicitudes);
    }

    // GET: Solicitudes/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var solicitud = await _context.Solicitudes
            .Include(s => s.Cliente)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (solicitud == null)
        {
            return NotFound();
        }

        // Verificar acceso
        var user = await _userManager.GetUserAsync(User);
        if (!User.IsInRole("Admin") && solicitud.Cliente.UsuarioId != user.Id)
        {
            return Forbid();
        }

        return View(solicitud);
    }

    // GET: Solicitudes/Create
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        
        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.UsuarioId == user.Id);

        if (cliente == null)
        {
            TempData["Error"] = "Debe completar su perfil de cliente primero.";
            return RedirectToAction("Create", "Clientes");
        }

        if (!cliente.Activo)
        {
            ModelState.AddModelError("", "Su cuenta no está activa.");
        }

        ViewBag.IngresosMensuales = cliente.IngresosMensuales;
        ViewBag.MontoMaximo = cliente.IngresosMensuales * 10;
        
        return View();
    }

    // POST: Solicitudes/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("MontoSolicitado")] SolicitudCredito solicitud)
    {
        var user = await _userManager.GetUserAsync(User);

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.UsuarioId == user.Id);

        if (cliente == null || !cliente.Activo)
        {
            ModelState.AddModelError("", "El cliente no está activo.");
            return View(solicitud);
        }

        // Verificar si ya tiene una solicitud pendiente
        bool existePendiente = await _context.Solicitudes
            .AnyAsync(s => s.ClienteId == cliente.Id && s.Estado == EstadoSolicitud.Pendiente);

        if (existePendiente)
        {
            ModelState.AddModelError("", "Ya tienes una solicitud pendiente.");
            return View(solicitud);
        }

        if (ModelState.IsValid)
        {
            if (solicitud.MontoSolicitado <= 0)
            {
                ModelState.AddModelError("MontoSolicitado", "El monto debe ser mayor a 0.");
                return View(solicitud);
            }

            if (solicitud.MontoSolicitado > cliente.IngresosMensuales * 10)
            {
                ModelState.AddModelError("MontoSolicitado", $"El monto excede el límite permitido ({cliente.IngresosMensuales * 10:C}).");
                return View(solicitud);
            }

            solicitud.ClienteId = cliente.Id;
            solicitud.FechaSolicitud = DateTime.Now;
            solicitud.Estado = EstadoSolicitud.Pendiente;

            _context.Solicitudes.Add(solicitud);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Solicitud creada correctamente.";
            return RedirectToAction(nameof(MisSolicitudes));
        }

        ViewBag.IngresosMensuales = cliente.IngresosMensuales;
        ViewBag.MontoMaximo = cliente.IngresosMensuales * 10;
        
        return View(solicitud);
    }

    // GET: Solicitudes/Edit/5 (Solo Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var solicitud = await _context.Solicitudes
            .Include(s => s.Cliente)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (solicitud == null)
        {
            return NotFound();
        }

        return View(solicitud);
    }

    // POST: Solicitudes/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Estado,MotivoRechazo")] SolicitudCredito solicitud)
    {
        if (id != solicitud.Id)
        {
            return NotFound();
        }

        var solicitudOriginal = await _context.Solicitudes.FindAsync(id);
        if (solicitudOriginal == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                solicitudOriginal.Estado = solicitud.Estado;
                solicitudOriginal.MotivoRechazo = solicitud.MotivoRechazo;
                
                await _context.SaveChangesAsync();
                TempData["Success"] = "Solicitud actualizada correctamente.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SolicitudExists(solicitud.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        var solicitudConCliente = await _context.Solicitudes
            .Include(s => s.Cliente)
            .FirstOrDefaultAsync(m => m.Id == id);
        
        return View(solicitudConCliente);
    }

    // GET: Solicitudes/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var solicitud = await _context.Solicitudes
            .Include(s => s.Cliente)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (solicitud == null)
        {
            return NotFound();
        }

        // Verificar acceso
        var user = await _userManager.GetUserAsync(User);
        if (!User.IsInRole("Admin") && solicitud.Cliente.UsuarioId != user.Id)
        {
            return Forbid();
        }

        return View(solicitud);
    }

    // POST: Solicitudes/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var solicitud = await _context.Solicitudes.FindAsync(id);
        if (solicitud != null)
        {
            // Solo permitir eliminar si está rechazada o si es admin
            if (solicitud.Estado == EstadoSolicitud.Pendiente && !User.IsInRole("Admin"))
            {
                TempData["Error"] = "No puede eliminar una solicitud pendiente.";
                return RedirectToAction(nameof(MisSolicitudes));
            }
            
            _context.Solicitudes.Remove(solicitud);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Solicitud eliminada correctamente.";
        }

        if (User.IsInRole("Admin"))
        {
            return RedirectToAction(nameof(Index));
        }
        
        return RedirectToAction(nameof(MisSolicitudes));
    }

    private bool SolicitudExists(int id)
    {
        return _context.Solicitudes.Any(e => e.Id == id);
    }
}