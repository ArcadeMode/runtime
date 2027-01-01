// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Runtime.InteropServices.JavaScript
{
    public partial struct JSMarshalerArgument
    {
        // The target of the delegate that C# gets for a JS function.
        private abstract class JSFunctionProxy(JSObject holder, JSMarshalerType type)
        {
            protected readonly JSObject JSObject = holder;
            private readonly JSMarshalerType Type = type;

            protected void InvokeJSFunction(Span<JSMarshalerArgument> arguments)
            {
                if (Type.HasDelegateArgument)
                {
                    FinishDelegate(arguments, 2, Type._arg1);
                    FinishDelegate(arguments, 3, Type._arg2);
                    FinishDelegate(arguments, 4, Type._arg3);
                }
                JSFunctionBinding.InvokeJSFunction(JSObject, arguments);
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

        /// <summary>
        /// Implementation of the argument marshaling.
        /// It's used by JSImport code generator and should not be used by developers in source code.
        /// </summary>
        /// <param name="value">The value to be marshaled.</param>
        public void ToManaged(out Action? value)
        {
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new ActionJS(holder, JSMarshalerType.FromId(slot.SignatureId)).InvokeJS;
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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new ActionJS<T>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler).InvokeJS;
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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new ActionJS<T1, T2>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler).InvokeJS;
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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new ActionJS<T1, T2, T3>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler, arg3Marshaler).InvokeJS;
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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new FuncJS<TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), resMarshaler).InvokeJS;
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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new FuncJS<T, TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, resMarshaler).InvokeJS;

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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }

            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new FuncJS<T1, T2, TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler, resMarshaler).InvokeJS;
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
            if (slot.Kind == MarshalerKind.None)
            {
                value = null;
                return;
            }
            var ctx = ToManagedContext;
            JSObject? holder;
            // SAFETY: To be audited
            unsafe
            {
                holder = ctx.CreateCSOwnedProxy(slot.Value.JSHandle.Value);
            }
            value = new FuncJS<T1, T2, T3, TResult>(holder, JSMarshalerType.FromId(slot.SignatureId), arg1Marshaler, arg2Marshaler, arg3Marshaler, resMarshaler).InvokeJS;
        }

        private void SetDelegate(MarshalerKind kind, Delegate value, JSHostImplementation.ToManagedCallback invoke)
        {
            slot.Kind = kind;
            var ctx = ToJSContext;
            // SAFETY: To be audited
            unsafe
            {
                slot.Value.GCHandle.Value = ctx.GetJSOwnedObjectGCHandle(new JSHostImplementation.DelegateCallback(value, invoke));
            }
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
                    slot.Value.GCHandle.Value = ctx.FinishDelegate(slot.Value.GCHandle.Value, type);
                }
            }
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
            Action cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
            {
                cpy.Invoke();
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Function, value, cb);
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
            Action<T> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
            {
                T arg1cs;
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument arg2 = ref arguments[3]; // set by JS caller
                    arg1Marshaler(ref arg2, out arg1cs);
                }
                cpy.Invoke(arg1cs);
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Action, value, cb);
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
            Action<T1, T2> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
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
                cpy.Invoke(arg1cs, arg2cs);
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Action, value, cb);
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
            Action<T1, T2, T3> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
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
                cpy.Invoke(arg1cs, arg2cs, arg3cs);
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Action, value, cb);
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
            Func<TResult> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    TResult resCs = cpy.Invoke();
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Function, value, cb);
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
            Func<T, TResult> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    arg1Marshaler(ref arg2, out T arg1cs);
                    TResult resCs = cpy.Invoke(arg1cs);
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Function, value, cb);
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
            Func<T1, T2, TResult> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
            {
                // SAFETY: To be audited
                unsafe
                {
                    ref JSMarshalerArgument res = ref arguments[1];
                    ref JSMarshalerArgument arg2 = ref arguments[3];// set by JS caller
                    ref JSMarshalerArgument arg3 = ref arguments[4];// set by JS caller
                    arg1Marshaler(ref arg2, out T1 arg1cs);
                    arg2Marshaler(ref arg3, out T2 arg2cs);
                    TResult resCs = cpy.Invoke(arg1cs, arg2cs);
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Function, value, cb);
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
            Func<T1, T2, T3, TResult> cpy = value;
            JSHostImplementation.ToManagedCallback cb = (JSMarshalerArgument* arguments) =>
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
                    TResult resCs = cpy.Invoke(arg1cs, arg2cs, arg3cs);
                    resMarshaler(ref res, resCs);
                }
                // eventual exception is handled by C# caller
            };
            SetDelegate(MarshalerKind.Function, value, cb);
        }
    }
}
