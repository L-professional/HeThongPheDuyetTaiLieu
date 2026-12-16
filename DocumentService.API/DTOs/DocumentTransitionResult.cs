namespace DocumentService.API.DTOs;

public enum TransitionErrorType
{
    None = 0,
    NotFound = 1,
    BadRequest = 2
}

public sealed record DocumentTransitionResult(
    bool Succeeded,
    TransitionErrorType ErrorType,
    string? ErrorMessage,
    DocumentDetailResponse? Document)
{
    public static DocumentTransitionResult Success(DocumentDetailResponse document) =>
        new(true, TransitionErrorType.None, null, document);

    public static DocumentTransitionResult NotFound(string message) =>
        new(false, TransitionErrorType.NotFound, message, null);

    public static DocumentTransitionResult BadRequest(string message) =>
        new(false, TransitionErrorType.BadRequest, message, null);
}
