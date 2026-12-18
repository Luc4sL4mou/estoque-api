using System.ComponentModel.DataAnnotations;

namespace Estoque.Api.Contratos;

// Desde julho de 2026 o CNPJ pode ter letras nas 12 primeiras posições.
// shortcut: valida só o formato; conferir os dígitos verificadores se o cadastro for usado de verdade.
public record FornecedorEntrada(
    [Required, StringLength(100)] string Nome,
    [Required, RegularExpression("^[A-Z0-9]{12}[0-9]{2}$", ErrorMessage = "Informe os 14 caracteres do CNPJ, sem pontuação.")]
    string Cnpj);

public record FornecedorSaida(int Id, string Nome, string Cnpj);
