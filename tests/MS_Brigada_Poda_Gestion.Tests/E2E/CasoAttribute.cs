namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>
/// Una prueba e2e de <c>docs/casos_de_prueba_e2e.md</c>. El nombre visible empieza por el identificador del caso
/// (p. ej. <c>CP-DEC-03</c>), así que se puede correr uno solo con
/// <c>dotnet test --filter "DisplayName~CP-DEC-03"</c> o todos con <c>--filter "FullyQualifiedName~.E2E."</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CasoAttribute : FactAttribute
{
    public CasoAttribute(string id, string titulo)
    {
        DisplayName = $"{id} · {titulo}";
    }
}

/// <summary>Igual que <see cref="CasoAttribute"/> para un caso que se repite con varios datos (<c>MemberData</c>).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CasoTeoriaAttribute : TheoryAttribute
{
    public CasoTeoriaAttribute(string id, string titulo)
    {
        DisplayName = $"{id} · {titulo}";
    }
}
