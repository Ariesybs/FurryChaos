using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Contracts")]
    public class SystemContractTests
    {
        private sealed class ParentSystem : LogicSystem
        {
            public void Add(SubSystem child) => SubSystems.Add(child);
        }
        private sealed class ChildSystem : SubSystem
        {
            private readonly string m_Name;
            private readonly List<string> m_Calls;
            private readonly bool m_Fail;
            public ChildSystem(ISystem parent, string name, List<string> calls, bool fail = false) : base(parent)
            { m_Name = name; m_Calls = calls; m_Fail = fail; }
            public override void OnInit()
            {
                m_Calls.Add("init:" + m_Name);
                if (m_Fail) throw new InvalidOperationException("init-failure");
            }
            public override void OnDispose() => m_Calls.Add("dispose:" + m_Name);
        }
        private struct TestMessage : IMsg { }

        [Test]
        public void ChildrenAreDisposedInReverseOrderOnlyOnce()
        {
            var calls = new List<string>();
            var parent = new ParentSystem();
            parent.Add(new ChildSystem(parent, "A", calls));
            parent.Add(new ChildSystem(parent, "B", calls));
            parent.OnInit();
            parent.OnDispose();
            parent.OnDispose();
            CollectionAssert.AreEqual(new[] { "init:A", "init:B", "dispose:B", "dispose:A" }, calls);
        }

        [Test]
        public void PartiallyStartedChildrenAreRolledBackButUnstartedChildrenAreNot()
        {
            var calls = new List<string>();
            var parent = new ParentSystem();
            parent.Add(new ChildSystem(parent, "A", calls));
            parent.Add(new ChildSystem(parent, "B", calls, true));
            parent.Add(new ChildSystem(parent, "C", calls));
            Assert.Throws<InvalidOperationException>(() => parent.OnInit());
            parent.OnDispose();
            CollectionAssert.AreEqual(new[] { "init:A", "init:B", "dispose:B", "dispose:A" }, calls);
        }

        [Test]
        public void MessageRegistrationIsIdempotentAndDisposalClearsHandlers()
        {
            var messages = new MsgSystem();
            var count = 0;
            Action<TestMessage> handler = _ => count++;
            messages.Register(handler);
            messages.Register(handler);
            messages.Trigger(new TestMessage());
            Assert.That(count, Is.EqualTo(1));
            messages.OnDispose();
            messages.Trigger(new TestMessage());
            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void MessageSnapshotAllowsUnsubscribeDuringDispatch()
        {
            var messages = new MsgSystem();
            var count = 0;
            Action<TestMessage> second = _ => count++;
            messages.Register<TestMessage>(_ => messages.Unregister(second));
            messages.Register(second);
            messages.Trigger(new TestMessage());
            messages.Trigger(new TestMessage());
            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void OneShotTimerCannotFireTwiceAndCancelledTimerCannotFire()
        {
            var timers = new TimeSystem();
            var count = 0;
            timers.RegisterOnce(1, () => count++);
            var cancelled = timers.RegisterOnce(1, () => count++);
            timers.Cancel(cancelled);
            timers.OnUpdate(1.1f);
            timers.OnUpdate(1.1f);
            Assert.That(count, Is.EqualTo(1));
            timers.OnDispose();
        }

        [Test]
        public void FlowSupportsNestedTransitionAndExitsExactlyOnce()
        {
            var flow = new GameFlowSystem();
            var calls = new List<string>();
            var next = new ProbeState(flow, "B", calls);
            var first = new ProbeState(flow, "A", calls, () => flow.ChangeState(next));
            flow.ChangeState(first);
            Assert.That(flow.CurrentState, Is.SameAs(next));
            flow.OnDispose();
            flow.OnDispose();
            CollectionAssert.AreEqual(new[] { "enter:A", "exit:A", "enter:B", "exit:B" }, calls);
        }
        private sealed class ProbeState : GameFlowState
        {
            private readonly string m_Name;
            private readonly List<string> m_Calls;
            private readonly Action m_Enter;
            public ProbeState(GameFlowSystem flow, string name, List<string> calls, Action enter = null) : base(flow)
            { m_Name = name; m_Calls = calls; m_Enter = enter; }
            public override void OnEnter() { m_Calls.Add("enter:" + m_Name); m_Enter?.Invoke(); }
            public override void OnExit() => m_Calls.Add("exit:" + m_Name);
        }
    }
}
