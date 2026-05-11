using System.Text.Json.Serialization;

namespace EdneSearch.Models;

public class AddressResponse
{
    [JsonPropertyName("cep")]
    public string Cep { get; init; } = "";

    [JsonPropertyName("tipo_logradouro")]
    public string TipoLogradouro { get; init; } = "";

    [JsonPropertyName("logradouro")]
    public string Logradouro { get; init; } = "";

    [JsonPropertyName("bairro")]
    public string Bairro { get; init; } = "";

    [JsonPropertyName("municipio")]
    public string Municipio { get; init; } = "";

    [JsonPropertyName("uf")]
    public string Uf { get; init; } = "";

    [JsonPropertyName("score")]
    public float Score { get; init; }
}
