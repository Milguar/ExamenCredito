using System.ComponentModel.DataAnnotations;

namespace ExamenCredito.Web.Models;

public class Cliente
{
    public int Id { get; set; }
    
    public string UsuarioId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los nombres son obligatorios")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    public string Nombres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    public string Apellidos { get; set; } = string.Empty;

    [Required(ErrorMessage = "El DNI es obligatorio")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "El DNI debe tener exactamente 8 dígitos")]
    [RegularExpression(@"^\d{8}$", ErrorMessage = "El DNI debe contener solo 8 dígitos")]
    public string Dni { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los ingresos mensuales son obligatorios")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Los ingresos deben ser mayores a 0")]
    public decimal IngresosMensuales { get; set; }

    public bool Activo { get; set; } = true;

    public List<SolicitudCredito> Solicitudes { get; set; } = new();
}