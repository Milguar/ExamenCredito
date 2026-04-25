using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExamenCredito.Web.Data;
using ExamenCredito.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace ExamenCredito.Web.Controllers;

[Authorize]
public class ClientesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public ClientesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Clientes
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        
        // Si es admin, mostrar todos los clientes
        if (User.IsInRole("Admin"))
        {
            return View(await _context.Clientes.ToListAsync());
        }
        
        // Si es usuario normal, mostrar solo su cliente
        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.UsuarioId == user.Id);
        
        if (cliente == null)
        {
            return RedirectToAction(nameof(Create));
        }
        
        return View(new List<Cliente> { cliente });
    }

    // GET: Clientes/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(m => m.Id == id);
        
        if (cliente == null)
        {
            return NotFound();
        }

        // Verificar que el usuario tiene acceso
        var user = await _userManager.GetUserAsync(User);
        if (!User.IsInRole("Admin") && cliente.UsuarioId != user.Id)
        {
            return Forbid();
        }

        return View(cliente);
    }

    // GET: Clientes/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Clientes/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Nombres,Apellidos,Dni,IngresosMensuales")] Cliente cliente)
    {
        var user = await _userManager.GetUserAsync(User);
        
        // Verificar si ya existe un cliente para este usuario
        var clienteExistente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.UsuarioId == user.Id);
        
        if (clienteExistente != null)
        {
            ModelState.AddModelError("", "Ya tienes un perfil de cliente registrado.");
            return View(cliente);
        }

        // Verificar si el DNI ya existe
        var dniExistente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.Dni == cliente.Dni);
        
        if (dniExistente != null)
        {
            ModelState.AddModelError("Dni", "Este DNI ya está registrado.");
            return View(cliente);
        }

        if (ModelState.IsValid)
        {
            cliente.UsuarioId = user.Id;
            cliente.Activo = true;
            
            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Perfil de cliente creado correctamente.";
            return RedirectToAction(nameof(Index));
        }
        
        return View(cliente);
    }

    // GET: Clientes/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
        {
            return NotFound();
        }

        // Verificar acceso
        var user = await _userManager.GetUserAsync(User);
        if (!User.IsInRole("Admin") && cliente.UsuarioId != user.Id)
        {
            return Forbid();
        }

        return View(cliente);
    }

    // POST: Clientes/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Nombres,Apellidos,Dni,IngresosMensuales,Activo")] Cliente cliente)
    {
        if (id != cliente.Id)
        {
            return NotFound();
        }

        var clienteOriginal = await _context.Clientes.FindAsync(id);
        if (clienteOriginal == null)
        {
            return NotFound();
        }

        // Verificar acceso
        var user = await _userManager.GetUserAsync(User);
        if (!User.IsInRole("Admin") && clienteOriginal.UsuarioId != user.Id)
        {
            return Forbid();
        }

        // Verificar si el DNI ya existe en otro cliente
        var dniExistente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.Dni == cliente.Dni && c.Id != id);
        
        if (dniExistente != null)
        {
            ModelState.AddModelError("Dni", "Este DNI ya está registrado por otro cliente.");
            return View(cliente);
        }

        if (ModelState.IsValid)
        {
            try
            {
                clienteOriginal.Nombres = cliente.Nombres;
                clienteOriginal.Apellidos = cliente.Apellidos;
                clienteOriginal.Dni = cliente.Dni;
                clienteOriginal.IngresosMensuales = cliente.IngresosMensuales;
                
                if (User.IsInRole("Admin"))
                {
                    clienteOriginal.Activo = cliente.Activo;
                }
                
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cliente actualizado correctamente.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ClienteExists(cliente.Id))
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
        
        return View(cliente);
    }

    // GET: Clientes/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(m => m.Id == id);
        
        if (cliente == null)
        {
            return NotFound();
        }

        // Verificar acceso
        var user = await _userManager.GetUserAsync(User);
        if (!User.IsInRole("Admin") && cliente.UsuarioId != user.Id)
        {
            return Forbid();
        }

        return View(cliente);
    }

    // POST: Clientes/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente != null)
        {
            _context.Clientes.Remove(cliente);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Cliente eliminado correctamente.";
        }
        
        return RedirectToAction(nameof(Index));
    }

    private bool ClienteExists(int id)
    {
        return _context.Clientes.Any(e => e.Id == id);
    }
}