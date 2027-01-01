// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Threading.Tasks;

namespace System.Runtime.InteropServices.JavaScript.Tests
{
    // JS keeps the functions of a test in a list. AddX passes a delegate to JS, which appends the function it gets.
    // GetX returns the function at an index to C#. The suffix is the signature, so one delegate can cross under several of them.
    public partial class JSDelegateIdentityTest
    {
        [JSImport("identityReset", Utils.TestHelperModule)]
        internal static partial void Reset();

        // the number of different functions in the list
        [JSImport("identityDistinct", Utils.TestHelperModule)]
        internal static partial int Distinct();

        [JSImport("identitySame", Utils.TestHelperModule)]
        private static partial bool SameFunction(int index1, int index2);

        // appends a JS function that logs its argument and returns the named value
        [JSImport("identityAddRecorder", Utils.TestHelperModule)]
        internal static partial void AddRecorder(string? resultName);

        // appends a JS function that appends its argument to the list
        [JSImport("identityAddCollector", Utils.TestHelperModule)]
        private static partial void AddCollector();

        // appends a JS function that returns the function at the index
        [JSImport("identityAddProvider", Utils.TestHelperModule)]
        private static partial void AddProvider(int index);

        [JSImport("identityAddKind", Utils.TestHelperModule)]
        private static partial void AddKind(string kind);

        [JSImport("identityLog", Utils.TestHelperModule)]
        private static partial string Log();

        // calls the function at the index with the named value, and describes the result
        [JSImport("identityCall", Utils.TestHelperModule)]
        private static partial string Call(int index, string? valueName);

        // like Call, but the named value is the argument at argumentIndex, after ones
        [JSImport("identityCallAt", Utils.TestHelperModule)]
        private static partial void CallAt(int index, int argumentIndex, string valueName);

        [JSImport("identityCallAsync", Utils.TestHelperModule)]
        private static partial Task<string> CallAsync(int index);

        // calls the function at the index with another function of the list
        [JSImport("identityCallWithFunction", Utils.TestHelperModule)]
        private static partial void CallWithFunction(int index, int argumentIndex);

        // calls the function at the index and appends the function it returns
        [JSImport("identityCallAndAdd", Utils.TestHelperModule)]
        private static partial void CallAndAdd(int index);

        [JSImport("identityCallAndAddAsync", Utils.TestHelperModule)]
        private static partial Task CallAndAddAsync(int index);

        // calls an export of this class with the function at the index, or null for -1, and appends the function it returns, if any
        [JSImport("identityCallExport", Utils.TestHelperModule)]
        private static partial void CallExport(string name, int index);

        [JSImport("identityCallExportTwice", Utils.TestHelperModule)]
        private static partial void CallExportWithTwo(string name, int index);

        [JSImport("identityCallExportAsync", Utils.TestHelperModule)]
        private static partial Task CallExportAsync(string name);

        [JSImport("identityDispose", Utils.TestHelperModule)]
        private static partial void Dispose(int index);

        // like the listeners of a DOM event: adding one twice registers it once
        [JSImport("identityAddListener", Utils.TestHelperModule)]
        internal static partial void AddListener([JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> listener);

        [JSImport("identityRemoveListener", Utils.TestHelperModule)]
        private static partial void RemoveListener([JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> listener);

        [JSImport("identityDispatch", Utils.TestHelperModule)]
        private static partial void Dispatch(int value);

        // the JS function ignores the number, which only has to fail to convert
        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionIntWithNumber([JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> value, [JSMarshalAs<JSType.Number>] long number);

        #region All shapes

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddAction([JSMarshalAs<JSType.Function>] Action value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function>]
        private static partial Action GetAction(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        internal static partial void AddActionInt([JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        internal static partial Action<int> GetActionInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionInt2([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<int, int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>]
        private static partial Action<int, int> GetActionInt2(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionInt3([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Action<int, int, int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>]
        private static partial Action<int, int, int> GetActionInt3(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncInt([JSMarshalAs<JSType.Function<JSType.Number>>] Func<int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        private static partial Func<int> GetFuncInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncInt2([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Func<int, int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>]
        private static partial Func<int, int> GetFuncInt2(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncInt3([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Func<int, int, int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>]
        private static partial Func<int, int, int> GetFuncInt3(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncInt4([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number, JSType.Number>>] Func<int, int, int, int> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number, JSType.Number>>]
        private static partial Func<int, int, int, int> GetFuncInt4(int index);

        // the exports below keep what they receive in s_received, and return s_result
        private static readonly List<Delegate?> s_received = new();
        private static Delegate? s_result;

        private static T Swap<T>(T value) where T : Delegate
        {
            s_received.Add(value);
            return (T)s_result!;
        }

        [JSExport]
        [return: JSMarshalAs<JSType.Function>]
        internal static Action SwapAction([JSMarshalAs<JSType.Function>] Action value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        internal static Action<int> SwapActionInt([JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>]
        internal static Action<int, int> SwapActionInt2([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<int, int> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>]
        internal static Action<int, int, int> SwapActionInt3([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Action<int, int, int> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        internal static Func<int> SwapFuncInt([JSMarshalAs<JSType.Function<JSType.Number>>] Func<int> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>]
        internal static Func<int, int> SwapFuncInt2([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Func<int, int> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>]
        internal static Func<int, int, int> SwapFuncInt3([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Func<int, int, int> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number, JSType.Number>>]
        internal static Func<int, int, int, int> SwapFuncInt4([JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number, JSType.Number>>] Func<int, int, int, int> value) => Swap(value);

        #endregion

        #region Number and BigInt

        [JSImport("identityAdd", Utils.TestHelperModule)]
        internal static partial void AddActionLongNumber([JSMarshalAs<JSType.Function<JSType.Number>>] Action<long> value);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        internal static partial void AddActionLongBigInt([JSMarshalAs<JSType.Function<JSType.BigInt>>] Action<long> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        internal static partial Action<long> GetActionLongNumber(int index);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.BigInt>>]
        internal static partial Action<long> GetActionLongBigInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncLongNumber([JSMarshalAs<JSType.Function<JSType.Number>>] Func<long> value);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncLongBigInt([JSMarshalAs<JSType.Function<JSType.BigInt>>] Func<long> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        private static partial Func<long> GetFuncLongNumber(int index);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.BigInt>>]
        private static partial Func<long> GetFuncLongBigInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionNullableLongNumber([JSMarshalAs<JSType.Function<JSType.Number>>] Action<long?> value);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionNullableLongBigInt([JSMarshalAs<JSType.Function<JSType.BigInt>>] Action<long?> value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        internal static Action<long> SwapActionLongNumber([JSMarshalAs<JSType.Function<JSType.Number>>] Action<long> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.BigInt>>]
        internal static Action<long> SwapActionLongBigInt([JSMarshalAs<JSType.Function<JSType.BigInt>>] Action<long> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        internal static Func<long> SwapFuncLongNumber([JSMarshalAs<JSType.Function<JSType.Number>>] Func<long> value) => Swap(value);

        [JSExport]
        [return: JSMarshalAs<JSType.Function<JSType.BigInt>>]
        internal static Func<long> SwapFuncLongBigInt([JSMarshalAs<JSType.Function<JSType.BigInt>>] Func<long> value) => Swap(value);

        private static readonly JSMarshalerArgument.ArgumentToManagedCallback<int> s_toInt = static (ref JSMarshalerArgument arg, out int value) => arg.ToManaged(out value);
        private static readonly JSMarshalerArgument.ArgumentToManagedCallback<long> s_numberToLong = static (ref JSMarshalerArgument arg, out long value) => arg.ToManaged(out value);
        private static readonly JSMarshalerArgument.ArgumentToManagedCallback<long> s_bigIntToLong = static (ref JSMarshalerArgument arg, out long value) => arg.ToManagedBig(out value);
        private static readonly JSMarshalerArgument.ArgumentToJSCallback<int> s_fromInt = static (ref JSMarshalerArgument arg, int value) => arg.ToJS(value);

        // what the generator does for AddX, but with marshalers that are shared between the signatures
        private static void AddWithSharedMarshalers(Delegate value, bool asBigInt)
        {
            JSMarshalerType intType = JSMarshalerType.Int32;
            JSMarshalerType longType = asBigInt ? JSMarshalerType.BigInt64 : JSMarshalerType.Int52;
            JSMarshalerArgument.ArgumentToManagedCallback<long> toLong = asBigInt ? s_bigIntToLong : s_numberToLong;

            Span<JSMarshalerArgument> arguments = stackalloc JSMarshalerArgument[3];
            arguments[0].Initialize();
            arguments[1].Initialize();
            JSMarshalerType type;
            switch (value)
            {
                case Action<int, long> action:
                    type = JSMarshalerType.Action(intType, longType);
                    arguments[2].ToJS(action, s_toInt, toLong);
                    break;
                case Action<int, int, long> action:
                    type = JSMarshalerType.Action(intType, intType, longType);
                    arguments[2].ToJS(action, s_toInt, s_toInt, toLong);
                    break;
                case Func<long, int> func:
                    type = JSMarshalerType.Function(longType, intType);
                    arguments[2].ToJS(func, toLong, s_fromInt);
                    break;
                case Func<int, long, int> func:
                    type = JSMarshalerType.Function(intType, longType, intType);
                    arguments[2].ToJS(func, s_toInt, toLong, s_fromInt);
                    break;
                case Func<int, int, long, int> func:
                    type = JSMarshalerType.Function(intType, intType, longType, intType);
                    arguments[2].ToJS(func, s_toInt, s_toInt, toLong, s_fromInt);
                    break;
                default:
                    throw new ArgumentException(value.GetType().ToString());
            }
            JSFunctionBinding.InvokeJS(JSFunctionBinding.BindJSFunction("identityAdd", Utils.TestHelperModule, [JSMarshalerType.Void, type]), arguments);
        }

        [JSExport]
        internal static void ReceiveTwoActionsLongBigInt([JSMarshalAs<JSType.Function<JSType.BigInt>>] Action<long> value1, [JSMarshalAs<JSType.Function<JSType.BigInt>>] Action<long> value2)
        {
            s_received.Add(value1);
            s_received.Add(value2);
        }

        #endregion

        #region Other types

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionDouble([JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Number>>]
        private static partial Action<double> GetActionDouble(int index);

        [JSExport]
        internal static void ReceiveTwoActionsDouble([JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> value1, [JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> value2)
        {
            s_received.Add(value1);
            s_received.Add(value2);
        }

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionObject([JSMarshalAs<JSType.Function<JSType.Any>>] Action<object> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Any>>]
        private static partial Action<object> GetActionObject(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionString([JSMarshalAs<JSType.Function<JSType.String>>] Action<string> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.String>>]
        private static partial Action<string> GetActionString(int index);

        [JSImport("identityGet", Utils.TestHelperModule)]
        private static partial JSObject GetJSObject(int index);

        #endregion

        #region Nested types

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncTask([JSMarshalAs<JSType.Function<JSType.Promise<JSType.Void>>>] Func<Task> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Promise<JSType.Void>>>]
        private static partial Func<Task> GetFuncTask(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncTaskString([JSMarshalAs<JSType.Function<JSType.Promise<JSType.String>>>] Func<Task<string>> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Promise<JSType.String>>>]
        private static partial Func<Task<string>> GetFuncTaskString(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionTaskString([JSMarshalAs<JSType.Function<JSType.Promise<JSType.String>>>] Action<Task<string>> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Promise<JSType.Void>>>]
        private static partial Action<Task> GetActionTask(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncObject([JSMarshalAs<JSType.Function<JSType.Any>>] Func<object> value);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncTaskLongNumber([JSMarshalAs<JSType.Function<JSType.Promise<JSType.Number>>>] Func<Task<long>> value);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncTaskLongBigInt([JSMarshalAs<JSType.Function<JSType.Promise<JSType.BigInt>>>] Func<Task<long>> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Promise<JSType.BigInt>>>]
        private static partial Func<Task<long>> GetFuncTaskLongBigInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionActionLongNumber([JSMarshalAs<JSType.Function<JSType.Function<JSType.Number>>>] Action<Action<long>> value);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddActionActionLongBigInt([JSMarshalAs<JSType.Function<JSType.Function<JSType.BigInt>>>] Action<Action<long>> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Function<JSType.BigInt>>>]
        private static partial Action<Action<long>> GetActionActionLongBigInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncActionInt([JSMarshalAs<JSType.Function<JSType.Function<JSType.Number>>>] Func<Action<int>> value);

        [JSImport("identityGet", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Function<JSType.Function<JSType.Number>>>]
        private static partial Func<Action<int>> GetFuncActionInt(int index);

        [JSImport("identityAdd", Utils.TestHelperModule)]
        private static partial void AddFuncTaskActionInt([JSMarshalAs<JSType.Function<JSType.Promise<JSType.Function<JSType.Number>>>>] Func<Task<Action<int>>> value);

        // appends the function when the promise resolves
        [JSImport("identityAddAsync", Utils.TestHelperModule)]
        private static partial Task AddTaskActionLongNumber([JSMarshalAs<JSType.Promise<JSType.Function<JSType.Number>>>] Task<Action<long>> value);

        [JSImport("identityAddAsync", Utils.TestHelperModule)]
        private static partial Task AddTaskActionLongBigInt([JSMarshalAs<JSType.Promise<JSType.Function<JSType.BigInt>>>] Task<Action<long>> value);

        // resolves right away when delayMs is 0
        [JSImport("identityGetAsync", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Promise<JSType.Function<JSType.Number>>>]
        private static partial Task<Action<long>> GetTaskActionLongNumber(int index, int delayMs);

        [JSImport("identityGetAsync", Utils.TestHelperModule)]
        [return: JSMarshalAs<JSType.Promise<JSType.Function<JSType.BigInt>>>]
        private static partial Task<Action<long>> GetTaskActionLongBigInt(int index, int delayMs);

        [JSExport]
        [return: JSMarshalAs<JSType.Promise<JSType.Function<JSType.Number>>>]
        internal static Task<Action<int>> ReturnCompletedTaskActionInt() => Task.FromResult((Action<int>)s_result!);

        [JSExport]
        [return: JSMarshalAs<JSType.Promise<JSType.Function<JSType.Number>>>]
        internal static async Task<Action<int>> ReturnPendingTaskActionInt()
        {
            await Task.Delay(1);
            return (Action<int>)s_result!;
        }

        #endregion
    }
}
