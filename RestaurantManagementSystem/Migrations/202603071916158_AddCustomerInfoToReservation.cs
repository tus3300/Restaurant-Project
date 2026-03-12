namespace RestaurantManagementSystem.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddCustomerInfoToReservation : DbMigration
    {
        public override void Up()
        {
            DropForeignKey("dbo.Orders", "ApplicationUser_UserId", "dbo.ApplicationUsers");
            DropIndex("dbo.Orders", new[] { "ApplicationUser_UserId" });
            AddColumn("dbo.Reservations", "CustomerName", c => c.String(nullable: false, maxLength: 100));
            AddColumn("dbo.Reservations", "CustomerPhone", c => c.String(nullable: false, maxLength: 20));
            DropColumn("dbo.Orders", "ApplicationUser_UserId");
        }
        
        public override void Down()
        {
            AddColumn("dbo.Orders", "ApplicationUser_UserId", c => c.Int());
            DropColumn("dbo.Reservations", "CustomerPhone");
            DropColumn("dbo.Reservations", "CustomerName");
            CreateIndex("dbo.Orders", "ApplicationUser_UserId");
            AddForeignKey("dbo.Orders", "ApplicationUser_UserId", "dbo.ApplicationUsers", "UserId");
        }
    }
}
