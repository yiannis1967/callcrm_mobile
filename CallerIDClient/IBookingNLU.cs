using CallerIDClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RealtimeBooking
{
    public interface IBookingNLU
    {
        Task<BookingNLUResult> ClassifyAsync(string phrase, int defaultBudgetMs = 1200, CancellationToken externalCt = default);

        Task<BookingNLUResult> ClassifyFinalAsync(string phrase, int defaultBudgetMs = 2200, CancellationToken ct = default);
    }
}
