using System.Threading;
using System.Threading.Tasks;

namespace BotACOPtg
{
    public interface IMessengerService
    {
        Task StartAsync(CancellationToken cancellationToken);
        Task SendMessage(long chatId, string message, CancellationToken cancellationToken);
        Task SendDocument(long chatId, string filePath, string caption, CancellationToken cancellationToken);
        void Stop();
    }
}