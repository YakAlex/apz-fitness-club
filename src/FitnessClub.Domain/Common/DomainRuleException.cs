namespace FitnessClub.Domain.Common;

// Порушення бізнес-правила предметної області (WebApi повертає 400)
public sealed class DomainRuleException(string message) : Exception(message);
