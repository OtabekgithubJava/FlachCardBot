using Flashcard.Application;
using Flashcard.Infrastructure;
using FlashcardBot.Handler;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;

namespace FlashcardBot
{
    class Program
    {
        static async Task Main(string[] args)
        {
            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((context, services) =>
                {
                    var botToken = context.Configuration["BotToken"] ?? ".";
                    
                    services.AddSingleton<string>(botToken);
            
                    services.AddInfrastructure(context.Configuration);
                    services.AddApplication();
                    
                    services.AddSingleton<ITelegramBotClient>(provider => 
                        new TelegramBotClient(botToken));
            
                    services.AddSingleton<BotHandler>();
                    services.AddHostedService<BotBackgroundService>();
                })
                .Build();

            await host.RunAsync();
        }

        public class BotBackgroundService : BackgroundService
        {
            private readonly BotHandler _botHandler;

            public BotBackgroundService(BotHandler botHandler)
            {
                _botHandler = botHandler;
            }


            protected override async Task ExecuteAsync(CancellationToken stoppingToken)
            {
                await _botHandler.BotHandle();
            }
        }
    }
}