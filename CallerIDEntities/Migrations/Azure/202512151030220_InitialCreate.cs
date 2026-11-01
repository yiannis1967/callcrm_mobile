namespace CallerIDEntities.Migrations.Azure
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InitialCreate : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                $"{Azure_EF6CodeConfig.SqlSchemaName}.CallerTasks",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Description = c.String(),
                        IsCompleted = c.Boolean(nullable: false),
                        PropertiesExJson = c.String(),
                        TaskUID = c.String(),
                        CallUID = c.String(),
                        Identity = c.String(),
                        Type = c.String(),
                        ImportDate = c.DateTime(nullable: false),
                        TaskDate = c.DateTime(nullable: false),
                        Phone = c.String(),
                        MobilePhone = c.String(),
                        ExtraPhone = c.String(),
                        ContactName = c.String(),
                        User_Id = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.Users", t => t.User_Id)
                .Index(t => t.User_Id);
            
            CreateTable(
                $"{Azure_EF6CodeConfig.SqlSchemaName}.Users",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserName = c.String(),
                        Password = c.String(),
                        Email = c.String(),
                        PhoneNumber = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                $"{Azure_EF6CodeConfig.SqlSchemaName}.Calls",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CallingNumber = c.String(),
                        CallingPersonId = c.Int(),
                        Answered = c.Boolean(),
                        Notes = c.String(),
                        CallUID = c.String(),
                        CallDate = c.DateTime(nullable: false),
                        SpeechRecognitionText = c.String(),
                        SpeechRecognitionSummary = c.String(),
                        User_Id = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.CallingPersons", t => t.CallingPersonId)
                .ForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.Users", t => t.User_Id)
                .Index(t => t.CallingPersonId)
                .Index(t => t.User_Id);
            
            CreateTable(
                $"{Azure_EF6CodeConfig.SqlSchemaName}.CallingPersons",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(),
                        Address = c.String(),
                        Email = c.String(),
                        Company = c.String(),
                        Phone = c.String(),
                        MobilePhone = c.String(),
                        ExtraPhone = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                $"{Azure_EF6CodeConfig.SqlSchemaName}.PhoneNumbers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Number = c.String(),
                        CallingPersonId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.CallingPersons", t => t.CallingPersonId, cascadeDelete: true)
                .Index(t => t.CallingPersonId);
            
            CreateTable(
                $"{Azure_EF6CodeConfig.SqlSchemaName}.Tags",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(),
                        Color = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.CallerTasks", "User_Id", $"{Azure_EF6CodeConfig.SqlSchemaName}.Users");
            DropForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.Calls", "User_Id", $"{Azure_EF6CodeConfig.SqlSchemaName}.Users");
            DropForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.PhoneNumbers", "CallingPersonId", $"{Azure_EF6CodeConfig.SqlSchemaName}.CallingPersons");
            DropForeignKey($"{Azure_EF6CodeConfig.SqlSchemaName}.Calls", "CallingPersonId", $"{Azure_EF6CodeConfig.SqlSchemaName}.CallingPersons");
            DropIndex($"{Azure_EF6CodeConfig.SqlSchemaName}.PhoneNumbers", new[] { "CallingPersonId" });
            DropIndex($"{Azure_EF6CodeConfig.SqlSchemaName}.Calls", new[] { "User_Id" });
            DropIndex($"{Azure_EF6CodeConfig.SqlSchemaName}.Calls", new[] { "CallingPersonId" });
            DropIndex($"{Azure_EF6CodeConfig.SqlSchemaName}.CallerTasks", new[] { "User_Id" });
            DropTable($"{Azure_EF6CodeConfig.SqlSchemaName}.Tags");
            DropTable($"{Azure_EF6CodeConfig.SqlSchemaName}.PhoneNumbers");
            DropTable($"{Azure_EF6CodeConfig.SqlSchemaName}.CallingPersons");
            DropTable($"{Azure_EF6CodeConfig.SqlSchemaName}.Calls");
            DropTable($"{Azure_EF6CodeConfig.SqlSchemaName}.Users");
            DropTable($"{Azure_EF6CodeConfig.SqlSchemaName}.CallerTasks");
        }
    }
}
