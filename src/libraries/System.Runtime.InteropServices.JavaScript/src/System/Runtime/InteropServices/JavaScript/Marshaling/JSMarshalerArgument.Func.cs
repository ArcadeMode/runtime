// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Runtime.InteropServices.JavaScript
{
    public partial struct JSMarshalerArgument
    {
        // The target of the delegate that C# gets for a JS function.
        private abstract class JSFunctionProxy(JSObject holder, JSMarshalerType type)
        {
            internal readonly JSObject JSObject = holder;
            internal readonly JSMarshalerType Type = type;
            // The marshalers of the last import or export where the JS function could be passed back as it is.
            // A plain Action has no marshalers and always fits, so the default is right for it.
            internal JSHostImplementation.DelegateMarshalers FittingMarshalers;

#if !DEBUG
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
#endif
            protected void InvokeJSFunction(Span<JSMarshalerArgument> arguments)
            {
                if (Type.HasDelegateArgument)
                {
                    FinishDelegateArguments(arguments);
                }
                JSFunctionBinding.InvokeJSFunction(JSObject, arguments);
            }

            // Rare, so it is kept out of every InvokeJS.
            [MethodImpl(MethodImplOptions.NoInlining)]
            private void FinishDelegateArguments(Span<JSMarshalerArgument> arguments)
            {
                FinishDelegate(arguments, 2, Type._arg1);
                FinishDelegate(arguments, 3, Type._arg2);
                FinishDelegate(arguments, 4, Type._arg3);
            }

            private void FinishDelegate(Span<JSMarshalerArgument> arguments, int index, JSMarshalerType? type)
            {
                if (type is { HasDelegate: true })
                {
                    arguments[index].FinishDelegate(JSObject.ProxyContext, type);
                }
            }
        }

        private sealed class ActionJS : JSFunctionProxy
        {
            public ActionJS(JSObject holder, JSMarshalerType type) : base(holder, type)
            {
            }

            public void InvokeJS()
            {
                // JSObject (held by this lambda) would be collected by GC after the lambda is collected
                // and would also allow the JS function to be collected


                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[2];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif

                InvokeJSFunction(arguments);
            }

        }

        private sealed class ActionJS<T> : JSFunctionProxy
        {
            private ArgumentToJSCallback<T> Arg1Marshaler;

            public ActionJS(JSObject holder, JSMarshalerType type, ArgumentToJSCallback<T> arg1Marshaler) : base(holder, type)
            {
                Arg1Marshaler = arg1Marshaler;
            }

            public void InvokeJS(T arg1)
            {

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[3];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
                ref JSMarshalerArgument args_arg1 = ref arguments[2];

#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                args_arg1.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif
                Arg1Marshaler(ref args_arg1, arg1);


                InvokeJSFunction(arguments);
            }
        }

        private sealed class ActionJS<T1, T2> : JSFunctionProxy
        {
            private ArgumentToJSCallback<T1> Arg1Marshaler;
            private ArgumentToJSCallback<T2> Arg2Marshaler;

            public ActionJS(JSObject holder, JSMarshalerType type, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler) : base(holder, type)
            {
                Arg1Marshaler = arg1Marshaler;
                Arg2Marshaler = arg2Marshaler;
            }

            public void InvokeJS(T1 arg1, T2 arg2)
            {

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[4];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
                ref JSMarshalerArgument args_arg1 = ref arguments[2];
                ref JSMarshalerArgument args_arg2 = ref arguments[3];

#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                args_arg1.InitializeWithContext(JSObject.ProxyContext);
                args_arg2.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif
                Arg1Marshaler(ref args_arg1, arg1);
                Arg2Marshaler(ref args_arg2, arg2);


                InvokeJSFunction(arguments);
            }
        }

        private sealed class ActionJS<T1, T2, T3> : JSFunctionProxy
        {
            private ArgumentToJSCallback<T1> Arg1Marshaler;
            private ArgumentToJSCallback<T2> Arg2Marshaler;
            private ArgumentToJSCallback<T3> Arg3Marshaler;

            public ActionJS(JSObject holder, JSMarshalerType type, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler, ArgumentToJSCallback<T3> arg3Marshaler) : base(holder, type)
            {
                Arg1Marshaler = arg1Marshaler;
                Arg2Marshaler = arg2Marshaler;
                Arg3Marshaler = arg3Marshaler;
            }

            public void InvokeJS(T1 arg1, T2 arg2, T3 arg3)
            {

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[5];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
                ref JSMarshalerArgument args_arg1 = ref arguments[2];
                ref JSMarshalerArgument args_arg2 = ref arguments[3];
                ref JSMarshalerArgument args_arg3 = ref arguments[4];

#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                args_arg1.InitializeWithContext(JSObject.ProxyContext);
                args_arg2.InitializeWithContext(JSObject.ProxyContext);
                args_arg3.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif
                Arg1Marshaler(ref args_arg1, arg1);
                Arg2Marshaler(ref args_arg2, arg2);
                Arg3Marshaler(ref args_arg3, arg3);


                InvokeJSFunction(arguments);
            }
        }

        // True for null, and when JS passes back a delegate that came from C#. JS can't tell whether the C# type fits, so this does.
        private bool TryGetOriginal<TDelegate>(out TDelegate? original) where TDelegate : Delegate
        {
            original = null;
            if (slot.Kind == MarshalerKind.None)
            {
                return true;
            }
            // SAFETY: To be audited
            unsafe
            {
                if (slot.Kind == MarshalerKind.Object)
                {
                    // it comes back with the signature it was passed with, so the type always fits
                    original = (TDelegate)((JSHostImplementation.DelegateCallback)((GCHandle)slot.Value.GCHandle.Value).Target!).Original;
                    return true;
                }
                // another signature: JS passes the GCHandle next to the JSHandle
                nint gcHandle = slot.Value.IntPtrValue;
                if (gcHandle != IntPtr.Zero && ((GCHandle)gcHandle).Target is JSHostImplementation.DelegateCallback { Original: TDelegate compatible })
                {
                    // The JSObject that is made here releases the JSHandle when it is collected.
                    // It can't be released right away, because another argument of the same call can hold the same JSHandle.
                    GetFunctionHolder();
                    original = compatible;
                    return true;
                }
                return false;
            }
        }

        // The same function with the same signature has the same JSHandle, so this is the same JSObject, which keeps the delegate.
        private JSObject GetFunctionHolder()
        {
            // SAFETY: To be audited
            unsafe
            {
                return ToManagedContext.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <param name="value">The value to be marshaled.</param>
        public void ToManaged(out Action? value)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Action)(holder.BoundDelegate ?? holder.BindDelegate((Action)new ActionJS(holder, JSMarshalerType.FromId(slot.SignatureId)).InvokeJS));
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T">The type of the marshaled argument of the Action.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Action.</param>
        public void ToManaged<T>(out Action<T>? value, ArgumentToJSCallback<T> arg1Marshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Action<T>)(holder.BoundDelegate ?? holder.BindDelegate((Action<T>)new ActionJS<T>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler).InvokeJS));
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Action.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Action.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Action.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Action.</param>
        public void ToManaged<T1, T2>(out Action<T1, T2>? value, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Action<T1, T2>)(holder.BoundDelegate ?? holder.BindDelegate((Action<T1, T2>)new ActionJS<T1, T2>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler).InvokeJS));
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Action.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Action.</typeparam>
        /// <typeparam name="T3">The type of the marshaled argument of the Action.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Action.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Action.</param>
        /// <param name="arg3Marshaler">The generated callback which marshals the argument of the Action.</param>
        public void ToManaged<T1, T2, T3>(out Action<T1, T2, T3>? value, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler, ArgumentToJSCallback<T3> arg3Marshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Action<T1, T2, T3>)(holder.BoundDelegate ?? holder.BindDelegate((Action<T1, T2, T3>)new ActionJS<T1, T2, T3>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler, arg3Marshaler).InvokeJS));
        }

        private sealed class FuncJS<TResult> : JSFunctionProxy
        {
            private ArgumentToManagedCallback<TResult> ResMarshaler;

            public FuncJS(JSObject holder, JSMarshalerType type, ArgumentToManagedCallback<TResult> resMarshaler) : base(holder, type)
            {
                ResMarshaler = resMarshaler;
            }

            public TResult InvokeJS()
            {

                // JSObject (held by this lambda) would be collected by GC after the lambda is collected
                // and would also allow the JS function to be collected

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[2];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif

                InvokeJSFunction(arguments);

                ResMarshaler(ref args_return, out TResult res);

                return res;
            }

        }

        private sealed class FuncJS<T, TResult> : JSFunctionProxy
        {
            private ArgumentToJSCallback<T> Arg1Marshaler;
            private ArgumentToManagedCallback<TResult> ResMarshaler;

            public FuncJS(JSObject holder, JSMarshalerType type, ArgumentToJSCallback<T> arg1Marshaler, ArgumentToManagedCallback<TResult> resMarshaler) : base(holder, type)
            {
                Arg1Marshaler = arg1Marshaler;
                ResMarshaler = resMarshaler;
            }

            public TResult InvokeJS(T arg1)
            {

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[3];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
                ref JSMarshalerArgument args_arg1 = ref arguments[2];

#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                args_arg1.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif
                Arg1Marshaler(ref args_arg1, arg1);

                InvokeJSFunction(arguments);

                ResMarshaler(ref args_return, out TResult res);
                return res;
            }
        }

        private sealed class FuncJS<T1, T2, TResult> : JSFunctionProxy
        {
            private ArgumentToJSCallback<T1> Arg1Marshaler;
            private ArgumentToJSCallback<T2> Arg2Marshaler;
            private ArgumentToManagedCallback<TResult> ResMarshaler;

            public FuncJS(JSObject holder, JSMarshalerType type, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler, ArgumentToManagedCallback<TResult> resMarshaler) : base(holder, type)
            {
                Arg1Marshaler = arg1Marshaler;
                Arg2Marshaler = arg2Marshaler;
                ResMarshaler = resMarshaler;
            }

            public TResult InvokeJS(T1 arg1, T2 arg2)
            {

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[4];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
                ref JSMarshalerArgument args_arg1 = ref arguments[2];
                ref JSMarshalerArgument args_arg2 = ref arguments[3];

#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                args_arg1.InitializeWithContext(JSObject.ProxyContext);
                args_arg2.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif
                Arg1Marshaler(ref args_arg1, arg1);
                Arg2Marshaler(ref args_arg2, arg2);

                InvokeJSFunction(arguments);

                ResMarshaler(ref args_return, out TResult res);
                return res;
            }
        }

        private sealed class FuncJS<T1, T2, T3, TResult> : JSFunctionProxy
        {
            private ArgumentToJSCallback<T1> Arg1Marshaler;
            private ArgumentToJSCallback<T2> Arg2Marshaler;
            private ArgumentToJSCallback<T3> Arg3Marshaler;
            private ArgumentToManagedCallback<TResult> ResMarshaler;

            public FuncJS(JSObject holder, JSMarshalerType type, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler, ArgumentToJSCallback<T3> arg3Marshaler, ArgumentToManagedCallback<TResult> resMarshaler) : base(holder, type)
            {
                Arg1Marshaler = arg1Marshaler;
                Arg2Marshaler = arg2Marshaler;
                Arg3Marshaler = arg3Marshaler;
                ResMarshaler = resMarshaler;
            }

            public TResult InvokeJS(T1 arg1, T2 arg2, T3 arg3)
            {

                Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[5];
                ref JSMarshalerArgument args_exception = ref arguments[0];
                ref JSMarshalerArgument args_return = ref arguments[1];
                ref JSMarshalerArgument args_arg1 = ref arguments[2];
                ref JSMarshalerArgument args_arg2 = ref arguments[3];
                ref JSMarshalerArgument args_arg3 = ref arguments[4];

#if FEATURE_WASM_MANAGED_THREADS
                args_exception.InitializeWithContext(JSObject.ProxyContext);
                args_return.InitializeWithContext(JSObject.ProxyContext);
                args_arg1.InitializeWithContext(JSObject.ProxyContext);
                args_arg2.InitializeWithContext(JSObject.ProxyContext);
                args_arg3.InitializeWithContext(JSObject.ProxyContext);
                JSProxyContext.JSImportNoCapture();
#else
                args_exception.Initialize();
                args_return.Initialize();
#endif
                Arg1Marshaler(ref args_arg1, arg1);
                Arg2Marshaler(ref args_arg2, arg2);
                Arg3Marshaler(ref args_arg3, arg3);

                InvokeJSFunction(arguments);
                ResMarshaler(ref args_return, out TResult res);

                return res;
            }
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        public void ToManaged<TResult>(out Func<TResult>? value, ArgumentToManagedCallback<TResult> resMarshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Func<TResult>)(holder.BoundDelegate ?? holder.BindDelegate((Func<TResult>)new FuncJS<TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), resMarshaler).InvokeJS));
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        public void ToManaged<T, TResult>(out Func<T, TResult>? value, ArgumentToJSCallback<T> arg1Marshaler, ArgumentToManagedCallback<TResult> resMarshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Func<T, TResult>)(holder.BoundDelegate ?? holder.BindDelegate((Func<T, TResult>)new FuncJS<T, TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, resMarshaler).InvokeJS));

        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        public void ToManaged<T1, T2, TResult>(out Func<T1, T2, TResult>? value, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler, ArgumentToManagedCallback<TResult> resMarshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Func<T1, T2, TResult>)(holder.BoundDelegate ?? holder.BindDelegate((Func<T1, T2, TResult>)new FuncJS<T1, T2, TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler, resMarshaler).InvokeJS));
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="T3">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="arg3Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        public void ToManaged<T1, T2, T3, TResult>(out Func<T1, T2, T3, TResult>? value, ArgumentToJSCallback<T1> arg1Marshaler, ArgumentToJSCallback<T2> arg2Marshaler, ArgumentToJSCallback<T3> arg3Marshaler, ArgumentToManagedCallback<TResult> resMarshaler)
        {
            if (TryGetOriginal(out value))
            {
                return;
            }

            JSObject holder = GetFunctionHolder();
            value = (Func<T1, T2, T3, TResult>)(holder.BoundDelegate ?? holder.BindDelegate((Func<T1, T2, T3, TResult>)new FuncJS<T1, T2, T3, TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler, arg3Marshaler, resMarshaler).InvokeJS));
        }

        // A callback without a Type is new, and the caller has to set its Invoke. Null when JS gets its own function back.
        private JSHostImplementation.DelegateCallback? SetDelegate(MarshalerKind kind, Delegate value, object? marshaler1 = null, object? marshaler2 = null, object? marshaler3 = null, object? marshaler4 = null)
        {
            var marshalers = new JSHostImplementation.DelegateMarshalers(marshaler1, marshaler2, marshaler3, marshaler4);
            if (TryGetProxy(value, ToJSContext, out JSFunctionProxy? proxy) && proxy.FittingMarshalers.AreSame(marshalers))
            {
                SetJSFunction(proxy);
                return null;
            }

            slot.Kind = kind;
            JSHostImplementation.DelegateCallback callback = ToJSContext.GetDelegateCallback(value, marshalers);
            // SAFETY: To be audited
            unsafe
            {
                slot.Value.GCHandle.Value = callback.GCHandle;
            }
            return callback;
        }

        // Called after ToJS by the code that knows the type of this slot, so that the same delegate gets the same JS function again.
        // Nothing breaks if it is not called, then the delegate gets a new JS function.
        internal void FinishDelegate(JSProxyContext ctx, JSMarshalerType type)
        {
            MarshalerKind kind = slot.Kind;
            if (type._kind == MarshalerKind.Task)
            {
                if (kind is MarshalerKind.Task or MarshalerKind.TaskPreCreated)
                {
                    // the result is marshaled later, by ResolvePromise
                    // SAFETY: To be audited
                    unsafe
                    {
                        ctx.SetTaskResultType(slot.Value.JSHandle.Value, type._result!);
                    }
                    return;
                }
                if (kind != MarshalerKind.TaskResolved)
                {
                    return;
                }
                // the result is in this slot, and its own kind was moved to ElementKind
                kind = slot.ElementKind;
                type = type._result!;
            }

            if (kind is MarshalerKind.Action or MarshalerKind.Function)
            {
                // SAFETY: To be audited
                unsafe
                {
                    nint gcHandle = slot.Value.GCHandle.Value;
                    var callback = (JSHostImplementation.DelegateCallback)((GCHandle)gcHandle).Target!;
                    if (ReferenceEquals(callback.Type, type))
                    {
                        return;
                    }
                    // the JS function can only be passed back when it still gets the values it expects
                    if (TryGetProxy(callback.Original, ctx, out JSFunctionProxy? proxy) && SameJSForm(proxy.Type, type))
                    {
                        if (callback.Type is null)
                        {
                            proxy.FittingMarshalers = callback.Marshalers;
                            ctx.ReleaseJSOwnedObjectByGCHandle(gcHandle);
                        }
                        SetJSFunction(proxy);
                    }
                    else
                    {
                        slot.Value.GCHandle.Value = ctx.FinishDelegate(callback, type);
                    }
                }
            }
        }

        private void SetJSFunction(JSFunctionProxy proxy)
        {
            // SAFETY: To be audited
            unsafe
            {
                slot.Value.JSHandle.Value = proxy.JSObject.JSHandle;
            }
            if (slot.Kind == MarshalerKind.TaskResolved)
            {
                slot.ElementKind = MarshalerKind.JSObject;
            }
            else
            {
                slot.Kind = MarshalerKind.JSObject;
            }
        }

        // True when the delegate is only a proxy of a JS function.
        private static bool TryGetProxy(Delegate value, JSProxyContext ctx, [NotNullWhen(true)] out JSFunctionProxy? proxy)
        {
            proxy = value.Target as JSFunctionProxy;
            // for a + b, Target is only the target of b
            return proxy is not null && value.HasSingleTarget
#if FEATURE_WASM_MANAGED_THREADS
                // the JSHandle means nothing to another worker
                && proxy.JSObject.ProxyContext == ctx
#endif
                ;
        }

        // Whether values look the same in JS for both types. Only valid when C# has already accepted the delegate as the
        // other type: on its own, this would also accept an Action<object> as an Action<int>.
        private static bool SameJSForm(JSMarshalerType? from, JSMarshalerType? to)
        {
            if (ReferenceEquals(from, to))
            {
                return true;
            }
            if (from is null || to is null)
            {
                return false;
            }
            if (HasNoFixedForm(from) || HasNoFixedForm(to))
            {
                return true;
            }
            return from._kind == to._kind
                && SameJSForm(from._result, to._result)
                && SameJSForm(from._arg1, to._arg1)
                && SameJSForm(from._arg2, to._arg2)
                && SameJSForm(from._arg3, to._arg3);

            // Object is any JS value. Void is the result of a plain Task, which nobody reads.
            static bool HasNoFixedForm(JSMarshalerType type) => type._kind is MarshalerKind.Object or MarshalerKind.Void;
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <param name="value">The value to be marshaled.</param>
        public void ToJS(Action? value)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Function, value) is { Type: null } callback)
            {
                callback.Invoke = Bind(value);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Action value) => (JSMarshalerArgument* arguments) =>
            {
                value.Invoke();
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T">The type of the marshaled argument of the Action.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Action.</param>
        public void ToJS<T>(Action<T>? value, ArgumentToManagedCallback<T> arg1Marshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Action, value, arg1Marshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, arg1Marshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Action<T> value, ArgumentToManagedCallback<T> arg1Marshaler) => (JSMarshalerArgument* arguments) =>
            {
                T arg1cs;
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument arg2 = ref arguments[3]; // set by JS caller
                    arg1Marshaler(ref arg2, out arg1cs);
                }
                value.Invoke(arg1cs);
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Action.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Action.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Action.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Action.</param>
        public void ToJS<T1, T2>(Action<T1, T2>? value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Action, value, arg1Marshaler, arg2Marshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, arg1Marshaler, arg2Marshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Action<T1, T2> value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler) => (JSMarshalerArgument* arguments) =>
            {
                T1 arg1cs;
                T2 arg2cs;
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    ref JSMarshalerArgument arg3 = ref arguments[4];// set by JS caller
                    arg1Marshaler(ref arg2, out arg1cs);
                    arg2Marshaler(ref arg3, out arg2cs);
                }
                value.Invoke(arg1cs, arg2cs);
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Action.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Action.</typeparam>
        /// <typeparam name="T3">The type of the marshaled argument of the Action.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Action.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Action.</param>
        /// <param name="arg3Marshaler">The generated callback which marshals the argument of the Action.</param>
        public void ToJS<T1, T2, T3>(Action<T1, T2, T3>? value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler, ArgumentToManagedCallback<T3> arg3Marshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Action, value, arg1Marshaler, arg2Marshaler, arg3Marshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, arg1Marshaler, arg2Marshaler, arg3Marshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Action<T1, T2, T3> value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler, ArgumentToManagedCallback<T3> arg3Marshaler) => (JSMarshalerArgument* arguments) =>
            {
                T1 arg1cs;
                T2 arg2cs;
                T3 arg3cs;
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    ref JSMarshalerArgument arg3 = ref arguments[4];// set by JS caller
                    ref JSMarshalerArgument arg4 = ref arguments[5];// set by JS caller
                    arg1Marshaler(ref arg2, out arg1cs);
                    arg2Marshaler(ref arg3, out arg2cs);
                    arg3Marshaler(ref arg4, out arg3cs);
                }
                value.Invoke(arg1cs, arg2cs, arg3cs);
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        public void ToJS<TResult>(Func<TResult>? value, ArgumentToJSCallback<TResult> resMarshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Function, value, resMarshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, resMarshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Func<TResult> value, ArgumentToJSCallback<TResult> resMarshaler) => (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    TResult resCs = value.Invoke();
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Func.</param>
        public void ToJS<T, TResult>(Func<T, TResult>? value, ArgumentToManagedCallback<T> arg1Marshaler, ArgumentToJSCallback<TResult> resMarshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Function, value, arg1Marshaler, resMarshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, arg1Marshaler, resMarshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Func<T, TResult> value, ArgumentToManagedCallback<T> arg1Marshaler, ArgumentToJSCallback<TResult> resMarshaler) => (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    arg1Marshaler(ref arg2, out T arg1cs);
                    TResult resCs = value.Invoke(arg1cs);
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Func.</param>
        public void ToJS<T1, T2, TResult>(Func<T1, T2, TResult>? value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler, ArgumentToJSCallback<TResult> resMarshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Function, value, arg1Marshaler, arg2Marshaler, resMarshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, arg1Marshaler, arg2Marshaler, resMarshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Func<T1, T2, TResult> value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler, ArgumentToJSCallback<TResult> resMarshaler) => (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    ref JSMarshalerArgument arg3 = ref arguments[4];// set by JS caller
                    arg1Marshaler(ref arg2, out T1 arg1cs);
                    arg2Marshaler(ref arg3, out T2 arg2cs);
                    TResult resCs = value.Invoke(arg1cs, arg2cs);
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
        }

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <typeparam name="T1">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="T2">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="T3">The type of the marshaled argument of the Func.</typeparam>
        /// <typeparam name="TResult">Type of marshaled result of the Func.</typeparam>
        /// <param name="value">The value to be marshaled.</param>
        /// <param name="resMarshaler">The generated callback which marshals the result of the Func.</param>
        /// <param name="arg1Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="arg2Marshaler">The generated callback which marshals the argument of the Func.</param>
        /// <param name="arg3Marshaler">The generated callback which marshals the argument of the Func.</param>
        public void ToJS<T1, T2, T3, TResult>(Func<T1, T2, T3, TResult>? value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler, ArgumentToManagedCallback<T3> arg3Marshaler, ArgumentToJSCallback<TResult> resMarshaler)
        {
            if (value == null)
            {
                slot.Kind = MarshalerKind.None;
                return;
            }
            if (SetDelegate(MarshalerKind.Function, value, arg1Marshaler, arg2Marshaler, arg3Marshaler, resMarshaler) is { Type: null } callback)
            {
                callback.Invoke = Bind(value, arg1Marshaler, arg2Marshaler, arg3Marshaler, resMarshaler);
            }

            // Not inlined above, because C# allocates the closure at the start of the method that has the lambda.
            static JSHostImplementation.ToManagedCallback Bind(Func<T1, T2, T3, TResult> value, ArgumentToManagedCallback<T1> arg1Marshaler, ArgumentToManagedCallback<T2> arg2Marshaler, ArgumentToManagedCallback<T3> arg3Marshaler, ArgumentToJSCallback<TResult> resMarshaler) => (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    ref JSMarshalerArgument arg3 = ref arguments[4];// set by JS caller
                    ref JSMarshalerArgument arg4 = ref arguments[5];// set by JS caller
                    arg1Marshaler(ref arg2, out T1 arg1cs);
                    arg2Marshaler(ref arg3, out T2 arg2cs);
                    arg3Marshaler(ref arg4, out T3 arg3cs);
                    TResult resCs = value.Invoke(arg1cs, arg2cs, arg3cs);
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
        }
    }
}
