using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Contracts")]
    public class LoadingBusTests
    {
        private sealed class ProbeTask : ILoadingTask
        {
            public string Name => "Probe";
            private readonly Func<IProgress<float>, CancellationToken, UniTask> m_Run;
            public ProbeTask(Func<IProgress<float>, CancellationToken, UniTask> run) => m_Run = run;
            public UniTask Run(IProgress<float> progress, CancellationToken ct) => m_Run(progress, ct);
        }

        [UnityTest]
        public IEnumerator TasksRunInOrderAndProgressIsClamped() => UniTask.ToCoroutine(async () =>
        {
            var calls = new List<int>();
            var progress = new List<float>();
            var bus = new LoadingBus();
            bus.Add(new ProbeTask((p, ct) => { calls.Add(1); p.Report(2); return UniTask.CompletedTask; }));
            bus.Add(new ProbeTask((p, ct) => { calls.Add(2); p.Report(1); return UniTask.CompletedTask; }));
            await bus.Run(progress.Add, CancellationToken.None);
            CollectionAssert.AreEqual(new[] { 1, 2 }, calls);
            Assert.That(progress[0], Is.EqualTo(0.5f));
            Assert.That(progress[progress.Count - 1], Is.EqualTo(1f));
        });

        [UnityTest]
        public IEnumerator CancellationPreventsFollowingTasks() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            var ranSecond = false;
            var bus = new LoadingBus();
            bus.Add(new ProbeTask((p, ct) => { cts.Cancel(); return UniTask.CompletedTask; }));
            bus.Add(new ProbeTask((p, ct) => { ranSecond = true; return UniTask.CompletedTask; }));
            var cancelled = false;
            try { await bus.Run(null, cts.Token); }
            catch (OperationCanceledException) { cancelled = true; }
            Assert.That(cancelled, Is.True);
            Assert.That(ranSecond, Is.False);
        });

        [UnityTest]
        public IEnumerator FailurePreventsFollowingTasks() => UniTask.ToCoroutine(async () =>
        {
            var ranSecond = false;
            var bus = new LoadingBus();
            bus.Add(new ProbeTask((p, ct) => UniTask.FromException(new InvalidOperationException("load-failure"))));
            bus.Add(new ProbeTask((p, ct) => { ranSecond = true; return UniTask.CompletedTask; }));
            var failed = false;
            try { await bus.Run(null, CancellationToken.None); }
            catch (InvalidOperationException) { failed = true; }
            Assert.That(failed, Is.True);
            Assert.That(ranSecond, Is.False);
        });

        [Test]
        public void NullTaskIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new LoadingBus().Add(null));
        }
    }
}
