using System;
using System.IO;
using System.Xml.Linq;
using Xunit;

namespace SettlementAutomationCore.Tests
{
    public class ModuleIdentityTests
    {
        [Fact]
        public void DisplayRenamePreservesProviderAndSettingsIdentity()
        {
            var settings = new Settings();
            Assert.Equal("Bannerlord Automation Core", settings.DisplayName);
            Assert.Equal("SettlementAutomationCore_v0_5", settings.Id);
            Assert.Equal("SettlementAutomationCore", settings.FolderName);
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "SettlementAutomationCore", "SubModule.xml")))
                root = root.Parent;
            Assert.NotNull(root);
            var module = XDocument.Load(Path.Combine(root!.FullName, "SettlementAutomationCore", "SubModule.xml")).Root!;
            Assert.Equal(settings.DisplayName, (string?)module.Element("Name")!.Attribute("value"));
            Assert.Equal(settings.FolderName, (string?)module.Element("Id")!.Attribute("value"));
            var entry = module.Element("SubModules")!.Element("SubModule")!;
            Assert.Equal("SettlementAutomationCore.dll", (string?)entry.Element("DLLName")!.Attribute("value"));
            Assert.Equal(typeof(SubModule).FullName, (string?)entry.Element("SubModuleClassType")!.Attribute("value"));
            Assert.Equal("SettlementAutomationCore", typeof(SubModule).Assembly.GetName().Name);
        }
    }
}
