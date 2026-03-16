namespace RestaurantManagementSystem.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class RecreateBillingTable : DbMigration
    {
        public override void Up()
        {
            DropForeignKey("dbo.Billings", "BillingId", "dbo.Orders");
            DropIndex("dbo.Billings", new[] { "BillingId" });
            DropPrimaryKey("dbo.Billings");
            AddColumn("dbo.Billings", "OrderId", c => c.Int(nullable: false));
            AlterColumn("dbo.Billings", "BillingId", c => c.Int(nullable: false, identity: true));
            AddPrimaryKey("dbo.Billings", "BillingId");
            CreateIndex("dbo.Billings", "OrderId");
            AddForeignKey("dbo.Billings", "OrderId", "dbo.Orders", "OrderId", cascadeDelete: true);
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Billings", "OrderId", "dbo.Orders");
            DropIndex("dbo.Billings", new[] { "OrderId" });
            DropPrimaryKey("dbo.Billings");
            AlterColumn("dbo.Billings", "BillingId", c => c.Int(nullable: false));
            DropColumn("dbo.Billings", "OrderId");
            AddPrimaryKey("dbo.Billings", "BillingId");
            CreateIndex("dbo.Billings", "BillingId");
            AddForeignKey("dbo.Billings", "BillingId", "dbo.Orders", "OrderId");
        }
    }
}
