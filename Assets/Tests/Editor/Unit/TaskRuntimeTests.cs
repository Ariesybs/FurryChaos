using NUnit.Framework;
using UnityEngine;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Unit")]
    public class TaskRuntimeTests
    {
        private sealed class ProbeUnit : TaskUnit
        {
            public override TaskUnitRuntime CreateRuntime() => new ProbeRuntime(this);
        }
        private sealed class ProbeRuntime : TaskUnitRuntime
        {
            public ProbeRuntime(TaskUnit config) : base(config) { }
            protected override void OnServerActivate() { }
            protected override void OnServerDeactivate() { }
            public void Advance(float delta) => ServerAddProgress(delta);
        }

        [Test]
        public void RuntimeProgressDoesNotMutateConfigOrAnotherMatch()
        {
            var config = ScriptableObject.CreateInstance<TaskConfig>();
            try
            {
                config.TaskList.Add(new ProbeUnit { RequiredCount = 2 });
                var first = new TaskRuntime(config);
                var second = new TaskRuntime(config);
                first.ServerActivate(_ => { });
                ((ProbeRuntime)first.Objectives[0]).Advance(1);
                Assert.That(first.Objectives[0].Current, Is.EqualTo(1));
                Assert.That(second.Objectives[0].Current, Is.Zero);
                Assert.That(config.TaskList[0].RequiredCount, Is.EqualTo(2));
                first.ServerDeactivate(TaskState.Failed);
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void CompletedOrDeactivatedObjectiveIgnoresLateProgress()
        {
            var config = ScriptableObject.CreateInstance<TaskConfig>();
            try
            {
                config.TaskList.Add(new ProbeUnit { RequiredCount = 1 });
                var runtime = new TaskRuntime(config);
                var notifications = 0;
                runtime.ServerActivate(_ => notifications++);
                var objective = (ProbeRuntime)runtime.Objectives[0];
                objective.Advance(2);
                objective.Advance(2);
                Assert.That(runtime.AreRequiredObjectivesCompleted(), Is.True);
                runtime.ServerDeactivate(TaskState.Completed);
                objective.Advance(2);
                Assert.That(objective.Current, Is.EqualTo(1));
                Assert.That(notifications, Is.EqualTo(1));
                Assert.That(runtime.State, Is.EqualTo(TaskState.Completed));
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void OptionalOnlyContractCannotAutoComplete()
        {
            var config = ScriptableObject.CreateInstance<TaskConfig>();
            try
            {
                config.TaskList.Add(new ProbeUnit { IsOptional = true });
                Assert.That(new TaskRuntime(config).AreRequiredObjectivesCompleted(), Is.False);
            }
            finally { Object.DestroyImmediate(config); }
        }
    }
}
