using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using BrigadaDePoda.Api.Seguridad.Proveedores;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>
/// Usuarios simulados del proveedor de autenticación fake: permiten cambiar de actor en
/// desarrollo para probar los flujos (colaborador, jefe y Comité).
/// Solo responde cuando el proveedor fake está activo.
/// </summary>
[ApiController]
[Route("api/auth/usuarios-fake")]
[AllowAnonymous]
public class UsuariosFakeController : ControllerBase
{
    private readonly OpcionesAutenticacionFake _opciones;

    public UsuariosFakeController(IOptions<OpcionesAutenticacionFake> opciones)
    {
        _opciones = opciones.Value;
    }

    /// <summary>Lista de usuarios simulados disponibles (vacía si el proveedor no es el fake).</summary>
    [HttpGet]
    public ActionResult<object> Listar()
    {
        if (_opciones.Usuarios.Count == 0)
        {
            return Ok(new { habilitado = false, usuarios = Array.Empty<object>() });
        }

        var usuarios = _opciones.Usuarios.Select(usuario => new
        {
            documento = usuario.Documento,
            nombre = usuario.Nombre,
            correo = usuario.Correo,
            cargo = usuario.Cargo,
            nivel = usuario.Nivel,
            area = usuario.Area,
            subarea = usuario.Subarea,
            rol = usuario.Rol,
            esMiembroComite = usuario.EsMiembroComite,
            esJefe = usuario.EsJefe,
            documentoJefe = usuario.DocumentoJefe,
            colaboradores = usuario.Colaboradores
        });

        return Ok(new { habilitado = true, usuarios });
    }
}
