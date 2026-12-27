namespace Kitten.Ast;

/// <summary>
/// Параметр функции с типом.
/// </summary>
public sealed record Parameter(string Name, SemanticType Type);