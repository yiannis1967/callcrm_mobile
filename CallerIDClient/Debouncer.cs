using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CallerIDClient
{

    public sealed class Debouncer
    {
        private readonly TimeSpan _delay;
        private CancellationTokenSource _cts = new CancellationTokenSource();

        public Debouncer(TimeSpan delay) => _delay = delay;

        public void Run(Func<Task> action)
        {
            _cts.Cancel();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(_delay, token).ConfigureAwait(false);
                    if (!token.IsCancellationRequested)
                        await action().ConfigureAwait(false);
                }
                catch (TaskCanceledException) { }
            });
        }
    }

}
