namespace CallerIDEntities.Migrations
{
    using System;
    using System.Data.Entity.Migrations;

    public partial class FixDueDateValues : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.CallerTasks", "DueDate", c => c.DateTime());
            Sql(@"    UPDATE CallerTasks     SET DueDate = TaskDate     WHERE DueDate < '2000-01-01'        OR DueDate IS NULL ");
        }

        public override void Down()
        {
            DropColumn("dbo.CallerTasks", "DueDate");
        }
    }
}
