using System.Security.Cryptography.X509Certificates;
using Flashcard.Application.Abstractions;
using Flashcard.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Flashcard.Application;

public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection service)
    {
        service.AddScoped<IUserService, UserService>();
        service.AddScoped<IFlashcardService, FlashcardService>();
        service.AddScoped<IVocabService, VocabularyService>();

        return service;
    }
}