using System.ComponentModel.DataAnnotations;
using AstreaEngine;
using proto_back.Shared.Errors;

namespace proto_back.Services;

/// <summary>
/// Turns the engine's refusal of its inputs into client errors with a readable message.
/// </summary>
internal static class EngineErrorTranslator
{
    /// <summary>
    /// Returns true and the client error to throw when the engine refused the profile or the
    /// coordinates; false for anything else, which stays an unexpected error.
    /// </summary>
    public static bool TryTranslate(Exception exception, out ApiException? apiException)
    {
        apiException = exception switch
        {
            ProfileValidationException => new InvalidEngineInputException(
                "Ce profil de mobilité n'est pas accepté par le calcul d'itinéraire.", exception),
            ValidationException => new InvalidEngineInputException(
                "Les points du trajet ne sont pas acceptés par le calcul d'itinéraire.", exception),
            _ => null
        };

        return apiException is not null;
    }
}
