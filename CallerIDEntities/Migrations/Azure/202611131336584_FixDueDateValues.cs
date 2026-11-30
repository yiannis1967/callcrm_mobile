namespace CallerIDEntities.Migrations.Azure
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class FixDueDateValues : DbMigration
    {
        public override void Up()
        {
            string schema = $"{Azure_EF6CodeConfig.SqlSchemaName}";

            AddColumn($"{schema}.CallerTasks", "DueDate", c => c.DateTime());
            string sql = $@"    UPDATE {schema}.CallerTasks     SET DueDate = TaskDate     WHERE DueDate < '2000-01-01'        OR DueDate IS NULL ";
            Sql(sql);

            AddColumn($"{schema}.Calls", "ResultId", c => c.Int(nullable: false));
            AddColumn($"{schema}.Calls", "Result_description", c => c.String());
            AddColumn($"{schema}.Calls", "Confidence", c => c.Double(nullable: false));
            AddColumn($"{schema}.Calls", "Tome", c => c.String());
            AddColumn($"{schema}.Calls", "CallBack", c => c.Boolean(nullable: false));
            AddColumn($"{schema}.Calls", "totalDurationSec", c => c.Int(nullable: false));
            AddColumn($"{schema}.Calls", "PjSipCallId", c => c.Int());
        }
        
        public override void Down()
        {
            string schema = $"{Azure_EF6CodeConfig.SqlSchemaName}";
            DropColumn($"{schema}.Calls", "PjSipCallId");
            DropColumn($"{schema}.Calls", "totalDurationSec");
            DropColumn($"{schema}.Calls", "CallBack");
            DropColumn($"{schema}.Calls", "Tome");
            DropColumn($"{schema}.Calls", "Confidence");
            DropColumn($"{schema}.Calls", "Result_description");
            DropColumn($"{schema}.Calls", "ResultId");
            DropColumn($"{schema}.CallerTasks", "DueDate");
        }
    }
}
