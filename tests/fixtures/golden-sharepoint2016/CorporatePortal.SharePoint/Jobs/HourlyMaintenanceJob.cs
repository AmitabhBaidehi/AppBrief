using System;
using Microsoft.SharePoint.Administration;

namespace CorporatePortal.SharePoint.Jobs
{
    public class HourlyMaintenanceJob : SPJobDefinition
    {
        public const string JobName = "CorporatePortal_HourlyMaintenance";
        private const string FarmKey = "SECRET-SP-FARM-KEY-0011223344";

        public HourlyMaintenanceJob() : base() { }

        public HourlyMaintenanceJob(string name, SPWebApplication webApp)
            : base(name, webApp, null, SPJobLockType.Job)
        {
            Title = "Corporate Portal Hourly Maintenance Job";
        }

        public override void Execute(Guid targetInstanceId)
        {
            // Execute hourly maintenance
        }
    }
}
