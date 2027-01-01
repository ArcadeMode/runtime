// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Versioning;

namespace System.Runtime.InteropServices.JavaScript
{
    /// <summary>
    /// Represents type metadata about the marshaller that are necessary for marshalling function arguments.
    /// This API is used by the JSImport code generator and should not be used by developers in source code.
    /// </summary>
    [SupportedOSPlatform("browser")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class JSMarshalerType
    {
        // Every distinct type tree has one shared instance, so a type can be compared by reference or by its SignatureId.
        // This has to be declared before the static properties, because their initializers use it.
        private static readonly Dictionary<TypeKey, JSMarshalerType> s_types = new();
        // s_typesById[id - 1]
        private static readonly List<JSMarshalerType> s_typesById = new();

        // Identifies the type tree, also on the JS side. It depends on the order in which methods are bound, so it differs between runs.
        internal readonly ushort SignatureId;
        // A node of the type tree: its own marshaler type and its children, in the roles the signature keeps them.
        internal readonly MarshalerKind _kind;
        // Task result, Func result, or Nullable underlying type
        internal readonly JSMarshalerType? _result;
        // array, span or segment element, or delegate argument 1
        internal readonly JSMarshalerType? _arg1;
        internal readonly JSMarshalerType? _arg2;
        internal readonly JSMarshalerType? _arg3;
        // True for a delegate and for a Task of one. Calls without them can skip JSMarshalerArgument.FinishDelegate.
        internal readonly bool HasDelegate;
        internal readonly bool HasDelegateArgument;

        private JSMarshalerType(ushort signatureId, MarshalerKind kind, JSMarshalerType? result, JSMarshalerType? arg1, JSMarshalerType? arg2, JSMarshalerType? arg3)
        {
            SignatureId = signatureId;
            _kind = kind;
            _result = result;
            _arg1 = arg1;
            _arg2 = arg2;
            _arg3 = arg3;
            HasDelegate = kind is MarshalerKind.Action or MarshalerKind.Function || (kind == MarshalerKind.Task && result!.HasDelegate);
            HasDelegateArgument = arg1 is { HasDelegate: true } || arg2 is { HasDelegate: true } || arg3 is { HasDelegate: true };
        }

        // The children are signature ids, and 0 is no child. A child's id stands for its whole subtree, so this identifies the whole tree.
        private readonly record struct TypeKey(MarshalerKind Kind, ushort Result, ushort Arg1, ushort Arg2, ushort Arg3);

        private static JSMarshalerType Intern(MarshalerKind kind, JSMarshalerType? result = null, JSMarshalerType? arg1 = null, JSMarshalerType? arg2 = null, JSMarshalerType? arg3 = null)
        {
            var key = new TypeKey(kind, IdOf(result), IdOf(arg1), IdOf(arg2), IdOf(arg3));
#if FEATURE_WASM_MANAGED_THREADS
            lock (s_types)
#endif
            {
                if (!s_types.TryGetValue(key, out JSMarshalerType? type))
                {
                    // checked, so that running out of ids throws instead of giving two types the same one
                    ushort signatureId = checked((ushort)(s_types.Count + 1));
                    type = new JSMarshalerType(signatureId, kind, result, arg1, arg2, arg3);
                    s_types.Add(key, type);
                    s_typesById.Add(type);
                }
                return type;
            }

            static ushort IdOf(JSMarshalerType? type) => type?.SignatureId ?? 0;
        }

        internal static JSMarshalerType FromId(ushort signatureId)
        {
#if FEATURE_WASM_MANAGED_THREADS
            lock (s_types)
#endif
            {
                return s_typesById[signatureId - 1];
            }
        }

        /// <summary>
        /// Marshaling validates that the JavaScript function returned undefined value.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Void { get; } = Intern(MarshalerKind.Void);

        /// <summary>
        /// Marshaling ignores result of the JavaScript function.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Discard { get; } = Intern(MarshalerKind.Discard);

        /// <summary>
        /// Dispatches the call asynchronously and doesn't wait for result.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType DiscardNoWait { get; } = Intern(MarshalerKind.DiscardNoWait);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Boolean">Boolean</see> type.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Boolean { get; } = Intern(MarshalerKind.Boolean);

        /// <summary>
        /// Marshal as JavaScript Number via <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Uint8Array">Uint8Array</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Byte { get; } = Intern(MarshalerKind.Byte);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/String">String</see> one character long.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Char { get; } = Intern(MarshalerKind.Char);

        /// <summary>
        /// Marshal as JavaScript Number via <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Int16Array">Int16Array</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Int16 { get; } = Intern(MarshalerKind.Int16);


        /// <summary>
        /// Marshal as JavaScript Number via <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Int32Array">Int32Array</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Int32 { get; } = Intern(MarshalerKind.Int32);

        /// <summary>
        /// Marshal as JavaScript Number within -9007199254740991 and 9007199254740991 range.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Int52 { get; } = Intern(MarshalerKind.Int52);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/BigInt">BigInt</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType BigInt64 { get; } = Intern(MarshalerKind.BigInt64);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Number">Number</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Double { get; } = Intern(MarshalerKind.Double);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Number">Number</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Single { get; } = Intern(MarshalerKind.Single);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Number">Number</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType IntPtr { get; } = Intern(MarshalerKind.IntPtr);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Object">Object</see> or its JSObject proxy on managed side.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType JSObject { get; } = Intern(MarshalerKind.JSObject);

        /// <summary>
        /// Dynamic marshal as best fit. For <see cref="object"/> maps to ManagedObject proxy on JavaScript side.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Object { get; } = Intern(MarshalerKind.Object);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/String">String</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType String { get; } = Intern(MarshalerKind.String);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Error">Error</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Exception { get; } = Intern(MarshalerKind.Exception);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Date">Date</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType DateTime { get; } = Intern(MarshalerKind.DateTime);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Date">Date</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType DateTimeOffset { get; } = Intern(MarshalerKind.DateTimeOffset);

        /// <summary>
        /// Marshal as JavaScript underlying primitive type.
        /// </summary>
        /// <param name="primitive">Underlying primitive type.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Nullable(JSMarshalerType primitive)
        {
            CheckNullable(primitive);
            return Intern(MarshalerKind.Nullable, result: primitive);
        }

        // a plain Task has the result type Void, so JS binds its result like that of any other Task
        private static JSMarshalerType _task { get; } = Intern(MarshalerKind.Task, result: Void);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Promise">Promise</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Task()
        {
            return _task;
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Promise">Promise</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        /// <param name="result">Metadata about the type of the <see cref="System.Threading.Tasks.Task"/> result value.</param>
        public static JSMarshalerType Task(JSMarshalerType result)
        {
            CheckTask(result);
            return Intern(MarshalerKind.Task, result: result);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Array">Array</see>.
        /// </summary>
        /// <param name="element">Metadata about the type of the array element.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Array(JSMarshalerType element)
        {
            CheckArray(element);
            return Intern(MarshalerKind.Array, arg1: element);
        }

        /// <summary>
        /// Marshal as instance of ArraySegment class on JavaScript side.
        /// </summary>
        /// <remarks>
        /// ArraySegment will hold <see cref="GCHandleType.Pinned"/> to underlying array until disposed or garbage collected on JS side.
        /// </remarks>
        /// <param name="element">Metadata about the type of the array element.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType ArraySegment(JSMarshalerType element)
        {
            CheckArraySegment(element);
            return Intern(MarshalerKind.ArraySegment, arg1: element);
        }

        /// <summary>
        /// Marshal as instance of Span class on JavaScript side.
        /// </summary>
        /// <remarks>Marshaler is not pinning the data, caller is responsible for doing that.</remarks>
        /// <param name="element">Metadata about the type of the span element.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Span(JSMarshalerType element)
        {
            CheckArraySegment(element);
            return Intern(MarshalerKind.Span, arg1: element);
        }

        private static JSMarshalerType _action { get; } = Intern(MarshalerKind.Action);

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Action()
        {
            return _action;
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="arg1">Metadata about the type of the first argument of the <see cref="System.Action{T1}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Action(JSMarshalerType arg1)
        {
            CheckDelegateArgument(arg1);
            return Intern(MarshalerKind.Action, arg1: arg1);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="arg1">Metadata about the type of the first argument of the <see cref="System.Action{T1,T2}"/>.</param>
        /// <param name="arg2">Metadata about the type of the second argument of the <see cref="System.Action{T1,T2}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Action(JSMarshalerType arg1, JSMarshalerType arg2)
        {
            CheckDelegateArgument(arg1);
            CheckDelegateArgument(arg2);
            return Intern(MarshalerKind.Action, arg1: arg1, arg2: arg2);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="arg1">Metadata about the type of the first argument of the <see cref="System.Action{T1,T2,T3}"/>.</param>
        /// <param name="arg2">Metadata about the type of the second argument of the <see cref="System.Action{T1,T2,T3}"/>.</param>
        /// <param name="arg3">Metadata about the type of the third argument of the <see cref="System.Action{T1,T2,T3}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Action(JSMarshalerType arg1, JSMarshalerType arg2, JSMarshalerType arg3)
        {
            CheckDelegateArgument(arg1);
            CheckDelegateArgument(arg2);
            CheckDelegateArgument(arg3);
            return Intern(MarshalerKind.Action, arg1: arg1, arg2: arg2, arg3: arg3);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="result">Metadata about the type of the result of the <see cref="System.Func{TRes}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Function(JSMarshalerType result)
        {
            CheckDelegateArgument(result);
            return Intern(MarshalerKind.Function, result: result);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="arg1">Metadata about the type of the first argument of the <see cref="System.Func{TRes,T1}"/>.</param>
        /// <param name="result">Metadata about the type of the result of the <see cref="System.Func{TRes,T1}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Function(JSMarshalerType arg1, JSMarshalerType result)
        {
            CheckDelegateArgument(arg1);
            CheckDelegateArgument(result);
            return Intern(MarshalerKind.Function, result: result, arg1: arg1);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="arg1">Metadata about the type of the first argument of the <see cref="System.Func{TRes,T1,T2}"/>.</param>
        /// <param name="arg2">Metadata about the type of the second argument of the <see cref="System.Func{TRes,T1,T2}"/>.</param>
        /// <param name="result">Metadata about the type of the result of the <see cref="System.Func{TRes,T1,T2}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Function(JSMarshalerType arg1, JSMarshalerType arg2, JSMarshalerType result)
        {
            CheckDelegateArgument(arg1);
            CheckDelegateArgument(arg2);
            CheckDelegateArgument(result);
            return Intern(MarshalerKind.Function, result: result, arg1: arg1, arg2: arg2);
        }

        /// <summary>
        /// Marshal as JavaScript <see href="https://developer.mozilla.org/docs/Web/JavaScript/Reference/Global_Objects/Function">Function</see>.
        /// </summary>
        /// <param name="arg1">Metadata about the type of the first argument of the <see cref="System.Func{TRes,T1,T2,T3}"/>.</param>
        /// <param name="arg2">Metadata about the type of the second argument of the <see cref="System.Func{TRes,T1,T2,T3}"/>.</param>
        /// <param name="arg3">Metadata about the type of the third argument of the <see cref="System.Func{TRes,T1,T2,T3}"/>.</param>
        /// <param name="result">Metadata about the type of the result of the <see cref="System.Func{TRes,T1,T2,T3}"/>.</param>
        /// <returns>The marshaler metadata.</returns>
        public static JSMarshalerType Function(JSMarshalerType arg1, JSMarshalerType arg2, JSMarshalerType arg3, JSMarshalerType result)
        {
            CheckDelegateArgument(arg1);
            CheckDelegateArgument(arg2);
            CheckDelegateArgument(arg3);
            CheckDelegateArgument(result);
            return Intern(MarshalerKind.Function, result: result, arg1: arg1, arg2: arg2, arg3: arg3);
        }

        internal static void CheckNullable(JSMarshalerType underlyingType)
        {
            MarshalerKind underlying = underlyingType._kind;
            if (underlying == MarshalerKind.Boolean
                || underlying == MarshalerKind.Byte
                || underlying == MarshalerKind.Int16
                || underlying == MarshalerKind.Int32
                || underlying == MarshalerKind.BigInt64
                || underlying == MarshalerKind.Int52
                || underlying == MarshalerKind.IntPtr
                || underlying == MarshalerKind.Double
                || underlying == MarshalerKind.Single
                || underlying == MarshalerKind.Char
                || underlying == MarshalerKind.DateTime
                || underlying == MarshalerKind.DateTimeOffset
                ) return;
            throw new ArgumentException(SR.Format(SR.UnsupportedNullableType, underlying), nameof(underlyingType));
        }

        internal static void CheckArray(JSMarshalerType underlyingType)
        {
            MarshalerKind underlying = underlyingType._kind;
            if (underlying == MarshalerKind.Byte
                || underlying == MarshalerKind.Int32
                || underlying == MarshalerKind.Double
                || underlying == MarshalerKind.Single
                || underlying == MarshalerKind.String
                || underlying == MarshalerKind.Object
                || underlying == MarshalerKind.JSObject
                ) return;
            throw new ArgumentException(SR.Format(SR.UnsupportedElementType, underlying), nameof(underlyingType));
        }

        internal static void CheckArraySegment(JSMarshalerType underlyingType)
        {
            MarshalerKind underlying = underlyingType._kind;
            if (underlying == MarshalerKind.Byte
                || underlying == MarshalerKind.Int32
                || underlying == MarshalerKind.Double
                || underlying == MarshalerKind.Single
                ) return;
            throw new ArgumentException(SR.Format(SR.UnsupportedElementType, underlying), nameof(underlyingType));
        }

        // The checks are structural: the children were checked when they were created, and each check rejects only
        // what can't work. Whether a converter exists in a given direction is checked when JS binds the signature.
        // Which combinations users can write is decided by the generator.

        internal static void CheckTask(JSMarshalerType underlyingType)
        {
            MarshalerKind underlying = underlyingType._kind;
            // JS flattens a promise of a promise, so Task<Task<T>> can't round-trip.
            // A Span can't be a type argument.
            if (underlying == MarshalerKind.Task
                || underlying == MarshalerKind.Span
                )
            {
                throw new ArgumentException(SR.Format(SR.UnsupportedTaskResultType, underlying), nameof(underlyingType));
            }
        }

        internal static void CheckDelegateArgument(JSMarshalerType underlyingType)
        {
            MarshalerKind underlying = underlyingType._kind;
            // A Span can't be a type argument. A Task is allowed: an async callback.
            if (underlying == MarshalerKind.Span)
            {
                throw new ArgumentException(SR.Format(SR.UnsupportedTaskResultType, underlying), nameof(underlyingType));
            }
        }
    }
}
