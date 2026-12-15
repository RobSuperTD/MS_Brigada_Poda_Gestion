using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BrigadaDePoda.Api.Seguridad;
using FluentAssertions;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Seguridad;

public class ClaimsUsuarioTests
{
    /// <summary>Forma del token de SuperIdentity: <c>"permisos":[890,924]</c> (ids numéricos) y <c>"rol":"Colaborador"</c>.</summary>
    private static ClaimsPrincipal ComoLoEntregaJwtBearer()
    {
        var token = new JwtSecurityToken(
            issuer: "superidentity",
            audience: "BRIGADA PODA",
            claims: new[]
            {
                new Claim("sub", "1000000999"),
                new Claim("rol", "Colaborador"),
                new Claim("permisos", "890", ClaimValueTypes.Integer32),
                new Claim("permisos", "924", ClaimValueTypes.Integer32)
            },
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(new byte[32]), SecurityAlgorithms.HmacSha256));

        var texto = new JwtSecurityTokenHandler().WriteToken(token);
        // JwtBearer expone cada elemento de un arreglo JSON como un claim propio.
        var leido = new JwtSecurityTokenHandler().ReadJwtToken(texto);
        return new ClaimsPrincipal(new ClaimsIdentity(leido.Claims, "test", "sub", "rol"));
    }

    [Fact]
    public void LosPermisosEnArregloJson_SeLeenUnoPorClaim()
    {
        var usuario = ComoLoEntregaJwtBearer();

        ClaimsUsuario.Permisos(usuario).Should().BeEquivalentTo("890", "924");
        ClaimsUsuario.Roles(usuario).Should().Equal("Colaborador");
    }

    [Fact]
    public void ElRolConEspacios_NoSePartePorEspacios_PeroSiPorComa()
    {
        var usuario = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("rol", "Miembro de brigada,Colaborador") }, "test"));

        ClaimsUsuario.Roles(usuario).Should().Equal("Miembro de brigada", "Colaborador");
    }

    [Theory]
    [InlineData("890,924")]
    [InlineData("890;924")]
    [InlineData("890 924")]
    public void LosPermisosEnUnSoloClaim_SeSeparan(string valor)
    {
        var usuario = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("permisos", valor) }, "test"));

        ClaimsUsuario.Permisos(usuario).Should().BeEquivalentTo("890", "924");
    }
}
