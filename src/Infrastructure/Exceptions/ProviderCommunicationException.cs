using System.Net;

namespace Infrastructure.Exceptions;
using System;

public class ProviderCommunicationException : Exception
{

    public HttpStatusCode? StatusCode { get; }

    public ProviderCommunicationException(string message,
        HttpStatusCode? statusCode = null,
        Exception? innerException = null) : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}