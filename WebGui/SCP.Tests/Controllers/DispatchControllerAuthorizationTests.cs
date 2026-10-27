using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SCP.Controllers;

namespace SCP.Tests.Controllers
{
    /// <summary>
    /// DispatchController 授權檢查（2026-10-27 RegisterLot API 實打發現未登入可寫入 oPort）。
    /// RegisterLot／ClearLot／MarkEmptyTray／Release／InsertoNeed 等會改資料的 API 只給 Dispatch 頁面（需登入）使用，
    /// 外部系統不呼叫，因此整個 controller 一律要求登入，不開放匿名。
    /// 命名規則：MethodName_Scenario_ExpectedResult
    /// </summary>
    [TestClass]
    public class DispatchControllerAuthorizationTests
    {
        private static IEnumerable<MethodInfo> Actions()
            => typeof(DispatchController)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() == null);

        [TestMethod]
        public void DispatchController_ClassLevel_RequiresAuthorize()
        {
            Assert.IsNotNull(typeof(DispatchController).GetCustomAttribute<AuthorizeAttribute>(inherit: true),
                "DispatchController 類別層級必須加 [Authorize]，避免新增的 action 漏掉授權");
        }

        [TestMethod]
        public void DispatchController_Actions_NoAllowAnonymous()
        {
            var anonymous = Actions()
                .Where(m => m.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true) != null)
                .Select(m => m.Name)
                .ToList();

            CollectionAssert.AreEqual(new List<string>(), anonymous,
                "以下 action 開放匿名：" + string.Join(", ", anonymous));
        }

        [DataTestMethod]
        [DataRow("RegisterLot")]
        [DataRow("ClearLot")]
        [DataRow("MarkEmptyTray")]
        [DataRow("Release")]
        [DataRow("InsertoNeed")]
        [DataRow("DeleteoNeed")]
        [DataRow("UpdateDispatch")]
        public void WriteAction_Exists_CoveredByClassAuthorize(string actionName)
        {
            // 防止 action 改名後 DataRow 失效卻仍綠燈
            Assert.IsTrue(Actions().Any(m => m.Name == actionName), $"找不到 action {actionName}");
            Assert.IsNotNull(typeof(DispatchController).GetCustomAttribute<AuthorizeAttribute>(inherit: true),
                $"{actionName} 會修改資料，必須在登入後才能呼叫");
        }
    }
}
