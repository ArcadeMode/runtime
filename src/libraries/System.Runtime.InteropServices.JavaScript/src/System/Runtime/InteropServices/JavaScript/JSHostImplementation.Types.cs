// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Threading;
using System.Threading.Tasks;

namespace System.Runtime.InteropServices.JavaScript
{
    internal static partial class JSHostImplementation
    {
        internal delegate void ToManagedCallback(JSMarshalerArgument* arguments_buffer);

        // The target of the GCHandle of a delegate that was passed to JS.
        internal sealed class DelegateCallback(Delegate original, ToManagedCallback invoke)
        {
            public readonly Delegate Original = original;
            public readonly ToManagedCallback Invoke = invoke;
            // Set by JSProxyContext.FinishDelegate. Without it, the delegate works but is not found when it is passed again.
            public JSMarshalerType? Type;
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
