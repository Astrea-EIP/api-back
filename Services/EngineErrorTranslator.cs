using System.ComponentModel.DataAnnotations;
using AstreaEngine;
using proto_back.Shared.Errors;

namespace proto_back.Services;

/// <summary>
/// Turns the engine's refusal of the coordinates into a client error with a readable message.
/// A profile refused by the engine (<see cref="ProfileValidationException"/>) is deliberately not
/// translated: the API validation already stops the user from sending such a profile, so it is a
/// server bug and goes through the exception middleware as a 500 with an entry in error_logs.
/// </summary>
internal static class EngineErrorTranslator
{
    /// <summary>
    /// Returns true and the client error to throw when the engine refused the coordinates;
    /// false for anything else (a refused profile included), which stays an unexpected error.
    /// </summary>
    public static bool TryTranslate(Exception exception, out ApiException? apiException)
    {
        apiException = exception switch
        {
            ProfileValidationException => null,
            ValidationException => new InvalidEngineInputException(
                "Les points du trajet ne sont pas acceptés par le calcul d'itinéraire.", exception),
            _ => null
        };

        return apiException is not null;
    }
}
