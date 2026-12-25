using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyUnityPackage.AppUpdate.Tests
{
    /// <summary>
    /// Runs the whole check with a store answered by hand: in EditMode, frames do not advance and Unity messages
    /// (Awake, Start) never run.
    /// </summary>
    public class AppUpdateCheckerTests
    {
        private const string FutureVersion = "99.0.0";

        private readonly List<string> _events = new List<string>();
        private AppUpdateChecker _checker;
        private AwaitableCompletionSource<bool> _store;
        private int _storeRequests;

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            _storeRequests = 0;
            _checker = new GameObject("Checker").AddComponent<AppUpdateChecker>();
            _checker.StoreQueryOverride = () =>
            {
                _storeRequests++;
                _store = new AwaitableCompletionSource<bool>();
                return _store.Awaitable;
            };

            _checker.UpToDate += () => _events.Add("UpToDate");
            _checker.UpdateAvailable += () => _events.Add("UpdateAvailable");
            _checker.UpdateRequired += () => _events.Add("UpdateRequired");
            _checker.CheckFailed += blocking => _events.Add($"CheckFailed({blocking})");
            _checker.DownloadProgress += _ => _events.Add("DownloadProgress");
            _checker.DownloadCompleted += () => _events.Add("DownloadCompleted");
            _checker.UpdateCanceled += () => _events.Add("UpdateCanceled");
        }

        [TearDown]
        public void TearDown()
        {
            AppUpdateChecker.RegisterStoreUpdater(null);
            if (_checker != null)
                Object.DestroyImmediate(_checker.gameObject);
        }

        [Test]
        public void StoreFails_BelowMinimum_IsRequired([Values] bool blockIfCheckFails)
        {
            SetField("blockIfCheckFails", property => property.boolValue = blockIfCheckFails);
            _checker.SetPolicy(new UpdatePolicy(FutureVersion, ""));

            _ = _checker.CheckAsync();
            FailStore();

            AssertEvents("UpdateRequired");
            Assert.AreEqual(UpdateRequirement.Required, _checker.Requirement);
        }

        [TestCase(false, "UpdateAvailable")]
        [TestCase(true, "CheckFailed(True)")]
        public void StoreFails_BelowLatest_DependsOnBlockIfCheckFails(bool blockIfCheckFails, string expected)
        {
            SetField("blockIfCheckFails", property => property.boolValue = blockIfCheckFails);
            _checker.SetPolicy(new UpdatePolicy("", FutureVersion));

            _ = _checker.CheckAsync();
            FailStore();

            AssertEvents(expected);
        }

        [Test]
        public void StoreFails_NothingInPolicy_ReportsTheFailure()
        {
            _ = _checker.CheckAsync();
            FailStore();

            AssertEvents("CheckFailed(False)");
        }

        // Awake used to overwrite the supplied policy. It is gone: this guards against its return.
        [Test]
        public void SetPolicy_BeforeAwake_IsKept()
        {
            _checker.SetPolicy(new UpdatePolicy(FutureVersion, ""));
            typeof(AppUpdateChecker).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(_checker, null);

            _ = _checker.CheckAsync();
            _store.SetResult(false);

            AssertEvents("UpdateRequired");
        }

        [Test]
        public void DefaultPolicy_AppliesUntilSetPolicy()
        {
            SetField("defaultPolicy", property => property.FindPropertyRelative("minimumVersion").stringValue = FutureVersion);

            _ = _checker.CheckAsync();
            _store.SetResult(false);
            _checker.SetPolicy(default);
            _ = _checker.CheckAsync();
            _store.SetResult(false);

            AssertEvents("UpdateRequired", "UpToDate");
        }

        [Test]
        public void UnreadableMinimum_IsIgnoredWithAWarning()
        {
            LogAssert.Expect(LogType.Warning, new Regex("minimum version ignored, 'v99.0.0'"));
            _checker.SetPolicy(new UpdatePolicy("v99.0.0", ""));

            _ = _checker.CheckAsync();
            _store.SetResult(false);

            AssertEvents("UpToDate");
        }

        [Test]
        public void CheckAsync_WhileChecking_RaisesOneEvent()
        {
            _ = _checker.CheckAsync();
            AwaitableCompletionSource<bool> first = _store;
            _ = _checker.CheckAsync();
            first.SetResult(true);
            if (_store != first)
                _store.SetResult(true);

            Assert.AreEqual(1, _storeRequests);
            AssertEvents("UpdateAvailable");
        }

        [Test]
        public void CheckAsync_FromAnEvent_RunsAgain()
        {
            bool retried = false;
            _checker.CheckFailed += blocking =>
            {
                if (retried) return;
                retried = true;
                _ = _checker.CheckAsync();
            };

            _ = _checker.CheckAsync();
            FailStore();
            _store.SetResult(false);

            AssertEvents("CheckFailed(False)", "UpToDate");
        }

        [Test]
        public void CheckAsync_DestroyedMeanwhile_RaisesNothing()
        {
            _ = _checker.CheckAsync();
            Object.DestroyImmediate(_checker.gameObject);
            _store.SetResult(true);

            AssertEvents();
        }

        [Test]
        public void OptionalUpdate_SecondTap_IsIgnored()
        {
            FakeStoreUpdater updater = RegisterUpdater();

            _checker.StartAndroidUpdate();
            _checker.StartAndroidUpdate();
            updater.Flow.SetResult(UpdateFlowResult.Completed);

            Assert.AreEqual(1, updater.FlexibleFlows);
            AssertEvents("DownloadCompleted");
        }

        [Test]
        public void RequiredUpdate_SecondTap_IsIgnored_ThenCanStartAgain()
        {
            FakeStoreUpdater updater = RegisterUpdater();
            _checker.SetPolicy(new UpdatePolicy(FutureVersion, ""));
            _ = _checker.CheckAsync();
            _store.SetResult(false);

            _checker.StartAndroidUpdate();
            _checker.StartAndroidUpdate();
            Assert.AreEqual(1, updater.ImmediateFlows);

            updater.Flow.SetResult(UpdateFlowResult.Canceled);
            _checker.StartAndroidUpdate();
            Assert.AreEqual(2, updater.ImmediateFlows);
            AssertEvents("UpdateRequired", "UpdateCanceled");
        }

        [Test]
        public void Download_CheckerDestroyedMeanwhile_RaisesNothing()
        {
            FakeStoreUpdater updater = RegisterUpdater();

            _checker.StartAndroidUpdate();
            Object.DestroyImmediate(_checker.gameObject);
            updater.OnProgress(0.5f);
            updater.Flow.SetResult(UpdateFlowResult.Completed);

            AssertEvents();
        }

        private void FailStore()
        {
            LogAssert.Expect(LogType.Error, new Regex("store unreachable"));
            _store.SetException(new InvalidOperationException("store unreachable"));
        }

        private void SetField(string field, Action<SerializedProperty> set)
        {
            var serialized = new SerializedObject(_checker);
            set(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertEvents(params string[] expected) => CollectionAssert.AreEqual(expected, _events);

        private static FakeStoreUpdater RegisterUpdater()
        {
            var updater = new FakeStoreUpdater();
            AppUpdateChecker.RegisterStoreUpdater(updater);
            return updater;
        }

        private sealed class FakeStoreUpdater : IStoreUpdater
        {
            public AwaitableCompletionSource<UpdateFlowResult> Flow { get; private set; }
            public Action<float> OnProgress { get; private set; }
            public int ImmediateFlows { get; private set; }
            public int FlexibleFlows { get; private set; }

            public bool FlexibleDownloaded => false;

            public Awaitable<bool> IsUpdateAvailableAsync() => throw new NotSupportedException();

            public Awaitable<UpdateFlowResult> StartImmediateAsync()
            {
                ImmediateFlows++;
                return StartFlow();
            }

            public Awaitable<UpdateFlowResult> StartFlexibleAsync(Action<float> onProgress)
            {
                FlexibleFlows++;
                OnProgress = onProgress;
                return StartFlow();
            }

            public void CompleteFlexibleUpdate()
            {
            }

            private Awaitable<UpdateFlowResult> StartFlow()
            {
                Flow = new AwaitableCompletionSource<UpdateFlowResult>();
                return Flow.Awaitable;
            }
        }
    }
}
