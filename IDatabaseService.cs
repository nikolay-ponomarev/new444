using System.Threading.Tasks;

namespace BotACOPtg
{
    public interface IDatabaseService
    {
        Task<QueryResult> ExecuteSqlQuery(int requestNumber);
    }
}