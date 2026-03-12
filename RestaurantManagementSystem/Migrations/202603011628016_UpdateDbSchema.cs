namespace RestaurantManagementSystem.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class UpdateDbSchema : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Orders", "ApplicationUser_UserId", c => c.Int());
            CreateIndex("dbo.Orders", "ApplicationUser_UserId");
            AddForeignKey("dbo.Orders", "ApplicationUser_UserId", "dbo.ApplicationUsers", "UserId");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Orders", "ApplicationUser_UserId", "dbo.ApplicationUsers");
            DropIndex("dbo.Orders", new[] { "ApplicationUser_UserId" });
            DropColumn("dbo.Orders", "ApplicationUser_UserId");
        }
    }
}
