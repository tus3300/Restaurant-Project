namespace RestaurantManagementSystem.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddIsSupportRequested : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Reservations", "IsSupportRequested", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Reservations", "IsSupportRequested");
        }
    }
}
