// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JavaScriptLibrary;
using Xunit;

namespace System.Runtime.InteropServices.JavaScript.Tests
{
    // Delegates and JS functions that cross the boundary more than once.
    [ConditionalClass(typeof(PlatformDetection), nameof(PlatformDetection.IsNotMultithreadingSupported))]
    public partial class JSDelegateIdentityTest : JSInteropTestBase, IAsyncLifetime
    {
        public new async Task InitializeAsync()
        {
            await base.InitializeAsync();
            Reset();
            s_received.Clear();
            s_result = null;
        }

        #region The same value twice

        private sealed record Shape(Delegate Sample, Action<Delegate> Add, Func<int, Delegate> Get, string ExportName);

        private static readonly Dictionary<string, Shape> s_shapes = new()
        {
            ["Action"] = new(() => { }, value => AddAction((Action)value), GetAction, nameof(SwapAction)),
            ["Action<int>"] = new((int a) => { }, value => AddActionInt((Action<int>)value), GetActionInt, nameof(SwapActionInt)),
            ["Action<int, int>"] = new((int a, int b) => { }, value => AddActionInt2((Action<int, int>)value), GetActionInt2, nameof(SwapActionInt2)),
            ["Action<int, int, int>"] = new((int a, int b, int c) => { }, value => AddActionInt3((Action<int, int, int>)value), GetActionInt3, nameof(SwapActionInt3)),
            ["Func<int>"] = new(() => 1, value => AddFuncInt((Func<int>)value), GetFuncInt, nameof(SwapFuncInt)),
            ["Func<int, int>"] = new((int a) => a, value => AddFuncInt2((Func<int, int>)value), GetFuncInt2, nameof(SwapFuncInt2)),
            ["Func<int, int, int>"] = new((int a, int b) => a, value => AddFuncInt3((Func<int, int, int>)value), GetFuncInt3, nameof(SwapFuncInt3)),
            ["Func<int, int, int, int>"] = new((int a, int b, int c) => a, value => AddFuncInt4((Func<int, int, int, int>)value), GetFuncInt4, nameof(SwapFuncInt4)),
        };

        public static IEnumerable<object[]> Shapes() => s_shapes.Keys.Select(static name => new object[] { name });

        [Theory]
        [MemberData(nameof(Shapes))]
        public void SameDelegate_ImportArgument(string name)
        {
            Shape shape = s_shapes[name];

            shape.Add(shape.Sample);
            shape.Add(shape.Sample);

            Assert.Equal(2, Distinct());
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void SameDelegate_ExportResult(string name)
        {
            Shape shape = s_shapes[name];
            s_result = shape.Sample;

            CallExport(shape.ExportName, -1);
            CallExport(shape.ExportName, -1);
            shape.Add(shape.Sample);

            Assert.Equal(3, Distinct());
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void SameFunction_ImportResult(string name)
        {
            Shape shape = s_shapes[name];
            AddRecorder("number");

            Assert.NotSame(shape.Get(0), shape.Get(0));
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void SameFunction_ExportArgument(string name)
        {
            Shape shape = s_shapes[name];
            AddRecorder("number");

            CallExport(shape.ExportName, 0);
            CallExport(shape.ExportName, 0);

            Assert.NotSame(s_received[0], s_received[1]);
            Assert.NotSame(s_received[0], shape.Get(0));
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void RoundTrip_Delegate(string name)
        {
            Shape shape = s_shapes[name];
            shape.Add(shape.Sample);

            Assert.NotSame(shape.Sample, shape.Get(0));

            CallExport(shape.ExportName, 0);
            Assert.NotSame(shape.Sample, Assert.Single(s_received));
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void RoundTrip_Function(string name)
        {
            Shape shape = s_shapes[name];
            AddRecorder("number");

            shape.Add(shape.Get(0));
            Assert.Equal(2, Distinct());

            s_result = shape.Get(0);
            CallExport(shape.ExportName, 0);
            Assert.False(SameFunction(0, 2));
        }

        #endregion

        #region Which delegates are the same

        private sealed class Component(int id)
        {
            public int Sum;
            public void OnValue(int value) => Sum += value;

            // delegates compare their targets by reference, not with this
            public override bool Equals(object? obj) => obj is Component other && other.Id == Id;
            public override int GetHashCode() => Id;
            private int Id { get; } = id;
        }

        [Fact]
        public void Listener_RemovedWithStoredDelegate()
        {
            int sum = 0;
            Action<int> listener = value => sum += value;

            AddListener(listener);
            Dispatch(1);
            RemoveListener(listener);
            Dispatch(10);

            Assert.Equal(11, sum);
        }

        [Fact]
        public void Listener_RemovedWithMethodName()
        {
            var component = new Component(1);

            AddListener(component.OnValue);
            Dispatch(1);
            RemoveListener(component.OnValue);
            Dispatch(10);

            Assert.Equal(11, component.Sum);
        }

        [Fact]
        public void Listener_RemovedFromAnotherAssembly()
        {
            var component = new Component(1);

            AddListener(component.OnValue);
            Dispatch(1);
            JavaScriptInterop.RemoveListener(component.OnValue);
            Dispatch(10);

            Assert.Equal(11, component.Sum);
        }

        [Fact]
        public void Listener_AddedTwiceIsCalledTwice()
        {
            var component = new Component(1);

            AddListener(component.OnValue);
            AddListener(component.OnValue);
            Dispatch(1);

            Assert.Equal(2, component.Sum);
        }

        [Fact]
        public void EqualTargets_AreDifferentFunctions()
        {
            var first = new Component(1);
            var second = new Component(1);
            Assert.Equal(first, second);

            AddActionInt(first.OnValue);
            AddActionInt(second.OnValue);
            Call(1, "number");

            Assert.Equal(2, Distinct());
            Assert.Equal(0, first.Sum);
            Assert.Equal(42, second.Sum);
        }

        [Fact]
        public void LambdaEvaluatedTwice_IsTwoFunctions()
        {
            int sum = 0;
            for (int i = 0; i < 2; i++)
            {
                AddActionInt(value => sum += value);
            }
            Call(0, "number");

            Assert.Equal(2, Distinct());
            Assert.Equal(42, sum);
        }

        [Fact]
        public void LambdaThatCapturesLoopVariable_IsOneFunctionPerIteration()
        {
            int[] sums = new int[2];
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                AddActionInt(value => sums[index] += value);
            }
            Call(1, "number");

            Assert.Equal(2, Distinct());
            Assert.Equal(new[] { 0, 42 }, sums);
        }

        #endregion

        #region One value under several signatures

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ActionOfLong_NumberAndBigInt(bool bigIntFirst)
        {
            var received = new List<long>();
            Action<long> original = received.Add;
            (int number, int bigInt) = bigIntFirst ? (1, 0) : (0, 1);

            for (int i = 0; i < 4; i++)
            {
                if (i % 2 == number)
                    AddActionLongNumber(original);
                else
                    AddActionLongBigInt(original);
            }
            Call(number, "number");
            Call(bigInt, "bigint");

            Assert.Equal(new[] { 42L, 42L }, received);
            Assert.Equal(4, Distinct());
            Assert.False(SameFunction(number, bigInt));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FuncOfLong_NumberAndBigInt(bool bigIntFirst)
        {
            Func<long> original = static () => 42;
            (int number, int bigInt) = bigIntFirst ? (1, 0) : (0, 1);

            for (int i = 0; i < 4; i++)
            {
                if (i % 2 == number)
                    AddFuncLongNumber(original);
                else
                    AddFuncLongBigInt(original);
            }

            Assert.Equal("number 42", Call(number, null));
            Assert.Equal("bigint 42", Call(bigInt, null));
            Assert.Equal(4, Distinct());
            Assert.False(SameFunction(number, bigInt));
        }

        [Fact]
        public void ActionOfNullableLong_NumberAndBigInt()
        {
            var received = new List<long?>();
            Action<long?> original = received.Add;

            AddActionNullableLongNumber(original);
            AddActionNullableLongBigInt(original);
            AddActionNullableLongNumber(original);
            AddActionNullableLongBigInt(original);
            Call(0, "null");
            Call(1, "null");
            Call(0, "number");
            Call(1, "bigint");

            Assert.Equal(new long?[] { null, null, 42, 42 }, received);
            Assert.Equal(4, Distinct());
            Assert.False(SameFunction(0, 1));
        }

        [Fact]
        public void ActionOfObject_AlsoAsActionOfString()
        {
            var received = new List<object>();
            Action<object> original = received.Add;

            AddActionObject(original);
            AddActionString(original);
            AddActionObject(original);
            AddActionString(original);
            Call(0, "number");
            Call(1, "text");

            Assert.Equal(new object[] { 42.0, "42" }, received);
            Assert.Equal(4, Distinct());
            Assert.False(SameFunction(0, 1));
        }

        [Fact]
        public void Function_NumberAndBigInt()
        {
            AddRecorder(null);

            Action<long> number = GetActionLongNumber(0);
            Action<long> bigInt = GetActionLongBigInt(0);
            number(1);
            bigInt(2);

            Assert.Equal("number 1; bigint 2", Log());
            Assert.NotSame(number, bigInt);
            Assert.NotSame(number, GetActionLongNumber(0));
            Assert.NotSame(bigInt, GetActionLongBigInt(0));
        }

        [Fact]
        public void Function_ActionOfObjectAndActionOfString()
        {
            AddRecorder(null);

            Action<object> ofObject = GetActionObject(0);
            Action<string> ofString = GetActionString(0);
            ofObject(1);
            ofString("a");

            Assert.Equal("number 1; string a", Log());
            Assert.NotSame(ofObject, ofString);
            Assert.NotSame(ofObject, GetActionObject(0));
            Assert.NotSame(ofString, GetActionString(0));
        }

        #endregion

        #region Nested types

        [Fact]
        public async Task FuncOfTaskOfLong_NumberAndBigInt()
        {
            Func<Task<long>> original = static () => Task.FromResult(42L);

            AddFuncTaskLongNumber(original);
            AddFuncTaskLongBigInt(original);
            AddFuncTaskLongNumber(original);
            AddFuncTaskLongBigInt(original);

            Assert.Equal("number 42", await CallAsync(0));
            Assert.Equal("bigint 42", await CallAsync(1));
            Assert.Equal(4, Distinct());
            Assert.False(SameFunction(0, 1));
        }

        [Fact]
        public void CallbackArgument_SameFunction()
        {
            var received = new List<Action<long>>();
            AddActionActionLongBigInt(received.Add);
            AddRecorder(null);

            CallWithFunction(0, 1);
            CallWithFunction(0, 1);
            received[0](42);

            Assert.Equal("bigint 42", Log());
            Assert.NotSame(received[0], received[1]);
        }

        [Fact]
        public void CallbackArgument_NumberAndBigInt()
        {
            var received = new List<Action<long>>();
            Action<Action<long>> original = received.Add;
            AddActionActionLongNumber(original);
            AddActionActionLongBigInt(original);
            AddRecorder(null);

            CallWithFunction(0, 2);
            CallWithFunction(1, 2);
            received[0](42);
            received[1](42);

            Assert.Equal("number 42; bigint 42", Log());
        }

        [Fact]
        public void CallbackArgument_SameDelegate()
        {
            var received = new List<long>();
            Action<long> original = received.Add;
            AddCollector();
            Action<Action<long>> collector = GetActionActionLongBigInt(0);

            collector(original);
            collector(original);
            AddActionLongBigInt(original);
            Call(1, "bigint");

            Assert.Equal(new[] { 42L }, received);
            Assert.Equal(4, Distinct()); // the collector, and a function each time
        }

        [Fact]
        public void CallbackArgument_RoundTrip()
        {
            Action<long> original = static _ => { };
            var received = new List<Action<long>>();
            AddActionActionLongBigInt(received.Add);
            AddActionLongBigInt(original);

            CallWithFunction(0, 1);

            Assert.NotSame(original, Assert.Single(received));
        }

        [Fact]
        public void CallbackResult_SameDelegate()
        {
            Action<int> inner = static _ => { };
            AddFuncActionInt(() => inner);

            CallAndAdd(0);
            CallAndAdd(0);
            AddActionInt(inner);

            Assert.Equal(4, Distinct()); // the callback, and a function each time
        }

        [Fact]
        public void CallbackResult_SameFunction()
        {
            AddRecorder(null);
            AddProvider(0);
            Func<Action<int>> provider = GetFuncActionInt(1);

            Assert.NotSame(provider(), provider());
            Assert.NotSame(provider(), GetActionInt(0));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TaskArgument_SameDelegate(bool pending)
        {
            var received = new List<long>();
            Action<long> original = received.Add;

            async Task<Action<long>> GetTask()
            {
                if (pending)
                    await Task.Delay(1);
                return original;
            }

            await AddTaskActionLongNumber(GetTask());
            await AddTaskActionLongBigInt(GetTask());
            await AddTaskActionLongNumber(GetTask());
            await AddTaskActionLongBigInt(GetTask());
            AddActionLongNumber(original);
            Call(0, "number");
            Call(1, "bigint");

            Assert.Equal(new[] { 42L, 42L }, received);
            Assert.Equal(5, Distinct());
            Assert.False(SameFunction(0, 4));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public async Task TaskResult_SameFunction(int delayMs)
        {
            AddRecorder(null);

            Action<long> number = await GetTaskActionLongNumber(0, delayMs);
            Action<long> bigInt = await GetTaskActionLongBigInt(0, delayMs);
            number(1);
            bigInt(2);

            Assert.Equal("number 1; bigint 2", Log());
            Assert.NotSame(number, await GetTaskActionLongNumber(0, delayMs));
            Assert.NotSame(number, GetActionLongNumber(0));
            Assert.NotSame(bigInt, await GetTaskActionLongBigInt(0, delayMs));
        }

        #endregion

        #region Signatures

        [Fact]
        public void OtherSignature_IsOtherMarshalerType()
        {
            JSMarshalerType[] types =
            [
                JSMarshalerType.Int52,
                JSMarshalerType.BigInt64,
                JSMarshalerType.Action(),
                JSMarshalerType.Action(JSMarshalerType.Int52),
                JSMarshalerType.Action(JSMarshalerType.BigInt64),
                JSMarshalerType.Action(JSMarshalerType.Int52, JSMarshalerType.BigInt64),
                JSMarshalerType.Action(JSMarshalerType.BigInt64, JSMarshalerType.Int52),
                JSMarshalerType.Function(JSMarshalerType.Int52),
                JSMarshalerType.Function(JSMarshalerType.Int52, JSMarshalerType.BigInt64),
                JSMarshalerType.Task(JSMarshalerType.Int52),
                JSMarshalerType.Task(JSMarshalerType.BigInt64),
                JSMarshalerType.Nullable(JSMarshalerType.Int52),
                JSMarshalerType.Array(JSMarshalerType.Byte),
                JSMarshalerType.ArraySegment(JSMarshalerType.Byte),
            ];

            Assert.Equal(types.Length, types.Distinct().Count());
        }

        #endregion

        #region C# delegates that come back under another signature

        [Fact]
        public void RoundTrip_Delegate_NumberAndBigInt()
        {
            Action<long> original = static _ => { };
            AddActionLongNumber(original);
            AddActionLongBigInt(original);

            // the function still expects a Number, and gets a BigInt
            Assert.ThrowsAny<Exception>(() => GetActionLongBigInt(0)(42));
            Assert.ThrowsAny<Exception>(() => GetActionLongNumber(1)(42));
        }

        [Fact]
        public async Task RoundTrip_Delegate_Variance()
        {
            Action<object> ofObject = static _ => { };
            AddActionObject(ofObject);
            Assert.NotSame(ofObject, GetActionString(0));

            // also the other way around, because it is an Action<object>
            AddActionString(ofObject);
            Assert.NotSame(ofObject, GetActionObject(1));

            Func<Task<string>> ofTask = static () => Task.FromResult("a");
            AddFuncTaskString(ofTask);
            Assert.NotSame(ofTask, GetFuncTask(2));
            await GetFuncTask(2)();
        }

        [Fact]
        public void RoundTrip_Delegate_IncompatibleType()
        {
            var received = new List<int>();
            Action<int> original = received.Add;
            AddActionInt(original);

            Action<double> wrapper = GetActionDouble(0);
            wrapper(5);
            AssertExtensions.ThrowsContains<JSException>(() => wrapper(5.5), "Value is not an integer: 5.5 (number)");

            Assert.Equal(new[] { 5 }, received);
            Assert.NotSame(wrapper, GetActionDouble(0));
        }

        #endregion

        #region JS functions that come back under another signature

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void RoundTrip_Function_ActionOfLong(bool throughExport)
        {
            AddRecorder(null);
            Action<long> number = throughExport ? Receive<Action<long>>(nameof(SwapActionLongNumber)) : GetActionLongNumber(0);
            Action<long> bigInt = throughExport ? Receive<Action<long>>(nameof(SwapActionLongBigInt)) : GetActionLongBigInt(0);

            // 1 and 2: the same signature
            Send(number, AddActionLongNumber, nameof(SwapActionLongNumber), throughExport);
            Send(bigInt, AddActionLongBigInt, nameof(SwapActionLongBigInt), throughExport);
            Assert.Equal(3, Distinct());

            // 3 to 6: a wrapper that gives the function the form it expects
            Send(number, AddActionLongBigInt, nameof(SwapActionLongBigInt), throughExport);
            Send(number, AddActionLongBigInt, nameof(SwapActionLongBigInt), throughExport);
            Send(bigInt, AddActionLongNumber, nameof(SwapActionLongNumber), throughExport);
            Send(bigInt, AddActionLongNumber, nameof(SwapActionLongNumber), throughExport);
            Call(3, "bigint");
            Call(5, "number");
            Assert.Equal("number 42; bigint 42", Log());

            // 2^60 doesn't fit in a Number
            Assert.ThrowsAny<Exception>(() => Call(3, "unsafe"));
            Assert.Equal("number 42; bigint 42", Log());

            Assert.Equal(7, Distinct());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void RoundTrip_Function_FuncOfLong(bool throughExport)
        {
            AddRecorder("number");
            Func<long> number = throughExport ? Receive<Func<long>>(nameof(SwapFuncLongNumber)) : GetFuncLongNumber(0);
            Send(number, AddFuncLongNumber, nameof(SwapFuncLongNumber), throughExport);
            Send(number, AddFuncLongBigInt, nameof(SwapFuncLongBigInt), throughExport);
            Send(number, AddFuncLongBigInt, nameof(SwapFuncLongBigInt), throughExport);
            Assert.Equal("bigint 42", Call(2, null));
            Assert.Equal(4, Distinct());

            Reset();
            AddRecorder("bigint");
            Func<long> bigInt = throughExport ? Receive<Func<long>>(nameof(SwapFuncLongBigInt)) : GetFuncLongBigInt(0);
            Send(bigInt, AddFuncLongBigInt, nameof(SwapFuncLongBigInt), throughExport);
            Send(bigInt, AddFuncLongNumber, nameof(SwapFuncLongNumber), throughExport);
            Send(bigInt, AddFuncLongNumber, nameof(SwapFuncLongNumber), throughExport);
            Assert.Equal("number 42", Call(2, null));
            Assert.Equal(4, Distinct());

            // 2^60 doesn't fit in a Number
            Reset();
            AddRecorder("unsafe");
            Func<long> tooLarge = throughExport ? Receive<Func<long>>(nameof(SwapFuncLongBigInt)) : GetFuncLongBigInt(0);
            Send(tooLarge, AddFuncLongNumber, nameof(SwapFuncLongNumber), throughExport);
            Assert.ThrowsAny<Exception>(() => Call(1, null));
        }

        // passes the first function to the export, without adding anything to the list
        private static T Receive<T>(string exportName) where T : Delegate
        {
            s_received.Clear();
            s_result = null;
            CallExport(exportName, 0);
            return (T)s_received[0]!;
        }

        private static void Send<T>(T value, Action<T> add, string exportName, bool throughExport) where T : Delegate
        {
            if (!throughExport)
            {
                add(value);
                return;
            }
            s_result = value;
            CallExport(exportName, -1);
        }

        [Fact]
        public void RoundTrip_Function_Variance()
        {
            AddRecorder(null);

            AddActionString(GetActionObject(0));
            AddFuncTask(GetFuncTaskString(0));
            AddActionTaskString(GetActionTask(0));
            AddFuncObject(GetFuncTaskLongBigInt(0));

            Assert.Equal(5, Distinct());
        }

        [Fact]
        public void CombinedDelegate_CallsBothFunctions()
        {
            AddRecorder(null);
            AddRecorder(null);
            Action<int> combined = GetActionInt(0) + GetActionInt(1);

            AddActionInt(combined);
            Call(2, "number");

            Assert.Equal("number 42; number 42", Log());
            Assert.Equal(3, Distinct());
        }

        [Fact]
        public void CombinedDelegate_DoesNotRemoveFunction()
        {
            AddRecorder(null);
            AddRecorder(null);
            Action<int>? combined = null;

            combined += GetActionInt(0);
            combined += GetActionInt(1);
            combined -= GetActionInt(0);
            combined -= GetActionInt(1);

            Assert.Equal(2, combined!.GetInvocationList().Length);
        }

        [Theory]
        [InlineData("arrow")]
        [InlineData("declaration")]
        [InlineData("class")]
        [InlineData("subclass")]
        [InlineData("frozen")]
        public void RoundTrip_KindOfFunction(string kind)
        {
            AddKind(kind);
            Action action = GetAction(0);

            AddAction(action);

            Assert.NotSame(action, GetAction(0));
            Assert.False(SameFunction(0, 1));
        }

        [Fact]
        public void Function_AsJSObjectAndAsAction()
        {
            AddRecorder(null);

            JSObject jsObject = GetJSObject(0);
            Action action = GetAction(0);
            action();

            Assert.Equal("function", jsObject.GetTypeOfProperty("call"));
            Assert.Same(jsObject, GetJSObject(0));
            Assert.NotSame(action, GetAction(0));
        }

        #endregion

        #region Dispose

        [Fact]
        public void Dispose_KeepsFunctionOfOtherSignature()
        {
            var received = new List<long>();
            Action<long> original = received.Add;
            AddActionLongNumber(original);
            AddActionLongBigInt(original);

            Dispose(0);
            AssertExtensions.ThrowsContains<JSException>(() => Call(0, "number"), "Delegate is disposed and should not be invoked anymore.");
            Call(1, "bigint");

            Assert.Equal(new[] { 42L }, received);
        }

        [Fact]
        public void Dispose_PassedAgainIsNewFunction()
        {
            var received = new List<int>();
            Action<int> original = received.Add;
            AddActionInt(original);
            Dispose(0);

            AddActionInt(original);
            AddActionInt(original);
            Call(1, "number");

            Assert.Equal(new[] { 42 }, received);
            Assert.Equal(3, Distinct());
        }

        [Fact]
        public void Dispose_PassedBackThrowsWhenCalled()
        {
            AddActionInt(static _ => { });
            Dispose(0);

            // only calling it throws
            Action<int> wrapper = GetActionInt(0);
            AssertExtensions.ThrowsContains<JSException>(() => wrapper(1), "Delegate is disposed and should not be invoked anymore.");
        }

        #endregion
    }
}
