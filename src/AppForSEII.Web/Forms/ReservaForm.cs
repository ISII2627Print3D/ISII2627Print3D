using System.ComponentModel.DataAnnotations;
using AppForSEII.Web.API;

namespace AppForSEII.Web.Forms;

public class ReservaForm
{
    [Required(ErrorMessage = "Introduce tu nombre.")]
    [StringLength(50)]
    public string NombreCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introduce tus apellidos.")]
    [StringLength(100)]
    public string ApellidosCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "Introduce la dirección de facturación.")]
    [StringLength(250)]
    public string DireccionFacturacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona un método de pago.")]
    [EnumDataType(typeof(MetodoPago))]
    public MetodoPago? MetodoPago { get; set; }
}