namespace Mehia.Domain.Exceptions;

/// <summary>Regla de negocio violada (entrada inválida o estado incompatible). Se traduce a HTTP 400.</summary>
public sealed class BusinessRuleException(string message) : DomainException(message);
