namespace FitnessClub.Application.Common;

// Об'єкт не знайдено (404)
public sealed class NotFoundException(string message) : Exception(message);

// Конфлікт із поточним станом даних (409)
public sealed class ConflictException(string message) : Exception(message);
