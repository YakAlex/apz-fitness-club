using FitnessClub.Application.Common;
using FitnessClub.Domain.Common;

namespace FitnessClub.WebApi.Errors;


// Порушення бізнес-правила -> 400
public sealed class DomainRuleExceptionHandler() : ErrorResponseHandler<DomainRuleException>(StatusCodes.Status400BadRequest);

// Об'єкт не знайдено -> 404
public sealed class NotFoundExceptionHandler() : ErrorResponseHandler<NotFoundException>(StatusCodes.Status404NotFound);

// Конфлікт (дубль пошти, одночасна зміна) -> 409
public sealed class ConflictExceptionHandler() : ErrorResponseHandler<ConflictException>(StatusCodes.Status409Conflict);
