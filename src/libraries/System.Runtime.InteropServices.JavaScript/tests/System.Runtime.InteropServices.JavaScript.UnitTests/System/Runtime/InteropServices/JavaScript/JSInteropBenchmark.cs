// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace System.Runtime.InteropServices.JavaScript.Tests
{
    // Not a test: times JS interop calls, for comparing builds. Run it on its own with
    // -class System.Runtime.InteropServices.JavaScript.Tests.JSInteropBenchmark and read the BENCH lines of the log.
    // Each case warms up, then times Runs runs of n calls, and reports the median and the fastest run per call.
    public partial class JSInteropBenchmark : JSInteropTestBase, IAsyncLifetime
    {
        private const int Runs = 7;

        private static void Report(string name, int n, double[] milliseconds)
        {
            double[] perCall = milliseconds.Select(ms => ms * 1_000_000 / n).Order().ToArray();
            Console.WriteLine($"BENCH {name} | median {perCall[perCall.Length / 2]:F0} ns/call | min {perCall[0]:F0} ns/call | {Runs} runs of {n} calls");
        }

        private static void Measure(string name, int n, Action<int> run)
        {
            run(n / 10);
            var milliseconds = new double[Runs];
            for (int i = 0; i < Runs; i++)
            {
                long start = Stopwatch.GetTimestamp();
                run(n);
                milliseconds[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Report(name, n, milliseconds);
        }

        private static async Task MeasureAsync(string name, int n, Func<int, Task> run)
        {
            await run(n / 10);
            var milliseconds = new double[Runs];
            for (int i = 0; i < Runs; i++)
            {
                long start = Stopwatch.GetTimestamp();
                await run(n);
                milliseconds[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Report(name, n, milliseconds);
        }

        // C# to JS and back: an int argument and an int result
        [Fact]
        public void Int32()
        {
            int sum = 0;
            Measure("int", 200_000, n =>
            {
                for (int i = 0; i < n; i++)
                {
                    sum += benchEchoInt32(i);
                }
            });
            Assert.NotEqual(-1, sum);
        }

        // a string argument, and a JS promise of a string that C# awaits
        [Fact]
        public Task TaskOfString() => MeasureAsync("Task<string>", 20_000, async n =>
        {
            for (int i = 0; i < n; i++)
            {
                Assert.Equal("value", await benchResolveString("value"));
            }
        });

        [JSImport("benchEchoInt32", "JavaScriptTestHelper")]
        [return: JSMarshalAs<JSType.Number>]
        internal static partial int benchEchoInt32([JSMarshalAs<JSType.Number>] int value);

        [JSImport("benchResolveString", "JavaScriptTestHelper")]
        [return: JSMarshalAs<JSType.Promise<JSType.String>>]
        internal static partial Task<string> benchResolveString([JSMarshalAs<JSType.String>] string value);
    }
}
