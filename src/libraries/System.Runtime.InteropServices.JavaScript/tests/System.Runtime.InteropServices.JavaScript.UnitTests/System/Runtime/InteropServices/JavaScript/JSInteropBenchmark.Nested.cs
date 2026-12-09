// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Threading.Tasks;
using Xunit;

namespace System.Runtime.InteropServices.JavaScript.Tests
{
    // The nested case, in its own file: a build whose generator does not accept nested types leaves this file out.
    public partial class JSInteropBenchmark
    {
        // a JS promise of a JS function, which C# awaits and calls with an int; the function returns a promise of a string
        [Fact]
        public Task TaskOfFuncOfTaskOfString() => MeasureAsync("Task<Func<int, Task<string>>>", 5_000, async n =>
        {
            for (int i = 0; i < n; i++)
            {
                Func<int, Task<string>> format = await benchTaskOfFunc();
                Assert.Equal("v7", await format(7));
            }
        });

        [JSImport("benchTaskOfFunc", "JavaScriptTestHelper")]
        [return: JSMarshalAs<JSType.Promise<JSType.Function<JSType.Number, JSType.Promise<JSType.String>>>>]
        internal static partial Task<Func<int, Task<string>>> benchTaskOfFunc();
    }
}
