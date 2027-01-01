// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Threading;
using System.Threading.Tasks;

namespace System.Runtime.InteropServices.JavaScript
{
    internal static partial class JSHostImplementation
    {
        internal delegate void ToManagedCallback(JSMarshalerArgument* arguments_buffer);

        // The marshalers of the arguments and the result of a delegate. Together they decide how JS has to call it.
        internal readonly struct DelegateMarshalers(object? marshaler1, object? marshaler2, object? marshaler3, object? marshaler4)
        {
            private readonly object? _marshaler1 = marshaler1;
            private readonly object? _marshaler2 = marshaler2;
            private readonly object? _marshaler3 = marshaler3;
            private readonly object? _marshaler4 = marshaler4;

            // By reference, because that is cheap. Equal marshalers that are not the same object only take the slower path.
            public bool AreSame(in DelegateMarshalers other) =>
                ReferenceEquals(_marshaler1, other._marshaler1)
                && ReferenceEquals(_marshaler2, other._marshaler2)
                && ReferenceEquals(_marshaler3, other._marshaler3)
                && ReferenceEquals(_marshaler4, other._marshaler4);
        }

        // The target of the GCHandle of a delegate that was passed to JS.
        internal sealed class DelegateCallback(Delegate original, in DelegateMarshalers marshalers)
        {
            public readonly Delegate Original = original;
            public ToManagedCallback Invoke = null!;
            public nint GCHandle;
            // Set by JSProxyContext.FinishDelegate. Without it, the delegate works but is not found when it is passed again.
            public JSMarshalerType? Type;

            // Finds this callback again before the signature is known. Marshalers are static lambdas in generated code,
            // so they are the same objects each time the same import is called.
            // The second set is for a pair of imports that take the same delegate, such as add and remove.
            public readonly DelegateMarshalers Marshalers = marshalers;
            public DelegateMarshalers OtherMarshalers;

            // The other signatures of the same delegate, or the other callbacks in JSProxyContext.UnlistedDelegates.
            public DelegateCallback? Previous;
            public DelegateCallback? Next;
            public bool IsUnlisted;
        }

        public sealed class PromiseHolder
        {
            public bool IsDisposed;
            public readonly nint GCHandle; // could be also virtual GCVHandle
            public ToManagedCallback? Callback;
            public JSProxyContext ProxyContext;
#if FEATURE_WASM_MANAGED_THREADS
            public ManualResetEventSlim? CallbackReady;
            public unsafe PromiseHolderState* State;
#endif

            public PromiseHolder(JSProxyContext targetContext)
            {
                GCHandle = (IntPtr)InteropServices.GCHandle.Alloc(this, GCHandleType.Normal);
                ProxyContext = targetContext;
#if FEATURE_WASM_MANAGED_THREADS
                // SAFETY: To be audited
                unsafe
                {
                    State = (PromiseHolderState*)NativeMemory.Alloc((nuint)sizeof(PromiseHolderState));
                    Interlocked.Exchange(ref (*State).IsResolving, 0);
                }
#endif
            }

            public PromiseHolder(JSProxyContext targetContext, nint gcvHandle)
            {
                GCHandle = gcvHandle;
                ProxyContext = targetContext;
#if FEATURE_WASM_MANAGED_THREADS
                // SAFETY: To be audited
                unsafe
                {
                    State = (PromiseHolderState*)NativeMemory.Alloc((nuint)sizeof(PromiseHolderState));
                    Interlocked.Exchange(ref (*State).IsResolving, 0);
                }
#endif
            }
        }

        // NOTE: layout has to match PromiseHolderState in marshal-to-cs.ts
        [StructLayout(LayoutKind.Explicit)]
        public struct PromiseHolderState
        {
            [FieldOffset(0)]
            public volatile unsafe int IsResolving;
        }

        // keep in sync with types\internal.ts
        public enum JSThreadBlockingMode : int
        {
            PreventSynchronousJSExport = 0,
            ThrowWhenBlockingWait = 1,
            WarnWhenBlockingWait = 2,
            DangerousAllowBlockingWait = 100,
        }
    }
}
