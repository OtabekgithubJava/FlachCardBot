using Flashcard.Application.Abstractions;
using Flashcard.Domain;
using Flashcard.Domain.DTO;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace FlashcardBot.Handler;

public class BotHandler
{
    public Dictionary<long, string> userStates = new Dictionary<long, string>();
    public Dictionary<long, PractiseSession> userPracticeSessions = new Dictionary<long, PractiseSession>();
    
    public string? Phone;
    public string? CardId;
    private readonly IUserService _userService;
    private readonly IVocabService _vocabService;
    private readonly IFlashcardService _flashcardService;
    private readonly ITelegramBotClient _botClient;
    
    
    
    
    public BotHandler(IUserService userService, IVocabService vocabService, IFlashcardService flashcardService, ITelegramBotClient botClient)
    {
        _userService = userService;
        _vocabService = vocabService;
        _flashcardService = flashcardService;
        _botClient = botClient;
    }

    public async Task BotHandle()
    {
        try
        {
            // var botClient = new TelegramBotClient(Token);

            using var cts = new CancellationTokenSource();

            ReceiverOptions receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>() 
            };

            _botClient.StartReceiving(
                updateHandler: HandleUpdateAsync,
                pollingErrorHandler: HandlePollingErrorAsync,
                receiverOptions: receiverOptions,
                cancellationToken: cts.Token
            );

            var me = await _botClient.GetMeAsync();
            Console.WriteLine($"Start listening for @{me.Username}");
            Console.ReadLine();

            cts.Cancel();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An unexpected error occurred: {ex.Message}");
        }
    }



    public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.CallbackQuery != null)
        {
            var callbackQuery = update.CallbackQuery;
            var chat = callbackQuery.Message?.Chat; 

            if (chat != null)
            {
                await botClient.AnswerCallbackQueryAsync(
                    callbackQueryId: callbackQuery.Id,
                    cancellationToken: cancellationToken
                );

                await HandleQueryAsync(botClient, update, cancellationToken, chat);
            }
            return;
        }

        var message = update.Message;
        var chat1 = message?.Chat;

        if (chat1 == null)
        {
            Console.WriteLine("Received update with no chat information.");
            return;
        }

        if (message?.Type == MessageType.Text)
        {
            await HandleTextAsync(botClient, update, cancellationToken, chat1);
        }
        else if (message?.Type == MessageType.Contact)
        {
            await HandleContactAsync(botClient, update, cancellationToken, chat1);
        }
        else
        {
            await botClient.SendTextMessageAsync(
                chatId: chat1.Id,
                text: "Zo'r xabar, lekin biz bunday xabar turini qa'bul qilmaymiz",
                cancellationToken: cancellationToken
            );
        }
    }


    public async Task HandleTextAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken, Chat chat)
    {
        var message = update.Message?.Text;

        if (!string.IsNullOrWhiteSpace(message))
        {
            if (message.Equals("/start") || message.Equals("start"))
            {
                ReplyKeyboardMarkup btn = new ReplyKeyboardMarkup(new[]
                {
                    KeyboardButton.WithRequestContact("Register"),
                    new KeyboardButton("Login")
                })
                {
                    ResizeKeyboard = true
                };
                
                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: "VoCard botimizga xushkelibsiz!\n\nTugmacha tanlab, davom eting!",
                    replyMarkup: btn,
                    cancellationToken: cancellationToken
                );
            }
            else if (userStates.ContainsKey(chat.Id) && userStates[chat.Id] == "awaiting_translation")
            {
                await HandlePracticeAnswer(botClient, chat.Id, message, cancellationToken);
            }
            else if (userStates.ContainsKey(chat.Id) && userStates[chat.Id] == "awaiting_password")
            {
                var password = message;
                Console.WriteLine(password);
                userStates.Remove(chat.Id);

                var userDto = new UserDTO
                {
                    Id = chat.Id,
                    Fullname = $"{chat?.FirstName} {chat?.LastName}",
                    Username = chat?.Username,
                    Password = password,
                    Phone = Phone
                };
                    
                var result = await _userService.Create(userDto);

                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: result,
                    cancellationToken: cancellationToken
                );
                
                Phone = null;
            }
            
            else if (message.Equals("Login"))
            {
                userStates[chat.Id] = "awaiting_login";
                
                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: "Accountga o'tish uchun parolingizni kiriting!",
                    cancellationToken: cancellationToken
                );
            }
            else if (userStates.ContainsKey(chat.Id) && userStates[chat.Id] == "awaiting_login")
            {
                var password = message;

                var result = await _userService.Login(chat.Id, password);

                if (result.Equals("ok"))
                {
                    ReplyKeyboardMarkup btn = new ReplyKeyboardMarkup(new[]
                    {
                        new[]
                        {
                            new KeyboardButton("Add card"),
                            new KeyboardButton("View")
                        },
                        new[]
                        {
                            new KeyboardButton("Practise"),
                            new KeyboardButton("Profile")
                        }
                    })
                    {
                        ResizeKeyboard = true
                    };

                    userStates.Remove(chat.Id);
                    
                    await botClient.SendTextMessageAsync(
                        chatId: chat.Id,
                        text: "Siz muvaffaqqiyatli accountingizga o'tdingiz!\n\nDavom etish uchub tugmacha tanlang",
                        replyMarkup: btn,
                        cancellationToken: cancellationToken
                    );
                }
            }
            else if (message.Equals("View"))
            {
                userStates[chat.Id] = "awaiting_get";
                var cards = await _flashcardService.GetAll(chat.Id);

                var btn = cards.Select((card, index) => 
                    InlineKeyboardButton.WithCallbackData($"{index + 1}. {card.Name}", $"{card.Id}")).ToArray();

                var inline = new InlineKeyboardMarkup(btn);

                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: "Sizning barcha flashcartalaringiz:",
                    replyMarkup: inline,
                    cancellationToken: cancellationToken
                );
            }
            
            else if (message.Equals("Profile"))
            {
                var user = await _userService.Get(chat.Id);
                
                var escapedFullname = EscapeMarkdownV2(user.Fullname ?? "");
                var escapedUsername = EscapeMarkdownV2(user.Username ?? "");
                var escapedPhone = EscapeMarkdownV2(user.Phone ?? "");
                var escapedPassword = EscapeMarkdownV2(user.Password ?? "");

                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: $"*ID:* `{user.Id}`" +
                          $"\n*Name:* {escapedFullname}" +
                          $"\n*Username:* @{escapedUsername}" +
                          $"\n*Phone:* {escapedPhone}" +
                          $"\n*Password:* ||{escapedPassword}||" +
                          $"\n*Flashcard:* {user.Flashcards.Count}",
                    parseMode: ParseMode.MarkdownV2,
                    cancellationToken: cancellationToken
                );
            }

            else if (message.Equals("Add card"))
            {
                userStates[chat.Id] = "awaiting_cardname";

                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: "Flashkarta nomini kiriting:",
                    cancellationToken: cancellationToken
                );
            }
            else if (userStates.ContainsKey(chat.Id) && userStates[chat.Id] == "awaiting_cardname")
            {
                var card = new FlashcardDTO
                {
                    Name = message,
                    UserId = chat.Id
                };

                var result = await _flashcardService.Create(card);

                InlineKeyboardMarkup btn = new InlineKeyboardMarkup(new[]
                {
                    InlineKeyboardButton.WithCallbackData("Add vocab", "add_card"),
                });

                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: result,
                    replyMarkup: btn,
                    cancellationToken: cancellationToken
                );
            }
            else if (userStates.ContainsKey(chat.Id) && userStates[chat.Id] == "awaiting_vocab")
            {
                try
                {
                    var flashcard = await _flashcardService.Get(Convert.ToString(CardId));

                    if (flashcard == null)
                    {
                        return;
                    }

                    var word = message.Trim().Split("-");

                    var vocab = new VocabularyDTO
                    {
                        EnglishWord = word[0],
                        Translation = word[1],
                        FlashcardId = flashcard.Id
                    };

                    var result = await _vocabService.Create(vocab);

                    InlineKeyboardMarkup btn = new InlineKeyboardMarkup(new[]
                    {
                        InlineKeyboardButton.WithCallbackData("Back", "back"),
                        InlineKeyboardButton.WithCallbackData("Add more", "add_card"),
                    });

                    await botClient.SendTextMessageAsync(
                        chatId: chat.Id,
                        text: result,
                        replyMarkup: btn,
                        cancellationToken: cancellationToken
                    );
                    
                    CardId = String.Empty;
                    userStates.Remove(chat.Id);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);

                    await botClient.SendTextMessageAsync(
                        chatId: chat.Id,
                        text: "Noto'g'ri format!\n\nQaytadan kiriting!",
                        cancellationToken: cancellationToken
                    );
                }
            }
            else if (message.Equals("Practise"))
            {
                userStates[chat.Id] = "awaiting_practise";
                var cards = await _flashcardService.GetAll(chat.Id);

                var btn = cards.Select((card, index) => 
                    InlineKeyboardButton.WithCallbackData($"{index + 1}. {card.Name}", $"{card.Id}")).ToArray();

                var inline = new InlineKeyboardMarkup(btn);

                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: "Karta tanlang:",
                    replyMarkup: inline,
                    cancellationToken: cancellationToken
                );
            }
        }
    }


    public async Task HandleContactAsync(ITelegramBotClient botClient, Update update,
        CancellationToken cancellationToken, Chat chat)
    {
        var message = update.Message;

        if (message != null)
        {
            Phone = message?.Contact?.PhoneNumber;

            userStates[chat.Id] = "awaiting_password";
            
            await botClient.SendTextMessageAsync(
                chatId: chat.Id,
                text: "Yaxshi! Endi o'z accountingiz uchun parol yaratib, yozing!",
                cancellationToken: cancellationToken
            );
        }
    }


    public async Task HandleQueryAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken, Chat chat)
    {
        var callback = update?.CallbackQuery?.Data;

        if (callback == null)
        {
            return;
        }

        if (callback.Equals("add_card"))
        {
            var cards = await _flashcardService.GetAll(chat.Id);

            var btn = cards.Select((card, index) => 
                InlineKeyboardButton.WithCallbackData($"{index + 1}. {card.Name}", $"{card.Id}")).ToArray();

            var inline = new InlineKeyboardMarkup(btn);

            await botClient.SendTextMessageAsync(
                chatId: chat.Id,
                text: "Karta tanlang:",
                replyMarkup: inline,
                cancellationToken: cancellationToken
            );
        }
        else if (callback.Length == 36 && Guid.TryParse(callback, out _) && userStates[chat.Id] == "awaiting_get")
        {
            try
            {
                var result = await _flashcardService.Get(callback);
                string msg = $"✅ {result.Name}\n\n";

                foreach (var s in result.Vocabularies.ToList())
                {
                    msg += $"🇬🇧 {s.EnglishWord} - {s.Translation} 🇺🇿\n";
                }
                
                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: $"{msg}",
                    cancellationToken: cancellationToken
                );
                userStates.Remove(chat.Id);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
        
        else if (callback.Length == 36 && Guid.TryParse(callback, out _) && userStates[chat.Id] == "awaiting_practise")
        {
            var result = await _flashcardService.Get(callback);

            if (result == null || !result.Vocabularies.Any())
            {
                await botClient.SendTextMessageAsync(
                    chatId: chat.Id,
                    text: "Hech qanday flashcard topilmadi!",
                    cancellationToken: cancellationToken
                );
                
                return;
            }

            userPracticeSessions[chat.Id] = new PractiseSession
            {
                FlashcardId = result.Id,
                index = 0,
                ball = 0,
                Vocabularies = result.Vocabularies.ToList()
            };

            await AskNextQuestion(botClient, chat.Id, cancellationToken);
        }
        
        else if (callback.Length == 36 && Guid.TryParse(callback, out _))
        {
            userStates[chat.Id] = "awaiting_vocab";
            CardId = callback;

            await botClient.SendTextMessageAsync(
                chatId: chat.Id,
                text: "Endi 1 qator xabar kiriting\n\n" +
                      "Xabarda ham inglizcha so'z, ham uni tarjimasi bo'lishi shart\n" +
                      "*Masalan:* apple \\- olma", 
                parseMode: ParseMode.MarkdownV2,
                cancellationToken: cancellationToken
            );
        }
        else if (callback.Equals("back"))
        {
            ReplyKeyboardMarkup btn = new ReplyKeyboardMarkup(new[]
            {
                new[]
                {
                    new KeyboardButton("Add card"),
                    new KeyboardButton("View")
                },
                new[]
                {
                    new KeyboardButton("Practise"),
                    new KeyboardButton("Profile")
                }
            })
            {
                ResizeKeyboard = true
            };

            await botClient.SendTextMessageAsync(
                chatId: chat.Id,
                text: "Endi flashkartangiz bilan Practise bo'limida mashq qilishingiz mumkin!",
                replyMarkup: btn,
                cancellationToken: cancellationToken
            );
        }
    }


    private async Task AskNextQuestion(ITelegramBotClient botClient, long chatId, CancellationToken cancellationToken)
    {
        if (!userPracticeSessions.TryGetValue(chatId, out var session))
            return;

        if (session.index >= session.Vocabularies.Count)
        {
            await ShowPracticeResults(botClient, chatId, session, cancellationToken);
            userPracticeSessions.Remove(chatId);
            return;
        }

        var currentVocab = session.Vocabularies[session.index];
    
        var inlineKeyboard = new InlineKeyboardMarkup(new[]
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData("Tekshirish", "check_answer")
            },
            new[]
            {
                InlineKeyboardButton.WithCallbackData("Tugatish", "end_practice")
            }
        });

        await botClient.SendTextMessageAsync(
            chatId: chatId,
            text: $"So'z: *{EscapeMarkdownV2(currentVocab.EnglishWord)}*\n\nTarjimasini yozing:",
            parseMode: ParseMode.MarkdownV2,
            replyMarkup: inlineKeyboard,
            cancellationToken: cancellationToken
        );
        
        userStates[chatId] = "awaiting_translation";
    }

    private async Task HandlePracticeAnswer(ITelegramBotClient botClient, long chatId, string userAnswer, CancellationToken cancellationToken)
    {
        if (!userPracticeSessions.TryGetValue(chatId, out var session) || session.index >= session.Vocabularies.Count)
            return;

        var currentVocab = session.Vocabularies[session.index];
        
        var userAnswerClean = userAnswer.Trim().ToLowerInvariant();
        var correctAnswerClean = currentVocab.Translation.Trim().ToLowerInvariant();
    
        bool isCorrect = userAnswerClean.Equals(correctAnswerClean);

        Console.WriteLine($"User: '{userAnswerClean}' vs Correct: '{correctAnswerClean}' -> {isCorrect}");

        if (isCorrect)
        {
            session.ball++;
            await botClient.SendTextMessageAsync(
                chatId: chatId,
                text: "✅ *To'g'ri*",
                parseMode: ParseMode.MarkdownV2,
                cancellationToken: cancellationToken
            );
        }
        else
        {
            await botClient.SendTextMessageAsync(
                chatId: chatId,
                text: $"❌ *Noto'g'ri*\\nTo'g'ri javob: {EscapeMarkdownV2(currentVocab.Translation)}",
                parseMode: ParseMode.MarkdownV2,
                cancellationToken: cancellationToken
            );
        }
        
        session.index++;
        await Task.Delay(1000, cancellationToken);
        await AskNextQuestion(botClient, chatId, cancellationToken);
    }


    public async Task ShowPracticeResults(ITelegramBotClient botClient, long chatid, PractiseSession session, CancellationToken cancellationToken)
    {
        double percentage = (double)session.ball / session.Vocabularies.Count * 100;

        await botClient.SendTextMessageAsync(
            chatId: chatid,
            text: "✅ Siz practise'ni tugattingiz\n" +
                  $"Ball: {session.ball}/{session.Vocabularies.Count}\n" +
                  $"Foiz: {percentage:F1}",
            parseMode: ParseMode.MarkdownV2,
            cancellationToken: cancellationToken
        );
    }
    
    
    private string EscapeMarkdownV2(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        
        var charactersToEscape = new[] { '_', '*', '[', ']', '(', ')', '~', '`', '>', '#', '+', '-', '=', '|', '{', '}', '.', '!' };

        foreach (var character in charactersToEscape)
        {
            text = text.Replace(character.ToString(), $"\\{character}");
        }

        return text;
    }
    
    public Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        try
        {
            var errorMessage = exception switch
            {
                ApiRequestException apiRequestException
                    => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
                _ => exception.ToString()
            };

            Console.WriteLine($"Error in polling: {errorMessage}");

            if (exception is ApiRequestException apiEx && apiEx.ErrorCode == 403)
            {
                Console.WriteLine("User has blocked the bot.");
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error handling polling error: {e}");
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }
    
}