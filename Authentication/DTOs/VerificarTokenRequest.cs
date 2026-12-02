namespace BrigadaDePoda.Api.Authentication.DTOs;

public record VerificarTokenRequest(string Documento, string Token, string IdSesion);
