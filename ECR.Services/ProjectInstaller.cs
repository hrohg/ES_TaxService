using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration.Install;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using CashReg.Helper;

namespace ECR.Services
{
    [RunInstaller(true)]
    public partial class ProjectInstaller : System.Configuration.Install.Installer
    {
        public ProjectInstaller()
        {
            InitializeComponent();
            AfterInstall += OnAfterInstall;
        }

        /// <summary>
        /// Ստեղծում է ծառայության կոնֆիգի թղթապանակը (C:\ProgramData\EsMarket\EcrService)
        /// և Users խմբին տալիս է փոփոխելու իրավունք, որ EsMarket-ը գրի ցանկացած Windows օգտվողի տակից
        /// </summary>
        private void OnAfterInstall(object sender, InstallEventArgs e)
        {
            var dir = Directory.CreateDirectory(EcrServiceConfigStore.FolderPath);
            var security = dir.GetAccessControl();
            // Users (S-1-5-32-545)՝ SID-ով, որ աշխատի նաև ոչ անգլերեն Windows-ում
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                FileSystemRights.Modify,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            dir.SetAccessControl(security);
        }
    }
}
