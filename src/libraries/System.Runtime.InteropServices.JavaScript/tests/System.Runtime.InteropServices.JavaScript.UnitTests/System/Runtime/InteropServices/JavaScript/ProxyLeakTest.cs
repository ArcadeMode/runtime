// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Xunit;

namespace System.Runtime.InteropServices.JavaScript.Tests
{
    // Every async marshaling path eagerly allocates one half of a Task/Promise pair before it knows
    // whether the other half will ever arrive. These tests pin the JSHandle tables to their baseline
    // across all four crossings, for both completion states and for observed as well as abandoned
    // results, so that a missed release on any non-normal path shows up as a growing table.
    //
    // Chromium only: draining a proxy requires forcing a JS collection, and globalThis.gc is exposed
    // by the --expose-gc engine argument this project passes for Chrome. Elsewhere the proxies are
    // released on the engine's own schedule and the counts would not settle within a test.
    //
    // Single-threaded only: with managed threads the census also counts proxies held by other
    // threads, which drain independently of this test, and getAssemblyExports never settles.
    [ConditionalClass(typeof(PlatformDetection), nameof(PlatformDetection.IsChromium), nameof(PlatformDetection.IsNotMultithreadingSupported))]
    public class ProxyLeakTest : JSInteropTestBase, IAsyncLifetime
    {
        private const int Iterations = 100;

        // Drains proxies whose peer is already unreachable on either side, so that only genuinely
        // rooted proxies remain counted. WaitForPendingFinalizers is a no-op on single-threaded wasm,
        // so finalizers are driven by yielding between collections.
        private static async Task Quiesce()
        {
            for (int i = 0; i < 3; i++)
            {
                await Task.Yield();
                await JavaScriptTestHelper.Delay(1);
                JavaScriptTestHelper.ForceJsGc();
                GC.Collect();
                await Task.Yield();
                GC.Collect();
            }
        }

        // run is invoked with the number of round trips to perform.
        private static async Task AssertNoLeak(Func<int, Task> run)
        {
            // warm up the bindings so that their one-time allocations are not counted
            await run(1);
            await Quiesce();

            int[] before = JavaScriptTestHelper.GetProxyCounts();
            await run(Iterations);
            await Quiesce();
            int[] after = JavaScriptTestHelper.GetProxyCounts();

            // Only the JSHandle tables are asserted on. They are maintained by explicit release
            // calls, which is precisely where a missed release shows up, and they move only in
            // response to this test. The GCHandle table behind them is drained by the JS
            // FinalizationRegistry a few entries per turn, so it lags by an unbounded amount and
            // would make these assertions fragile rather than stricter.
            // The contract is that a round trip must not add a proxy, so this asserts on growth
            // rather than equality: an unrelated proxy draining mid-test lowers a count without
            // saying anything about the path under test, while a missed release adds Iterations.
            string census = "[csOwnedByJsHandle, csOwnedByJsvHandle, jsOwnedRegistered, jsOwnedAlive, importWrappers]"
                + $"{Environment.NewLine}before: {string.Join(", ", before)}"
                + $"{Environment.NewLine}after:  {string.Join(", ", after)}";
            Assert.True(after[0] <= before[0] && after[1] <= before[1], census);
        }

        // managed Task -> JS Promise, as the return value of a [JSExport]
        // https://github.com/dotnet/runtime/issues/132966
        [Theory]
        [InlineData(nameof(JavaScriptTestHelper.ReturnCompletedTask), "drop")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnCompletedTask), "await")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnCompletedTaskOfInt), "drop")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnCompletedTaskOfInt), "await")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnFaultedTask), "catch")]
        [InlineData(nameof(JavaScriptTestHelper.ThrowBeforeTask), "throws")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnGenuinelyAsyncTask), "drop")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnGenuinelyAsyncTask), "await")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnDelayedTaskOfInt), "drop")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnDelayedTaskOfInt), "await")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnDelayedFaultedTask), "catch")]
        [InlineData(nameof(JavaScriptTestHelper.ReturnVoidSynchronously), "drop")]
        public Task JSExportReturningTask_DoesNotLeakProxies(string exportName, string mode)
            => AssertNoLeak(count => JavaScriptTestHelper.InvokeExportAsyncNTimes(exportName, count, mode));

        // a promise JS abandons while it is still pending must be released once the Task completes
        [Fact]
        public Task JSExportReturningPendingTask_ReleasesProxiesOnCompletion()
            => AssertNoLeak(async count =>
            {
                await JavaScriptTestHelper.InvokeExportAsyncNTimes(nameof(JavaScriptTestHelper.ReturnPendingTaskOfInt), count, "drop");
                JavaScriptTestHelper.CompletePendingExports();
            });

        // JS Promise -> managed Task, as the return value of a [JSImport]
        [Theory]
        [InlineData("resolved", true)]
        [InlineData("resolved", false)]
        [InlineData("delayed", true)]
        [InlineData("delayed", false)]
        [InlineData("rejected", true)]
        [InlineData("rejected", false)]
        // the value which the promise of a Task without a result resolves to is never read by C#, so it must not get a JSHandle
        [InlineData("resolvedToObject", true)]
        // and the same where the Task is the result of a Func that came from JS
        [InlineData("nestedResolvedToObject", true)]
        public Task JSImportReturningPromise_DoesNotLeakProxies(string kind, bool observed)
            => AssertNoLeak(async count =>
            {
                var started = new List<Task>(count);
                Func<Task>? nested = kind == "nestedResolvedToObject" ? JavaScriptTestHelper.getFunctionOfTaskResolvedWith("object") : null;
                for (int i = 0; i < count; i++)
                {
                    Task task = kind switch
                    {
                        "resolved" => JavaScriptTestHelper.ReturnResolvedPromise(),
                        "delayed" => JavaScriptTestHelper.sleep(1),
                        "resolvedToObject" => JavaScriptTestHelper.ResolveVoidTaskWith("object"),
                        "nestedResolvedToObject" => nested!(),
                        _ => JavaScriptTestHelper.Reject("intentionally orphaned"),
                    };

                    if (observed)
                    {
                        started.Add(task);
                    }
                }

                foreach (Task task in started)
                {
                    try
                    {
                        await task;
                    }
                    catch (JSException)
                    {
                    }
                }

                // give the abandoned ones a chance to settle before the census is taken
                await JavaScriptTestHelper.Delay(10);
            });

        // managed Task -> JS Promise, as an argument of a [JSImport]
        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public Task JSImportWithTaskArgument_DoesNotLeakProxies(bool completed, bool observedByJs)
            => AssertNoLeak(async count =>
            {
                var pending = new List<TaskCompletionSource>(count);
                for (int i = 0; i < count; i++)
                {
                    // a fresh source every time, so that each iteration marshals a distinct Task
                    var tcs = new TaskCompletionSource();
                    if (completed)
                    {
                        tcs.SetResult();
                    }
                    else
                    {
                        pending.Add(tcs);
                    }

                    if (observedByJs)
                    {
                        JavaScriptTestHelper.thenvoid(tcs.Task);
                    }
                    else
                    {
                        JavaScriptTestHelper.DropTask(tcs.Task);
                    }
                }

                foreach (TaskCompletionSource tcs in pending)
                {
                    tcs.SetResult();
                }

                await JavaScriptTestHelper.Delay(10);
            });

        // JS Promise -> managed Task, as an argument of a [JSExport]
        [Theory]
        [InlineData(nameof(JavaScriptTestHelper.AwaitPromiseParameter), true)]
        [InlineData(nameof(JavaScriptTestHelper.AwaitPromiseParameter), false)]
        [InlineData(nameof(JavaScriptTestHelper.IgnorePromiseParameter), true)]
        [InlineData(nameof(JavaScriptTestHelper.IgnorePromiseParameter), false)]
        public Task JSExportWithPromiseArgument_DoesNotLeakProxies(string exportName, bool settled)
            => AssertNoLeak(count => JavaScriptTestHelper.InvokeExportWithPromiseNTimes(exportName, count, settled));

        // BindAssemblyExports marshals the failure back as a managed exception.
        [Fact]
        public Task FailingGetAssemblyExports_DoesNotLeakProxies()
            => AssertNoLeak(async count =>
            {
                for (int i = 0; i < count; i++)
                {
                    string result = await JavaScriptTestHelper.TryGetAssemblyExports("System.Runtime.InteropServices.JavaScript.Tests.NoSuchAssembly");
                    Assert.DoesNotContain("resolved", result);
                }
            });

        // store passes the same value to store1 each time. Leaves it stored in JS by its second proxy, after the finalizer of its first proxy has run.
        // Both proxies have the same GCHandle, because C# didn't know yet that the first one was collected.
        private static async Task StoreAgainBeforeFinalizerRuns(Action store)
        {
            store();
            Task finalized = JavaScriptTestHelper.ForgetStored1();

            // JS keeps the target of a new WeakRef alive until the current task ends
            await JavaScriptTestHelper.Delay(1);

            // JS runs finalizers in a task of their own, so there must be no await until value is stored again
            JavaScriptTestHelper.ForceJsGc();
            Assert.True(JavaScriptTestHelper.IsForgottenCollected());
            int registered = JavaScriptTestHelper.GetProxyCounts()[2];
            store();
            // the second proxy replaced the entry of the first one, so the finalizer of the first one is still to come
            Assert.Equal(registered, JavaScriptTestHelper.GetProxyCounts()[2]);

            await finalized.WaitAsync(TimeSpan.FromSeconds(30));
            // the order in which JS runs the finalizers of the test and of the runtime isn't specified
            await JavaScriptTestHelper.Delay(50);
        }

        [Fact]
        public async Task LateFinalizer_DoesNotReleaseHandleOfNewerProxy()
        {
            object value = new object();
            await StoreAgainBeforeFinalizerRuns(() => JavaScriptTestHelper.store1_Object(value));

            Assert.Same(value, JavaScriptTestHelper.retrieve1_Object());

            JavaScriptTestHelper.store1_Object(null);
        }

        [Fact]
        public async Task LateFinalizer_HandleIsReleasedWithNewerProxy()
        {
            WeakReference reference = await StoreNewObject();
            JavaScriptTestHelper.store1_Object(null);

            await AssertCollected(reference);

            static async Task<WeakReference> StoreNewObject()
            {
                object value = new object();
                await StoreAgainBeforeFinalizerRuns(() => JavaScriptTestHelper.store1_Object(value));
                return new WeakReference(value);
            }
        }

        [Fact]
        public async Task LateFinalizer_DelegateStaysCallable()
        {
            WeakReference reference = await StoreNewDelegate();
            JavaScriptTestHelper.store1_Object(null);
            await AssertCollected(reference);

            static async Task<WeakReference> StoreNewDelegate()
            {
                int called = 0;
                Action<int> value = a => called = a;
                await StoreAgainBeforeFinalizerRuns(() => JavaScriptTestHelper.store1_ActionInt(value));

                // value must not be passed again here, because that would give it a new GCHandle if it had lost its own
                JavaScriptTestHelper.CallStored1(42);

                Assert.Equal(42, called);
                return new WeakReference(value);
            }
        }

        // JS releases its GCHandles a few at a time
        private static async Task AssertCollected(params WeakReference[] references)
        {
            for (int i = 0; i < 100 && references.Any(static reference => reference.IsAlive); i++)
            {
                await Quiesce();
            }

            Assert.Equal(0, references.Count(static reference => reference.IsAlive));
        }

        // Passes one new delegate to JS many times. It must not get more than maxHandles GCHandles, and must be collected once JS drops it.
        private static async Task AssertDelegateIsReleased<T>(Func<T> create, Action<T> pass, int maxHandles) where T : Delegate
        {
            // warm up the bindings so that their one-time allocations are not counted
            pass(create());
            JSDelegateIdentityTest.Reset();
            await Quiesce();

            WeakReference reference = PassManyTimes();
            JSDelegateIdentityTest.Reset();
            await AssertCollected(reference);

            WeakReference PassManyTimes()
            {
                T value = create();
                int before = JavaScriptTestHelper.GetProxyCounts()[2];
                for (int i = 0; i < Iterations; i++)
                {
                    pass(value);
                }
                int added = JavaScriptTestHelper.GetProxyCounts()[2] - before;
                Assert.True(added <= maxHandles, $"{added} GCHandles for one delegate, expected at most {maxHandles}");
                return new WeakReference(value);
            }
        }

        // captures a variable, because C# keeps a delegate that captures nothing in a static field
        private static Action<int> NewActionInt()
        {
            int last = 0;
            return a => last = a;
        }

        private static Action<long> NewActionLong()
        {
            long last = 0;
            return a => last = a;
        }

        [Fact]
        public Task SameDelegateManyTimes_IsReleased()
            => AssertDelegateIsReleased(NewActionInt, JSDelegateIdentityTest.AddActionInt, maxHandles: 1);

        [Fact]
        public Task SameDelegateThroughTwoImports_IsReleased()
            => AssertDelegateIsReleased(NewActionInt, static value =>
            {
                JSDelegateIdentityTest.AddActionInt(value);
                JSDelegateIdentityTest.AddListener(value);
            }, maxHandles: 1);

        [Fact]
        public Task SameDelegateWithTwoSignatures_IsReleased()
            => AssertDelegateIsReleased(NewActionLong, static value =>
            {
                JSDelegateIdentityTest.AddActionLongNumber(value);
                JSDelegateIdentityTest.AddActionLongBigInt(value);
            }, maxHandles: 2);

        [Fact]
        public async Task DifferentDelegates_AreReleased()
        {
            JSDelegateIdentityTest.Reset();
            WeakReference[] references = PassNewDelegates();
            Assert.Equal(Iterations, JSDelegateIdentityTest.Distinct());

            JSDelegateIdentityTest.Reset();
            await AssertCollected(references);

            static WeakReference[] PassNewDelegates()
            {
                var references = new WeakReference[Iterations];
                for (int i = 0; i < references.Length; i++)
                {
                    Action<int> value = NewActionInt();
                    JSDelegateIdentityTest.AddActionInt(value);
                    references[i] = new WeakReference(value);
                }
                return references;
            }
        }

        // C# owns the JSHandle of a JS function for as long as it has the delegate for it
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task FunctionRoundTrips_DoNotLeakProxies(bool sameFunction)
            => AssertNoLeak(count =>
            {
                JSDelegateIdentityTest.Reset();
                for (int i = 0; i < count; i++)
                {
                    if (i == 0 || !sameFunction)
                    {
                        JSDelegateIdentityTest.AddRecorder(null);
                    }
                    int index = sameFunction ? 0 : i;
                    JSDelegateIdentityTest.GetActionLongNumber(index);
                    JSDelegateIdentityTest.GetActionLongBigInt(index);
                }
                JSDelegateIdentityTest.Reset();
                return Task.CompletedTask;
            });

        // With another signature on the way back, C# gets a JSHandle even when it can use its own delegate.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task DelegateRoundTripsWithOtherSignature_DoNotLeakProxies(bool sameDelegate)
            => AssertNoLeak(count =>
            {
                JSDelegateIdentityTest.Reset();
                Action<long> value = NewActionLong();
                for (int i = 0; i < count; i++)
                {
                    if (!sameDelegate)
                    {
                        value = NewActionLong();
                    }
                    JSDelegateIdentityTest.AddActionLongNumber(value);
                    JSDelegateIdentityTest.GetActionLongBigInt(i);
                }
                JSDelegateIdentityTest.Reset();
                return Task.CompletedTask;
            });
    }

    // Separate from ProxyLeakTest because it counts managed PromiseHolders rather than JS proxies.
    // That table is per-context and released explicitly, so it needs neither a forced collection
    // nor a single-threaded runtime to settle.
    public class PromiseHolderLeakTest : JSInteropTestBase, IAsyncLifetime
    {
        private const int Iterations = 100;

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "get_PromiseHolderCount")]
        private static extern unsafe int GetPromiseHolderCount(JSFunctionBinding binding);

        private static async Task ThrowNTimes(int count)
        {
            for (int i = 0; i < count; i++)
            {
                try
                {
                    // the JS side throws instead of returning a Promise, so the eagerly created
                    // holder is never handed over
                    await JavaScriptTestHelper.ThrowBeforePromise();
                    Assert.Fail("expected the JS side to throw");
                }
                catch (JSException)
                {
                }
            }
        }

        [Fact]
        public async Task ThrowingAsyncImport_DoesNotLeakHolders()
        {
            // warm up the binding so its one-time allocations are not counted
            await ThrowNTimes(1);

            int before;
            int after;
            // SAFETY: To be audited
            unsafe
            {
                before = GetPromiseHolderCount(null);
                await ThrowNTimes(Iterations);
                after = GetPromiseHolderCount(null);
            }

            Assert.True(after <= before, $"promise holders before: {before}, after: {after}");
        }
    }
}
