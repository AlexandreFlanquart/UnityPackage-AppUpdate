#if MUP_PLAY_APPUPDATE
using Google.Play.AppUpdate;
using NUnit.Framework;

namespace MyUnityPackage.AppUpdate.Tests
{
    public class PlayStoreUpdaterTests
    {
        [TestCase(AppUpdateStatus.Downloaded, AppUpdateErrorCode.NoError, UpdateFlowResult.Completed)]
        [TestCase(AppUpdateStatus.Failed, AppUpdateErrorCode.NoError, UpdateFlowResult.Canceled)]
        [TestCase(AppUpdateStatus.Canceled, AppUpdateErrorCode.NoError, UpdateFlowResult.Canceled)]
        [TestCase(AppUpdateStatus.Failed, AppUpdateErrorCode.ErrorUserCanceled, UpdateFlowResult.Canceled)]
        [TestCase(AppUpdateStatus.Failed, AppUpdateErrorCode.ErrorUpdateNotAllowed, UpdateFlowResult.NotAllowed)]
        [TestCase(AppUpdateStatus.Failed, AppUpdateErrorCode.ErrorUpdateUnavailable, UpdateFlowResult.NotAllowed)]
        [TestCase(AppUpdateStatus.Failed, AppUpdateErrorCode.ErrorInvalidRequest, UpdateFlowResult.Failed)]
        public void ToFlowResult_ReadsTheErrorThenTheStatus(AppUpdateStatus status, AppUpdateErrorCode error, UpdateFlowResult expected)
        {
            Assert.AreEqual(expected, PlayStoreUpdater.ToFlowResult(status, error));
        }
    }
}
#endif
