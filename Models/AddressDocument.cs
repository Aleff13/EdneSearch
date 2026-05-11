namespace EdneSearch.Models;

public class AddressDocument
{
    public string Cep { get; init; } = "";
    public string TipoLogradouro { get; init; } = "";
    public string Logradouro { get; init; } = "";
    public string Bairro { get; init; } = "";
    public string Municipio { get; init; } = "";
    public string Uf { get; init; } = "";
    // public string Ibge { get; init; } = "";
}
